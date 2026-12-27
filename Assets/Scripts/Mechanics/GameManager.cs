using Fusion;
using UnityEngine;

public enum ShiftPhase { Preparing, Serving, Results, Transitioning }

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    [Networked] public float timeRemaining { get; set; }
    [Networked] public int teamScore { get; set; } // This is now 'Total Money'
    [Networked] public ShiftPhase Phase { get; private set; }
    [Networked] public int ShiftNumber { get; private set; }
    public bool isGameOver => Phase == ShiftPhase.Results || Phase == ShiftPhase.Transitioning;
    public bool IsServing => Phase == ShiftPhase.Serving && timeRemaining > 0f &&
        (!AutoKicker.Active || !AutoKicker.Active.AbortPending);

    // Lobby movement and editor previews have no shift.
    public static bool ActionsAllowed => !Application.isPlaying || !Instance ||
        (Instance.Object && Instance.Object.IsValid && Instance.IsServing);
    public static int CurrentShift => Instance && Instance.Object && Instance.Object.IsValid ? Instance.ShiftNumber : 0;
    public static bool Accepts(int shift) => ActionsAllowed && shift == CurrentShift;

    // Quota System Variables
    [Networked] public int currentQuota { get; set; }
    [Networked] public int daysRemaining { get; set; }
    [Networked] public NetworkBool isFired { get; set; }

    // Multi-Level Workplace Progression
    [Networked] public int currentLevel { get; set; } = 1;
    [Networked] public NetworkBool isLevelVictory { get; set; }
    [Networked] public NetworkBool isGameVictory { get; set; }

    public static int CarryoverProfit = 0;
    public static readonly int[] LevelTargetQuotas = { 400, 750, 1100 };

    // Random Daily Events
    [Networked, OnChangedRender(nameof(OnShortageStateRenderChanged))]
    public NetworkString<_32> shortageIngredientName { get; set; }

    [Networked, OnChangedRender(nameof(OnShortageStateRenderChanged))]
    public NetworkBool isShortageActive { get; set; }

    private void OnShortageStateRenderChanged()
    {
        IngredientCrate[] crates = FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        foreach (var crate in crates)
        {
            if (crate != null) crate.UpdateUI();
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    // Positive values identify a ticket. Landmarks stay independent of seating.
    public const int WindowFirst = -1, PassFirst = -2;
    [Networked] public int DispatchPriority { get; private set; }
    [Networked] public int DispatchVersion { get; private set; }

    internal void Prioritize(int destination)
    {
        if (!HasStateAuthority) return;
        DispatchPriority = DispatchPriority == destination ? 0 : destination;
        DispatchVersion++;
    }

    internal void RetirePriority(int ticket)
    {
        if (ticket > 0 && DispatchPriority == ticket) Prioritize(ticket);
    }

    [Tooltip("Optional ambient loop only. Leave empty in rooms without ambience.")]
    public AudioSource roomAmbience;
    private int ticketSequence;
    internal int NextTicket() => ++ticketSequence;

    public override void Spawned()
    {
        if (AutoKicker.Active) AutoKicker.Active.BeginShift();
        if (gameObject.scene.name == "Level1" && !Application.isBatchMode && !GetComponent<DinerReference>())
            gameObject.AddComponent<DinerReference>();
        gameObject.AddComponent<TicketHUD>();
        if (HasStateAuthority)
        {
            int sceneIdx = gameObject.scene.buildIndex;
            string sceneName = gameObject.scene.name;

            if (sceneIdx == 3 || sceneName.Contains("Level2")) currentLevel = 2;
            else if (sceneIdx == 4 || sceneName.Contains("Level3")) currentLevel = 3;
            else currentLevel = 1;

            int quotaIdx = Mathf.Clamp(currentLevel - 1, 0, LevelTargetQuotas.Length - 1);
            currentQuota = LevelTargetQuotas[quotaIdx];

            timeRemaining = 180f;
            daysRemaining = 3;
            ShiftNumber = 1;
            isFired = false;
            isLevelVictory = false;
            isGameVictory = false;

            // Carry over surplus from previous level
            teamScore = CarryoverProfit;
            CarryoverProfit = 0;

            PlaceCrew();
            RollDailyEvents(isFullReset: true);
            Phase = ShiftPhase.Serving;
            Debug.Log($"[GameManager] Spawned Level {currentLevel} | Target 3-Day Quota: ${currentQuota} | Starting Profit: ${teamScore}");
        }
    }

    public void RollDailyEvents(bool isFullReset = false)
    {
        if (!HasStateAuthority) return;

        // Day 1 of any workplace level should never have an ingredient shortage (daysRemaining == 3 means Day 1)
        if (daysRemaining >= 3)
        {
            isShortageActive = false;
            shortageIngredientName = "";
            ApplyCrateDailyStocks(isFullReset);
            return;
        }

        // 35% chance of daily ingredient shortage event on Day 2 or Day 3
        if (Random.value < 0.35f)
        {
            string[] shortageList;
            if (currentLevel == 1)
            {
                shortageList = new string[] { "Beef Strips", "Ground Meat", "Pork Slices" };
            }
            else if (currentLevel == 2)
            {
                shortageList = new string[] { "Beef Strips", "Ground Meat", "Pork Slices", "Raw Chicken", "Pancit Noodles", "Raw Garlic", "Raw Carrot" };
            }
            else
            {
                shortageList = new string[] { "Beef Strips", "Ground Meat", "Pork Slices", "Raw Chicken", "Pork Chunks", "Pancit Noodles", "Raw Garlic", "Raw Carrot", "Raw Tomato" };
            }

            shortageIngredientName = shortageList[Random.Range(0, shortageList.Length)];
            isShortageActive = true;
            Debug.Log($"EVENT ACTIVATED: Ingredient Shortage on {shortageIngredientName}!");
        }
        else
        {
            isShortageActive = false;
            shortageIngredientName = "";
        }

        ApplyCrateDailyStocks(isFullReset);
    }

    public void ApplyCrateDailyStocks(bool isFullReset = false)
    {
        if (!HasStateAuthority) return;

        IngredientCrate[] crates = FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        foreach (IngredientCrate crate in crates)
        {
            if (crate != null)
            {
                crate.ApplyDailyStock(isFullReset);
            }
        }
    }

    public void ForceDailyShortage(string ingredientName)
    {
        if (!HasStateAuthority) return;

        isShortageActive = true;
        shortageIngredientName = ingredientName;
        Debug.Log($"[GameManager] Forced daily shortage on: {ingredientName}");
        ApplyCrateDailyStocks(isFullReset: false);
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || Phase != ShiftPhase.Serving) return;
        if (AutoKicker.Active)
        {
            int count = 0;
            foreach (var player in Runner.ActivePlayers) count++;
            if (count < RoleManager.Crew.Capacity)
            {
                AutoKicker.Active.RequestAbort();
                return;
            }
        }
        timeRemaining = Mathf.Max(0f, timeRemaining - Runner.DeltaTime);
        if (timeRemaining <= 0f) EndOfDayCheck();
    }

    private void EndOfDayCheck()
    {
        Phase = ShiftPhase.Results;
        daysRemaining--;
        foreach (var customer in Active<Customer>()) customer.StopForResults();

        if (daysRemaining <= 0)
        {
            if (teamScore >= currentQuota)
            {
                // 3-Day Quota Met!
                Debug.Log($"[GameManager] LEVEL {currentLevel} QUOTA MET! Team score: {teamScore} / {currentQuota}");
                
                // Calculate carryover profit
                CarryoverProfit = Mathf.Max(0, teamScore - currentQuota);

                if (currentLevel < 3)
                {
                    isLevelVictory = true;
                    Debug.Log($"[GameManager] Level {currentLevel} complete! Carryover profit: ${CarryoverProfit} to Level {currentLevel + 1}");
                }
                else
                {
                    isGameVictory = true;
                    Debug.Log("[GameManager] GRAND VICTORY! All 3 restaurant workplaces conquered!");
                }
            }
            else
            {
                // Failed Quota!
                Debug.Log($"[GameManager] YOU HAVE BEEN FIRED. Failed 3-Day Quota: {teamScore} / {currentQuota}");
                isFired = true;
            }
        }
        else
        {
            Debug.Log($"[GameManager] End of Day. {daysRemaining} day(s) left in Level {currentLevel} to meet ${currentQuota}.");
        }
    }

    public void AddScore(int points) => TryAddScore(points);

    internal bool TryAddScore(int points)
    {
        if (!HasStateAuthority || !IsServing) return false;
        teamScore = Mathf.Max(0, teamScore + points);
        Debug.Log($"Money changed by {points}! Total Money: {teamScore} / {currentQuota}");
        return true;
    }

    public void ProceedToNextLevel()
    {
        if (!HasStateAuthority || !Runner.IsServer || Phase != ShiftPhase.Results || !isLevelVictory) return;

        int nextSceneIndex = -1;
        if (currentLevel == 1) nextSceneIndex = 3; // Assets/Scenes/Level2.unity
        else if (currentLevel == 2) nextSceneIndex = 4; // Assets/Scenes/Level3.unity

        if (nextSceneIndex != -1)
        {
            Debug.Log($"[GameManager] Advancing to workplace scene index {nextSceneIndex} (Level {currentLevel + 1})...");
            Phase = ShiftPhase.Transitioning;
            ClearKitchen();
            Runner.LoadScene(SceneRef.FromIndex(nextSceneIndex));
        }
    }

    internal void AbortShift()
    {
        if (!HasStateAuthority || Phase == ShiftPhase.Transitioning) return;
        Phase = ShiftPhase.Transitioning;
        CarryoverProfit = 0;
        ClearKitchen();
        Runner.LoadScene(SceneRef.FromIndex(1));
    }

    public void ReturnToLobby()
    {
        if (HasStateAuthority && Runner.IsServer && Phase == ShiftPhase.Results && (isFired || isGameVictory))
        {
            Phase = ShiftPhase.Transitioning;
            ClearKitchen();
            CarryoverProfit = 0;
            Runner.LoadScene(SceneRef.FromIndex(1)); // Load Lobby
        }
    }

    public void RequestRestart(int completedShift)
    {
        if (!HasStateAuthority || !Runner.IsServer || Phase != ShiftPhase.Results || completedShift != ShiftNumber ||
            daysRemaining <= 0 || isFired || isLevelVictory || isGameVictory) return;

        Phase = ShiftPhase.Preparing;
        ClearKitchen();
        PlaceCrew();
        RollDailyEvents(isFullReset: false);
        timeRemaining = 180f;
        DispatchPriority = 0;
        DispatchVersion++;
        ShiftNumber++;
        Phase = ShiftPhase.Serving;
    }

    private void PlaceCrew()
    {
        // The outgoing lobby can still have identically named markers during loading.
        var roots = gameObject.scene.GetRootGameObjects();
        foreach (var player in Active<NetworkPlayerController>())
        {
            string marker = player.Role + "Spawn";
            var point = System.Array.Find(roots, root => root.name == marker);
            player.TeleportToSpawnPoint(point ? point.transform : null);
        }
    }

    private System.Collections.Generic.IEnumerable<T> Active<T>() where T : NetworkBehaviour
    {
        foreach (var entity in FindObjectsByType<T>(FindObjectsSortMode.None))
            if (entity.Object && entity.Object.IsValid && entity.Runner == Runner && entity.HasStateAuthority)
                yield return entity;
    }

    private void ClearKitchen()
    {
        foreach (var window in Active<OrderWindow>()) window.currentCustomer = null;
        foreach (var player in Active<PlayerInteract>()) player.heldItem = null;
        foreach (var appliance in Active<Appliance>()) appliance.ResetForShift();
        foreach (var customer in Active<Customer>()) Runner.Despawn(customer.Object);
        foreach (var item in Active<HoldableItem>()) Runner.Despawn(item.Object);
    }
}
