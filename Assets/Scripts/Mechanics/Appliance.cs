using Fusion;
using UnityEngine;

public class Appliance : NetworkBehaviour, IInteractable
{
    [Tooltip("Where the item sits visually when placed on this appliance.")]
    public Transform itemAnchor; 
    
    [Networked, HideInInspector]
    private HoldableItem _networkedCurrentItem { get; set; }
    private HoldableItem _offlineCurrentItem;

    public HoldableItem currentItem
    {
        get
        {
            try
            {
                if (Object != null && Object.IsValid) return _networkedCurrentItem;
            }
            catch { }
            return _offlineCurrentItem;
        }
        set
        {
            try
            {
                if (Object != null && Object.IsValid)
                {
                    _networkedCurrentItem = value;
                    return;
                }
            }
            catch { }
            _offlineCurrentItem = value;
        }
    }

    protected PlayerInteract lastInteractingPlayer;

    internal virtual void ResetForShift()
    {
        currentItem = null;
        lastInteractingPlayer = null;
        // Also clears partially prepared food with no physical item (the pot).
        OnItemRemoved();
    }

    public virtual void Interact(PlayerInteract player)
    {
        if (!GameManager.ActionsAllowed) return;
        // MIGRATION NOTE: IsServer -> HasStateAuthority
        if (HasStateAuthority)
        {
            ProcessInteraction(player);
        }
        else
        {
            // MIGRATION NOTE: Fusion RPCs can pass NetworkBehaviour references directly! 
            // We no longer need to pass IDs and look them up manually.
            RPC_Interact(player, GameManager.CurrentShift);
        }
    }

    // MIGRATION NOTE: Unified RPC attribute targets the StateAuthority (Server)
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_Interact(PlayerInteract player, int shift)
    {
        if (!GameManager.Accepts(shift)) return;
        ProcessInteraction(player);
    }

    protected virtual void ProcessInteraction(PlayerInteract player)
    {
        lastInteractingPlayer = player;

        // 0A. PLATING: Player has Plate, Appliance has Food
        if (player.heldItem != null && player.heldItem.isEmptyPlate && currentItem != null && currentItem.platedPrefab != null)
        {
            GameObject platedPrefab = currentItem.platedPrefab;
            
            Runner.Despawn(player.heldItem.Object);
            player.heldItem = null;
            
            Runner.Despawn(currentItem.Object);
            currentItem = null;
            OnItemRemoved(); // Appliance lost its item
            
            // If taking it straight off a Stove/Hob, scoop it into hands!
            if (this is Hob)
            {
                SpawnCombinedItemInHands(player, platedPrefab);
            }
            // Otherwise (normal counter), just plate it on the counter
            else
            {
                SpawnCombinedItem(platedPrefab);
            }
            return;
        }

        // 0B. PLATING: Player has Food, Appliance has Plate -> Plate it on the counter
        if (player.heldItem != null && player.heldItem.platedPrefab != null && currentItem != null && currentItem.isEmptyPlate)
        {
            GameObject platedPrefab = player.heldItem.platedPrefab;
            Runner.Despawn(player.heldItem.Object);
            player.heldItem = null;
            
            Runner.Despawn(currentItem.Object);
            SpawnCombinedItem(platedPrefab);
            return;
        }

        // 1. If the player has an item, and the appliance is EMPTY -> Place it on the appliance
        if (player.heldItem != null && currentItem == null)
        {
            HoldableItem itemPlaced = player.heldItem;
            bool isPlate = HoldableItem.IsPlatedDish(itemPlaced);

            currentItem = player.heldItem;
            player.heldItem = null;
            
            // MIGRATION NOTE: Instead of TrySetParent, assign the NetworkId to drive the Render loop
            currentItem.ParentId = Object.Id;
            
            OnItemPlaced(currentItem);

            // General counters play plate sound on placement (Table handles serving logic independently)
            if (isPlate && !(this is Table))
            {
                TriggerPlateAudio(PlateAudioAction.Place, player);
            }
        }
        // 2. If the appliance has an item, and the player is EMPTY -> Pick it up
        else if (currentItem != null && player.heldItem == null)
        {
            HoldableItem itemPicked = currentItem;
            bool isPlate = HoldableItem.IsPlatedDish(itemPicked);

            player.heldItem = currentItem;
            currentItem = null;
            
            // MIGRATION NOTE: Transfer the ParentId to the Player
            player.heldItem.ParentId = player.Object.Id;
            
            OnItemRemoved();

            if (isPlate)
            {
                TriggerPlateAudio(PlateAudioAction.Pickup, player);
            }
        }
    }

    public enum PlateAudioAction
    {
        Place,
        Pickup,
        ServeSuccess
    }

    public static bool IsBlindPlayer(PlayerInteract player)
    {
        if (player == null) return false;
        var controller = player.GetComponent<NetworkPlayerController>() ?? player.GetComponentInParent<NetworkPlayerController>();
        if (controller != null)
        {
            return controller.Role == PlayerRole.Blind;
        }
        if (NetworkPlayerController.Local != null)
        {
            return NetworkPlayerController.Local.Role == PlayerRole.Blind;
        }
        return false;
    }

