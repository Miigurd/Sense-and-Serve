using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : NetworkBehaviour
{
    [Tooltip("The empty GameObject where the player physically holds items.")]
    public Transform holdPoint;
    
    // MIGRATION NOTE: State Authority (Server) updates this, so it must be [Networked]
    [Networked, HideInInspector]
    public HoldableItem heldItem { get; set; }

    // A request describes the state the player saw. Only the host decides what
    // the interaction does, using its own player, station and physics state.
    public enum Command { Use, Designate, Ping, Signal, Emote, Call, Repeat, Priority, Next, Out, WindowFirst, PassFirst, RoutePass, RouteHands, Recall, KeepOrder, AcceptChange, Late }

    public struct Request : INetworkStruct
    {
        public int Sequence, Shift, Tick, Revision, Stock, Ticket, OrderRevision, DispatchVersion;
        public NetworkId Game, Hands, Item, Customer;
        public Command Kind;
        public Vector3 Position;
        public Color Color;
        public int Emote;
        public NetworkString<_32> Recipe;
    }

    private int nextSequence;
    private int lastReceived;

    internal Request Capture(NetworkBehaviour target, Command kind)
    {
        var game = GameManager.Instance;
        var request = new Request
        {
            Sequence = ++nextSequence, Tick = Runner.Tick.Raw, Kind = kind,
            Game = game.Object.Id, Shift = game.ShiftNumber, DispatchVersion = game.DispatchVersion,
            Hands = heldItem ? heldItem.Object.Id : default
        };
        if (target is RestockStation) request.Revision = game.DeliveryRevision;
        if (target is Appliance station)
        {
            request.Revision = station.Revision;
            if (station.currentItem) request.Item = station.currentItem.Object.Id;
            if (station is IngredientCrate crate) request.Stock = crate.currentStock;
            if (station is Table table && table.currentOccupant)
                request.Customer = table.currentOccupant.Object.Id;
        }
        var guest = target as Customer;
        if (target is Table seat) guest = seat.currentOccupant;
        if (guest)
        {
            request.Customer = guest.Object.Id;
            request.Ticket = guest.Ticket;
            request.OrderRevision = guest.Revision;
        }
        if (kind == Command.RoutePass || kind == Command.RouteHands)
        {
            var plate = PlateRoutes.Source(Runner, kind);
            if (plate) request.Item = plate.Object.Id;
        }
        if (target is OrderWindow window)
        {
            var customer = window.GetWaitingCustomer();
            if (customer) request.Customer = customer.Object.Id;
        }
        return request;
    }

    internal void Send(NetworkBehaviour target, Command kind = Command.Use, string recipe = "",
        Vector3 position = default, Color color = default, int emote = 0)
    {
        if (!HasInputAuthority || !GameManager.Instance || !GameManager.ActionsAllowed || !target ||
            !target.Object || !target.Object.IsValid || recipe == null || recipe.Length > 32) return;
        var request = Capture(target, kind);
        if (kind == Command.AcceptChange || kind == Command.KeepOrder)
        {
            if (target is not Customer choice || !choice.ChoiceOpen || string.IsNullOrEmpty(choice.Proposal)) return;
            recipe = choice.Proposal;
        }
        request.Recipe = recipe;
        request.Position = position;
        request.Color = color;
        request.Emote = emote;
        RPC_Perform(target, request);
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    internal void RPC_Perform(NetworkBehaviour target, Request request, RpcInfo info = default)
    {
        var sender = Runner.GameMode == GameMode.Single ? Runner.LocalPlayer : info.Source;
        Perform(sender, target, request);
    }

    internal void Perform(PlayerRef sender, NetworkBehaviour target, Request request)
    {
        if (!HasStateAuthority || sender != Object.InputAuthority || !Runner.IsPlayerValid(sender) ||
            !Runner.TryGetPlayerObject(sender, out var avatar) || avatar != Object ||
            request.Sequence <= lastReceived) return;

        // Consume rejected requests too. Replaying one after moving closer must fail.
        lastReceived = request.Sequence;
        var game = GameManager.Instance;
        int age = Runner.Tick.Raw - request.Tick;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (CrewProbe.TicketTrialEnabled && game && game.Object && game.Object.IsValid && !game.IsServing &&
            target is Table && request.Kind == Command.Use)
            Debug.Log("[Tickets] Late table interaction reached closed host");
#endif
        if (!game || !game.Object || !game.Object.IsValid || game.Runner != Runner ||
            game.Object.Id != request.Game || !game.IsServing || game.ShiftNumber != request.Shift ||
            age < 0 || age * Runner.DeltaTime > 1f ||
            !target || !target.isActiveAndEnabled || !target.Object || !target.Object.IsValid ||
            !target.HasStateAuthority || target.Runner != Runner) return;

        var role = GetComponent<NetworkPlayerController>().Role;
        if (request.Kind == Command.Priority || request.Kind == Command.WindowFirst || request.Kind == Command.PassFirst)
        {
            if (role != PlayerRole.Mute || game.DispatchVersion != request.DispatchVersion) return;
            if (target == game)
            {
                if (request.Kind == Command.WindowFirst) game.Prioritize(GameManager.WindowFirst);
                if (request.Kind == Command.PassFirst) game.Prioritize(GameManager.PassFirst);
                return;
            }
        }
        if (target is Customer guest)
        {
            if (!guest.Open || guest.Object.Id != request.Customer || guest.Ticket != request.Ticket ||
                guest.Revision != request.OrderRevision) return;
            if ((request.Kind == Command.AcceptChange || request.Kind == Command.KeepOrder) &&
                (role != PlayerRole.Mute || !guest.ChoiceOpen || request.Recipe.ToString() != guest.Proposal)) return;
            if (request.Kind == Command.Recall && role == PlayerRole.Blind)
                guest.SendPrivateRequest();
            else if (request.Kind == Command.RoutePass || request.Kind == Command.RouteHands)
            {
                if (role != PlayerRole.Mute) return;
                var plate = PlateRoutes.Source(Runner, request.Kind);
                if (plate && plate.Object.Id == request.Item) PlateRoutes.Refresh(Runner, guest, plate);
            }
            else
            {
                int before = guest.Revision;
                guest.Dispatch(role, request.Kind, request.Recipe.ToString());
                if (request.Kind == Command.Designate && guest.Revision != before &&
                    ManagerMonitorUI.RecipeColors.TryGetValue(guest.Posted.ToString(), out var color) &&
                    TryGetComponent<PingSystem>(out var ping)) ping.ApplySignal(color);
            }
            return;
        }

        if (request.Kind == Command.Use)
        {
            if (target is not IInteractable || !InReach(target) ||
                request.Hands != (heldItem ? heldItem.Object.Id : default) ||
                (heldItem && heldItem.ParentId != Object.Id)) return;

            if (target is Appliance appliance && Matches(appliance, request))
                appliance.ApplyInteraction(this);
            else if (target is RestockStation restock && request.Revision == game.DeliveryRevision)
                restock.ProcessOrder(this);
            else if (target is OrderWindow window && (role == PlayerRole.Blind || Runner.GameMode == GameMode.Single))
                window.TakeOrder(request.Customer);
            return;
        }

        // Dispatch is remote by design. Only the manager may operate it.
        if (role != PlayerRole.Mute) return;
        switch (request.Kind)
        {
            case Command.Designate when target is Table table && Matches(table, request):
                table.ApplyDesignation(request.Recipe.ToString());
                break;
            case Command.Ping when target is PingSystem ping && ping.Object == Object:
                ping.ApplyPing(request.Position);
                break;
            case Command.Signal when target is PingSystem signal && signal.Object == Object:
                signal.ApplySignal(request.Color);
                break;
            case Command.Signal when target is SignalButton button:
                button.ApplySignal();
                break;
            case Command.Emote when target is EmoteSystem emotes && emotes.Object == Object:
                emotes.ApplyEmote(request.Emote);
                break;
        }
    }

    private static bool Matches(Appliance station, Request request)
    {
        var item = station.currentItem;
        if (request.Revision != station.Revision || request.Item != (item ? item.Object.Id : default) ||
            (item && item.ParentId != station.Object.Id)) return false;
        if (station is IngredientCrate crate && request.Stock != crate.currentStock) return false;
        if (station is Table seat && seat.currentOccupant &&
            (request.Ticket != seat.currentOccupant.Ticket || request.OrderRevision != seat.currentOccupant.Revision))
            return false;
        if (station is Table table && request.Customer !=
            (table.currentOccupant ? table.currentOccupant.Object.Id : default)) return false;
        return true;
    }

    private Collider[] Nearby()
    {
        Vector3 center = transform.position + Vector3.up * 0.5f + transform.forward * 0.6f;
        return Physics.OverlapSphere(center, 1.8f);
    }

    [Networked] private NetworkString<_64> supplyMessage { get; set; }
    [Networked] private TickTimer messageEnd { get; set; }

    public string SupplyStatus => messageEnd.ExpiredOrNotRunning(Runner) ? "" : supplyMessage.ToString();

    // The Waiter cannot see world-space labels. Mirror only the local interaction.
    public string SupplyPrompt
    {
        get
        {
            if (RestockStation.OpenPanel) return RestockStation.OpenPanel.Prompt;
            var crate = IngredientCrate.OpenCrate;
            if (crate && crate.Object && crate.Object.IsValid && crate.ingredientPrefab && heldItem && heldItem.isRestockBox)
                return crate.isInfiniteStock || crate.currentStock >= crate.maxStock
                    ? "No refill needed" : $"[SPACE] Refill {crate.ingredientPrefab.name} / {crate.currentStock} left";
            return SupplyStatus;
        }
    }

    internal void ResetSupplyFeedback()
    {
        messageEnd = default;
        supplyMessage = "";
    }

    internal void SupplyMessage(string text)
    {
        supplyMessage = text;
        messageEnd = TickTimer.CreateFromSeconds(Runner, 3);
    }

    private bool InReach(NetworkBehaviour target)
    {
        foreach (var hit in Nearby())
            if (ReferenceEquals(hit.GetComponentInParent<IInteractable>(), target)) return true;
        return false;
    }

    private void Update()
    {
        // MIGRATION NOTE: IsOwner becomes HasInputAuthority for reading local button presses
        if (!HasInputAuthority || PauseMenuUI.IsPaused || ManagerMonitorUI.BlocksWorld) return;

        // Use Spacebar to interact with objects in the world
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            InteractWithClosest();
    }

    public void InteractWithClosest()
    {
        if (!GameManager.ActionsAllowed) return;
        Collider[] hits = Nearby();

        float closestDistance = float.MaxValue;
        IInteractable closestInteractable = null;

        // Find the closest one if there are multiple
        foreach (var hit in hits)
        {
            IInteractable interactable = hit.GetComponent<IInteractable>() ?? hit.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                float dist = Vector3.Distance(transform.position, hit.transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestInteractable = interactable;
                }
            }
        }

        // Interact with the closest object found
        if (closestInteractable != null)
        {
            closestInteractable.Interact(this);
        }
    }
}
