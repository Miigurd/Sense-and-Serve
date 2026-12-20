using Fusion;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    [Networked] public float timeRemaining { get; set; }
    [Networked] public int teamScore { get; set; } // This is now 'Total Money'
    [Networked] public NetworkBool isGameOver { get; set; }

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

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            int sceneIdx = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

            if (sceneIdx == 3 || sceneName.Contains("Level2")) currentLevel = 2;
            else if (sceneIdx == 4 || sceneName.Contains("Level3")) currentLevel = 3;
            else currentLevel = 1;

            int quotaIdx = Mathf.Clamp(currentLevel - 1, 0, LevelTargetQuotas.Length - 1);
            currentQuota = LevelTargetQuotas[quotaIdx];

            timeRemaining = 180f;
            daysRemaining = 3;
            isGameOver = false;
            isFired = false;
            isLevelVictory = false;
            isGameVictory = false;

            // Carry over surplus from previous level
            teamScore = CarryoverProfit;
            CarryoverProfit = 0;

            RollDailyEvents(isFullReset: true);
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
        if (!HasStateAuthority || isGameOver || isFired) return;

        if (timeRemaining > 0)
        {
            timeRemaining -= Runner.DeltaTime;
            if (timeRemaining <= 0)
            {
                timeRemaining = 0;
                EndOfDayCheck();
            }
        }
    }

    private void EndOfDayCheck()
    {
        daysRemaining--;
        isGameOver = true;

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
        if (!HasStateAuthority || isGameOver || isFired) return false;
        teamScore = Mathf.Max(0, teamScore + points);
        Debug.Log($"Money changed by {points}! Total Money: {teamScore} / {currentQuota}");
        return true;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ProceedToNextLevel()
    {
        if (!HasStateAuthority || !isLevelVictory) return;

        int nextSceneIndex = -1;
        if (currentLevel == 1) nextSceneIndex = 3; // Assets/Scenes/Level2.unity
        else if (currentLevel == 2) nextSceneIndex = 4; // Assets/Scenes/Level3.unity

        if (nextSceneIndex != -1)
        {
            Debug.Log($"[GameManager] Advancing to workplace scene index {nextSceneIndex} (Level {currentLevel + 1})...");
            isLevelVictory = false;
            isGameOver = false;
            Runner.LoadScene(SceneRef.FromIndex(nextSceneIndex));
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ReturnToLobby()
    {
        if (HasStateAuthority)
        {
            isFired = false;
            isLevelVictory = false;
            isGameVictory = false;
            CarryoverProfit = 0;
            Runner.LoadScene(SceneRef.FromIndex(1)); // Load Lobby
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestRestart()
    {
        bool fullReset = isFired;
        // If they were fired, they restart the current level from Day 1
        if (isFired)
        {
            int quotaIdx = Mathf.Clamp(currentLevel - 1, 0, LevelTargetQuotas.Length - 1);
            currentQuota = LevelTargetQuotas[quotaIdx];
            daysRemaining = 3;
            teamScore = 0;
            isFired = false;
            isLevelVictory = false;
            isGameVictory = false;
        }

        // Soft Restart: Reset variables without reloading the scene!
        timeRemaining = 180f; // Reset timer for the new day
        isGameOver = false;
        RollDailyEvents(isFullReset: fullReset);

        // Clean up the restaurant
        Customer[] customers = FindObjectsByType<Customer>(FindObjectsSortMode.None);
        foreach (Customer c in customers)
        {
            if (c.Object != null && c.Object.IsValid) Runner.Despawn(c.Object);
        }

        HoldableItem[] items = FindObjectsByType<HoldableItem>(FindObjectsSortMode.None);
        foreach (HoldableItem item in items)
        {
            if (item.Object != null && item.Object.IsValid) Runner.Despawn(item.Object);
        }

        foreach (Table table in Table.allTables)
        {
            table.currentOccupant = null;
            if (table.currentItem != null && table.currentItem.Object != null && table.currentItem.Object.IsValid)
            {
                Runner.Despawn(table.currentItem.Object);
            }
            table.currentItem = null;
        }

        NetworkPlayerController[] players = FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None);
        foreach (NetworkPlayerController player in players)
        {
            player.TeleportToSpawnPoint();
        }
    }
}