    public void TriggerPlateAudio(PlateAudioAction action, PlayerInteract player = null)
    {
        if (player == null) player = lastInteractingPlayer;

        // Plate sounds are exclusively an auditory feedback cue for the Blind Waiter.
        // The Deaf Chef and Mute Manager actions NEVER produce plate audio for anyone.
        if (!IsBlindPlayer(player) && !VisualPing.ForceAudibleForTesting)
        {
            return;
        }

        Vector3 soundPos = itemAnchor != null ? itemAnchor.position : transform.position;
        PlayerRef targetRef = (player != null && player.Object != null) ? player.Object.InputAuthority : PlayerRef.None;

        if (Runner != null && Runner.IsRunning)
        {
            if (HasStateAuthority)
            {
                RPC_PlayPlateAudio(action, soundPos, targetRef);
            }
        }
        else
        {
            PlayPlateAudioLocally(action, soundPos);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PlayPlateAudio(PlateAudioAction action, Vector3 position, PlayerRef targetPlayer)
    {
        // Targeted feedback: only the specific player who performed the action plays the sound
        if (Runner != null && targetPlayer != PlayerRef.None && Runner.LocalPlayer != targetPlayer && !VisualPing.ForceAudibleForTesting)
        {
            return;
        }

        PlayPlateAudioLocally(action, position);
    }

    public static void PlayPlateAudioLocally(PlateAudioAction action, Vector3 position)
    {
        if (!CanLocalPlayerHearPlateAudio()) return;

        string resourcePath = "Audio/Bistro_Plate_Place";
        if (action == PlateAudioAction.Pickup)
        {
            resourcePath = "Audio/Bistro_Plate_Pickup";
        }
        else if (action == PlateAudioAction.ServeSuccess)
        {
            resourcePath = "Audio/Bistro_Plate_ServeSuccess";
        }

        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip == null) return;

        GameObject tempGo = new GameObject("Temp_PlateAudioSource");
        tempGo.transform.position = position;

        AudioSource aSrc = tempGo.AddComponent<AudioSource>();
        aSrc.clip = clip;
        aSrc.volume = 0.80f;
        aSrc.spatialBlend = 1.0f; // 100% 3D positional audio
        aSrc.rolloffMode = AudioRolloffMode.Custom;
        aSrc.minDistance = 1.5f;
        aSrc.maxDistance = 22f;

        AnimationCurve rolloffCurve = new AnimationCurve(
            new Keyframe(0.00f, 1.00f),
            new Keyframe(0.08f, 1.00f),
            new Keyframe(0.20f, 0.65f),
            new Keyframe(0.38f, 0.35f),
            new Keyframe(0.60f, 0.15f),
            new Keyframe(0.80f, 0.05f),
            new Keyframe(1.00f, 0.00f)
        );
        aSrc.SetCustomCurve(AudioSourceCurveType.CustomRolloff, rolloffCurve);

        aSrc.dopplerLevel = 0f;
        aSrc.spread = 30f;
        aSrc.priority = 64;
        aSrc.Play();

        Destroy(tempGo, clip.length + 0.1f);
    }

    public static bool CanLocalPlayerHearPlateAudio()
    {
        if (VisualPing.ForceAudibleForTesting) return true;

        if (NetworkPlayerController.Local != null)
        {
            // Deaf and Mute roles explicitly cannot hear audio
            if (NetworkPlayerController.Local.Role == PlayerRole.Deaf || NetworkPlayerController.Local.Role == PlayerRole.Mute) return false;
            return NetworkPlayerController.Local.Role == PlayerRole.Blind;
        }

        var controllers = UnityEngine.Object.FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None);
        foreach (var c in controllers)
        {
            if (c.HasInputAuthority || controllers.Length == 1)
            {
                if (c.Role == PlayerRole.Deaf || c.Role == PlayerRole.Mute) return false;
                return c.Role == PlayerRole.Blind;
            }
        }

        if (Camera.main != null)
        {
            var cam = Camera.main.GetComponent<CameraController>();
            if (cam != null)
            {
                if (cam.CurrentRole == PlayerRole.Deaf || cam.CurrentRole == PlayerRole.Mute) return false;
                if (cam.CurrentRole == PlayerRole.Blind) return true;
            }

            if (Camera.main.clearFlags == CameraClearFlags.SolidColor && Camera.main.backgroundColor == Color.black)
            {
                return true;
            }
        }

        return false;
    }

    protected void SpawnCombinedItemInHands(PlayerInteract player, GameObject prefabToSpawn)
    {
        // MIGRATION NOTE: Fusion Spawns directly from prefab, no Instantiate needed!
        NetworkObject netObj = Runner.Spawn(prefabToSpawn, player.transform.position, Quaternion.identity);

        HoldableItem newItem = netObj.GetComponent<HoldableItem>();
        player.heldItem = newItem;
        newItem.ParentId = player.Object.Id;
    }

    private void SpawnCombinedItem(GameObject prefabToSpawn)
    {
        NetworkObject netObj = Runner.Spawn(prefabToSpawn, transform.position, Quaternion.identity);

        HoldableItem newItem = netObj.GetComponent<HoldableItem>();
        currentItem = newItem;
        newItem.ParentId = Object.Id;
        
        OnItemPlaced(currentItem);
    }

    // Hooks for child classes (like the Stove) to react when an item is placed/removed
    protected virtual void OnItemPlaced(HoldableItem item) {}
    protected virtual void OnItemRemoved() {}
}
