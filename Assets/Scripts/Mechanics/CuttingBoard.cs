using Fusion;
using UnityEngine;

public class CuttingBoard : Appliance
{
    [Header("Chopping Settings")]
    [Tooltip("Optional transform for a decorative knife that animates on chop.")]
    public Transform knifeTransform;

    [Networked, OnChangedRender(nameof(OnChopProgressChanged))]
    private int _networkedCurrentChops { get; set; }
    private int _offlineCurrentChops;
    public int currentChops
    {
        get
        {
            try { if (Object != null && Object.IsValid) return _networkedCurrentChops; } catch { }
            return _offlineCurrentChops;
        }
        set
        {
            try { if (Object != null && Object.IsValid) { _networkedCurrentChops = value; return; } } catch { }
            _offlineCurrentChops = value;
        }
    }

    [Networked]
    private int _networkedTargetChops { get; set; }
    private int _offlineTargetChops;
    public int targetChops
    {
        get
        {
            try { if (Object != null && Object.IsValid) return _networkedTargetChops; } catch { }
            return _offlineTargetChops;
        }
        set
        {
            try { if (Object != null && Object.IsValid) { _networkedTargetChops = value; return; } } catch { }
            _offlineTargetChops = value;
        }
    }

    public CookingProgressBar progressBar;

    private Vector3 initialKnifePos;
    private Quaternion initialKnifeRot;
    private float knifeBounceTimer = 0f;

    private void Start()
    {
        if (progressBar == null)
        {
            progressBar = gameObject.AddComponent<CookingProgressBar>();
            progressBar.offset = new Vector3(0, 0.8f, 0);
        }
        if (progressBar != null)
        {
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            progressBar.roleFilter = CookingProgressBar.BarRoleFilter.DeafOnly;
            progressBar.EnsureUIHierarchy();
            progressBar.Hide();
        }

        if (knifeTransform != null)
        {
            initialKnifePos = knifeTransform.localPosition;
            initialKnifeRot = knifeTransform.localRotation;
        }
    }

    public override void Render()
    {
        base.Render();
        UpdateProgressBar();
    }

    private void Update()
    {
        // Animate knife chop bounce
        if (knifeTransform != null && knifeBounceTimer > 0f)
        {
            knifeBounceTimer -= Time.deltaTime * 6f;
            float chopAngle = Mathf.Sin(knifeBounceTimer * Mathf.PI) * 25f;
            knifeTransform.localRotation = initialKnifeRot * Quaternion.Euler(chopAngle, 0, 0);
            if (knifeBounceTimer <= 0f)
            {
                knifeTransform.localPosition = initialKnifePos;
                knifeTransform.localRotation = initialKnifeRot;
            }
        }
    }

    protected override void ProcessInteraction(PlayerInteract player)
    {
        // 1. If player has an item and board is empty -> Place item
        if (player.heldItem != null && currentItem == null)
        {
            base.ProcessInteraction(player);
            if (currentItem != null && currentItem.choppedPrefab != null)
            {
                targetChops = Mathf.Max(1, currentItem.chopsRequired);
                currentChops = 0;
            }
            else
            {
                targetChops = 0;
                currentChops = 0;
            }
            UpdateProgressBar();
            return;
        }

        // 2. If board has an item and player is empty-handed
        if (currentItem != null && player.heldItem == null)
        {
            // If item needs chopping, execute a chop!
            if (currentItem.choppedPrefab != null && currentChops < targetChops)
            {
                currentChops++;
                RPC_PlayChopFX();
                UpdateProgressBar();

                // If chopping is complete, transform item to chopped version
                if (currentChops >= targetChops)
                {
                    TransformItem(currentItem.choppedPrefab);
                    currentChops = 0;
                    targetChops = 0;
                    UpdateProgressBar();
                }
                return;
            }

            // Otherwise, pick the finished/chopped item up!
            targetChops = 0;
            currentChops = 0;
            base.ProcessInteraction(player);
            UpdateProgressBar();
        }
    }

    protected override void OnItemRemoved()
    {
        base.OnItemRemoved();
        currentChops = 0;
        targetChops = 0;
        UpdateProgressBar();
    }

    private void TransformItem(GameObject newPrefab)
    {
        if (newPrefab == null || currentItem == null) return;

        Runner.Despawn(currentItem.Object);

        NetworkObject netObj = Runner.Spawn(newPrefab, transform.position, Quaternion.identity);
        HoldableItem newItem = netObj.GetComponent<HoldableItem>();
        currentItem = newItem;
        newItem.ParentId = Object.Id;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PlayChopFX()
    {
        knifeBounceTimer = 1f;
    }

    private void OnChopProgressChanged()
    {
        UpdateProgressBar();
    }

    public void UpdateProgressBar()
    {
        if (progressBar == null) return;

        if (currentItem != null && currentItem.choppedPrefab != null && targetChops > 0)
        {
            float progress = Mathf.Clamp01((float)currentChops / targetChops);
            progressBar.barType = CookingProgressBar.BarType.Cooking;
            progressBar.SetColor(CookingProgressBar.GreenColor);
            progressBar.SetProgress(progress);
        }
        else
        {
            progressBar.Hide();
        }
    }
}
