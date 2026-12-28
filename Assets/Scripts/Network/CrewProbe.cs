#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Test driver for independent batch players and opt-in visual baseline runs. Exchange the invite locally,
// outside the report, without putting it on a process command line.
public class CrewProbe : MonoBehaviour
{
    private string directory;
    private string last;
    private float next;
    private float heartbeat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-crewProbe");
        if ((!Application.isBatchMode && !ServiceBaseline.Automated) || index < 0 || index + 1 >= args.Length ||
            !int.TryParse(args[index + 1], out int slot) || slot < 1 || slot > 4) return;
        Application.targetFrameRate = 30;
        TicketTrialEnabled = Application.isBatchMode && args.Contains("-crewTickets");
        if (args.Contains("-crewLatency"))
        {
            var network = NetworkProjectConfig.Global.NetworkConditions;
            network.Enabled = true;
            network.DelayMin = network.DelayMax = 0.15;
            network.LossChanceMin = network.LossChanceMax = 0;
            network.AdditionalJitter = network.AdditionalLoss = 0;
            NetworkProjectConfig.Global.NetworkConditions = network;
        }
        var go = new GameObject("Batch verification");
        DontDestroyOnLoad(go);
        var probe = go.AddComponent<CrewProbe>();
        probe.directory = Path.Combine(Application.dataPath, "..", "Checks", slot.ToString());
        Directory.CreateDirectory(probe.directory);
        if (ServiceBaseline.Automated)
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            go.AddComponent<ServiceBaseline>().Begin(probe.directory);
        }
    }

    private void OnApplicationQuit()
    {
        if (directory != null) File.Delete(Path.Combine(directory, "invite"));
    }

    private void Update()
    {
        CheckTimer();
        if (Time.realtimeSinceStartup < next) return;
        next = Time.realtimeSinceStartup + 0.35f;
        try
        {
            string path = Path.Combine(directory, "command");
            if (File.Exists(path))
            {
                string command = File.ReadAllText(path).Trim();
                File.Delete(path);
                Run(command);
            }
            string state = Snapshot();
            if (last == state && Time.realtimeSinceStartup < heartbeat) return;
            heartbeat = Time.realtimeSinceStartup + 10f;
            File.WriteAllText(Path.Combine(directory, "state"), state);
            if (last != state)
                File.AppendAllText(Path.Combine(directory, "events"), DateTime.UtcNow.ToString("O") + " " + state + "\n");
            last = state;
        }
        catch (Exception e)
        {
            File.AppendAllText(Path.Combine(directory, "events"), "Probe error " + e.GetType().Name + "\n");
        }
    }

    private string Snapshot()
    {
        var room = AutoKicker.Active;
        var local = NetworkPlayerController.Local;
        var game = GameManager.Instance;
        var lobby = RoleManager.Instance;
        var status = GameObject.Find("ConnectionStatus");
        string state = SceneManager.GetActiveScene().name + " runners=" + NetworkRunner.Instances.Count;
        if (status) state += " " + status.GetComponent<TMP_Text>().text;
        if (room)
        {
            string key = Path.Combine(directory, "invite");
            if (!File.Exists(key) || File.ReadAllText(key) != room.Invite) File.WriteAllText(key, room.Invite);
            state += " host=" + room.GetComponent<NetworkRunner>().IsServer;
        }
        if (lobby && lobby.IsSpawned) state += " owners=" + lobby.Roster.Claimed + " ready=" + lobby.Roster.Ready;
        if (local && local.Object && local.Object.IsValid)
            state += " local=" + local.Role + " avatars=" + FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None).Length;
        var voice = VivoxManager.Instance;
        if (local && voice) state += $" micMuted={voice.IsMuted} speakersMuted={voice.SpeakersMuted}";
        if (game && game.Object && game.Object.IsValid && (game.currentLevel == 1 || MaintenanceTrial))
        {
            state += $" shift={game.ShiftNumber} phase={game.Phase} days={game.daysRemaining} score={game.teamScore}";
            state += game.DoorsClosed ? " doors=closed" : game.LastCall ? " doors=last" : " doors=open";
            var window = FindFirstObjectByType<OrderWindow>();
            if (window && window.Object && window.Object.IsValid)
            {
                var guests = FindObjectsByType<Customer>(FindObjectsSortMode.None)
                    .Where(c => c.Object && c.Object.IsValid).ToArray();
                var front = guests.FirstOrDefault(c => c.CurrentState == Customer.CustomerState.WaitingToOrder);
                state += $" queue={window.WaitingCount} front={(front ? front.Object.Id.Raw : 0)} open={guests.Count(c => c.Open)} hold={window.AtCapacity} left={window.Walkouts}";
                state += " line=" + string.Join("/", guests.Where(c => c.InLine).OrderBy(c => c.LinePosition).Select(c => c.Object.Id.Raw));
                if (LunchTrial)
                {
                    var plan = game.Today;
                    float elapsed = DinerRhythm.Duration - game.timeRemaining;
                    string stage = plan.Kind != RestaurantEventKind.Lunch ? "normal" :
                        elapsed < plan.Start ? "before" : plan.Active(elapsed) ? "rush" :
                        elapsed < RestaurantEvent.Resume ? "quiet" : "after";
                    state += $" lunch={stage} short={guests.Count(c => c.InLine && c.StartedWaiting && c.LineBudget < Customer.LinePatience)}";
                }
            }
            if (EventTrial)
            {
                var hud = FindFirstObjectByType<GameHUD>();
                var plan = game.isGameOver ? game.Tomorrow : game.Today;
                bool shown = hud && (game.isGameOver
                    ? hud.finalScoreText.text.Contains(plan.Title) && hud.finalScoreText.text.Contains(plan.Briefing)
                    : hud.timerText.text.Contains(plan.Reminder(DinerRhythm.Duration - game.timeRemaining)));
                var crate = game.PrepCrate;
                state += $" prep={game.Selection} buffer={game.BufferAvailable} supply=[{(crate ? crate.SupplyName : "-")}] count={(crate ? crate.currentStock : -1)} plan={game.CanPlan}";
                state += $" today={game.Today.Kind} tomorrow={game.Tomorrow.Kind} eventDay={plan.Day} dish=[{plan.Dish}] shown={shown} portions={plan.OpeningPortions} beef={BeefShelf().currentStock}";
            }
            if (MaintenanceTrial)
            {
                var desk = FindFirstObjectByType<RestockStation>();
                var first = FindObjectsByType<Hob>(FindObjectsSortMode.None).First(h=>h.IsFirst);
                state += $" current={game.Today.Kind} next={game.Tomorrow.Kind} down={game.HobDown} fixed={game.Repaired} paid={game.DeliveryPaid} wait={game.DeliveryWait} rev={game.DeliveryRevision}";
                state += $" prompt=[{desk.Prompt}] busy={first.currentItem != null}";
                state += $" party={game.Party} pairCount={FindObjectsByType<Customer>(FindObjectsSortMode.None).Count(c=>c.Object && c.Object.IsValid && c.PartyMember)} hint=[{TicketHUD.ChallengeLine(game)}]";
                if (local) state += $" cue={game.CurrentCue} panel=[{local.GetComponent<PlayerInteract>().SupplyPrompt}] boxes={FindObjectsByType<HoldableItem>(FindObjectsSortMode.None).Count(item=>item.isRestockBox)}";
                if (local) state += $" feedback=[{local.GetComponent<PlayerInteract>().SupplyStatus}]";
            }
            if (SupplyTrial)
            {
                var shelf = BeefShelf();
                state += $" beef={shelf.currentStock}";
                if (local) state += $" supply=[{local.GetComponent<PlayerInteract>().SupplyStatus}]";
            }
            var seat = Seat();
            state += " stock=" + Crate().currentStock + " hands=" + string.Join("/", Players()
                .Select(p => p.GetComponent<NetworkPlayerController>().Role + "=" + (p.heldItem ? p.heldItem.itemName : "-")));
            state += " seat=" + (seat.currentOccupant ? seat.currentOccupant.CurrentState.ToString() : "-");
            if (Camera.main) state += " mask=" + Camera.main.cullingMask;
            state += " pings=" + FindObjectsByType<VisualPing>(FindObjectsSortMode.None).Length;
            state += " emotes=" + FindObjectsByType<EmoteChatBubble>(FindObjectsSortMode.None).Length;
            state += " tables=" + string.Join("/", Table.allTables.Where(t => t.seatPosition).OrderBy(t => t.name).Take(2).Select(t => t.designatedOrder));
        }
        if (local && local.Object && local.Object.IsValid)
        {
            var avatars = FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None)
                .Where(p => p.Object && p.Object.IsValid).OrderBy(p => p.Role);
            state += " positions=" + string.Join("/", avatars.Select(p => p.Role + p.transform.position.ToString("F2")));
        }
        if (TicketTrialEnabled && local && game && game.Object && game.Object.IsValid && game.IsServing)
        {
            var lamp = SignalReceiver.Instance;
            if (lamp && local.Role != PlayerRole.Blind)
                state += $" lamp={lamp.Sequence}/{ColorUtility.ToHtmlStringRGB(lamp.Signal)}/{lamp.Lit}";
            state += TicketState(local.Role);
        }
        return state;
    }

    private string scheduled;

    internal static readonly bool MaintenanceTrial = Application.isBatchMode && Environment.GetCommandLineArgs().Contains("-maintenanceTrial");
    internal static readonly bool FaultFirst = Environment.GetCommandLineArgs().Contains("-faultFirst");
    internal static readonly bool LunchTrial = Environment.GetCommandLineArgs().Contains("-lunchTrial");
    private static readonly bool EventTrial = Environment.GetCommandLineArgs().Contains("-eventTrial");
    private static readonly bool SupplyTrial = Environment.GetCommandLineArgs().Contains("-supplyTrial");
    private static IngredientCrate BeefShelf() => FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None)
        .First(c => c.ingredientPrefab && c.ingredientPrefab.name == "BeefStrips");

    private static IngredientCrate Crate() => FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None)
        .Where(c => !c.isInfiniteStock && c.ingredientPrefab).OrderBy(c => c.Object.Id.Raw).First();

    private static Table Seat() => Table.allTables.Where(t => t.seatPosition)
        .OrderBy(t => t.Object.Id.Raw).First();

    private static PlayerInteract[] Players() => FindObjectsByType<PlayerInteract>(FindObjectsSortMode.None)
        .Where(p => p.Object && p.Object.IsValid).OrderBy(p => p.Object.Id.Raw).ToArray();

    private static void Approach(PlayerInteract player, Transform station, float offset)
    {
        var position = station.position + Vector3.back * 1.1f + Vector3.right * offset + Vector3.up * 0.5f;
        player.transform.SetPositionAndRotation(position, Quaternion.identity);
        var body = player.GetComponent<Rigidbody>();
        if (body) body.position = position;
    }

    private static void Prepare(string trial, GameManager game)
    {
        if (!game || !game.HasStateAuthority || !game.IsServing) return;
        var runner = game.Runner;
        foreach (var actor in Players())
        {
            if (actor.heldItem)
            {
                var old = actor.heldItem;
                actor.heldItem = null;
                runner.Despawn(old.Object);
            }
            var role = actor.GetComponent<NetworkPlayerController>().Role;
            if (trial == "stock")
            {
                var crate = Crate();
                crate.currentStock = 1;
                if (role != PlayerRole.Mute)
                    Approach(actor, crate.transform, role == PlayerRole.Blind ? -0.64f : 0.64f);
            }
            else if (role == PlayerRole.Blind)
            {
                var seat = Seat();
                Approach(actor, seat.transform, 0);
                if (seat.currentOccupant) runner.Despawn(seat.currentOccupant.Object);
                var manager = FindFirstObjectByType<CustomerManager>();
                var guest = runner.Spawn(manager.customerPrefab, seat.seatPosition.position,
                    Quaternion.identity).GetComponent<Customer>();
                seat.currentOccupant = guest;
                guest.assignedTable = seat;
                guest.myOrder = "Lumpia";
                guest.customerType = Customer.CustomerType.Standard;
                guest.CurrentState = Customer.CustomerState.WaitingForFood;
                guest.currentPatience = 60;
                var dish = RecipeDatabase.Instance.GetRecipeByName("Lumpia").platedPrefab;
                actor.heldItem = runner.Spawn(dish).GetComponent<HoldableItem>();
                actor.heldItem.ParentId = actor.Object.Id;
            }
        }
    }

    private void CheckTimer()
    {
        if (scheduled == null) return;
        var game = GameManager.Instance;
        if (!game || !game.Object || !game.Object.IsValid || game.timeRemaining > 0.1f) return;
        scheduled = null;
        var actor = NetworkPlayerController.Local.GetComponent<PlayerInteract>();
        var open = TicketTrialEnabled ? Tickets() : null;
        var target = open == null ? Seat() : open.Length == 1 ? open[0].assignedTable : null;
        if (!game.IsServing || !target || !target.currentOccupant || !actor.heldItem)
        {
            File.AppendAllText(Path.Combine(directory, "events"), "Deadline missed locally\n");
            return;
        }
        target.Interact(actor);
        File.AppendAllText(Path.Combine(directory, "events"), $"Delivery sent to {target.name} with {game.timeRemaining:F3}s remaining\n");
    }

    // Ticket fixtures run only in an explicitly armed batch build. Players still
    // send the real interaction and dispatch RPCs from their own machines.
    internal static bool TicketTrialEnabled { get; private set; }
    private static Customer[] Tickets() => FindObjectsByType<Customer>(FindObjectsSortMode.None)
        .Where(c => c.Object && c.Object.IsValid && c.Open).OrderBy(c => c.Ticket).ToArray();

    private static string TicketState(PlayerRole role)
    {
        var pass = Table.allTables.First(t => !t.seatPosition);
        var plate = Customer.Plate(pass.currentItem);
        var game = GameManager.Instance;
        var hand = PlateRoutes.Source(game.Runner, PlayerInteract.Command.RouteHands);
        int Route(HoldableItem item) => item ? Tickets().FirstOrDefault(c => c.RoutedPlate == item.Object.Id)?.Ticket ?? 0 : 0;
        string result = $" booking={game.Booking} notice={TicketHUD.ReservationLine(game)} priority={game.DispatchPriority} routes={Route(pass.currentItem)}/{Route(hand)} pass=" +
            (plate ? plate.recipeName : "-");
        foreach (var c in Tickets())
            result += (c.ChoiceOpen ? $" offer{c.Ticket}={c.Proposal ?? "pending"}" : "") +
                (c.TipEligible ? $" bonus{c.Ticket}={Customer.ChangeTip}" : "") +
                $" [{TicketHUD.Slip(c, role)};v{c.Revision};{c.CurrentState};" +
                (c.assignedTable && c.assignedTable.currentItem ? "plate" : "-") + "]";
        return result;
    }

    private static PlayerInteract.Request savedDispatch;

    private static void TicketTrial(string action, PlayerInteract actor)
    {
        var args = action.Split(':');
        var game = GameManager.Instance;
        var runner = game.Runner;
        var manager = FindFirstObjectByType<CustomerManager>();
        var pass = Table.allTables.First(t => !t.seatPosition);
        var window = manager.orderWindow;
        PlayerInteract Owner(PlayerRole role) => Players().First(p => p.GetComponent<NetworkPlayerController>().Role == role);
        Customer Guest() => Tickets().First(c => c.Ticket == int.Parse(args[2]));
        void Move(PlayerInteract who, Transform station, Vector3 side)
        {
            var pos = station.position + side * 1.1f;
            pos.y = 1;
            who.GetComponent<Fusion.Addons.Physics.NetworkRigidbody>().Teleport(pos, Quaternion.LookRotation(-side));
        }
        switch (args[1])
        {
            case "shelf":
                BeefShelf().SetBoxOpen(true);
                BeefShelf().Interact(actor);
                return;
            case "repair":
                FindObjectsByType<Hob>(FindObjectsSortMode.None).First(h=>h.IsFirst).Interact(actor);
                return;
            case "shopPress":
                FindFirstObjectByType<RestockStation>().Interact(actor);
                return;
            case "oldShop":
                var desk = FindFirstObjectByType<RestockStation>();
                var old = actor.Capture(desk, PlayerInteract.Command.Use);
                old.Revision--;
                actor.RPC_Perform(desk, old);
                return;
            case "buy":
                var terminal = FindFirstObjectByType<RestockStation>();
                terminal.SetTerminalOpen(true);
                terminal.Interact(actor);
                return;
            case "take": window.Interact(actor); return;
            case "close":
                if (game.HasStateAuthority) game.timeRemaining = 2;
                return;
            case "pass": pass.Interact(actor); return;
            case "table": Guest().assignedTable.Interact(actor); return;
            case "send":
                actor.Send(Guest(), Enum.Parse<PlayerInteract.Command>(args[3]), args.Length > 4 ? args[4] : "");
                return;
            case "priority":
                actor.Send(game, Enum.Parse<PlayerInteract.Command>(args[2]));
                return;
            case "save":
                savedDispatch = actor.Capture(Guest(), PlayerInteract.Command.Designate);
                savedDispatch.Recipe = "Beef Tapa";
                return;
            case "replay":
                // Refresh transport metadata so the guest/shift guards must reject it.
                var fresh = actor.Capture(Guest(), PlayerInteract.Command.Designate);
                savedDispatch.Sequence = fresh.Sequence;
                savedDispatch.Tick = fresh.Tick;
                actor.RPC_Perform(Guest(), savedDispatch);
                return;
            case "twice":
                var seat = Guest().assignedTable;
                var delivery = actor.Capture(seat, PlayerInteract.Command.Use);
                actor.RPC_Perform(seat, delivery);
                actor.RPC_Perform(seat, delivery);
                return;
            case "stale":
                var guest = Guest();
                var request = actor.Capture(guest, PlayerInteract.Command.Next);
                request.OrderRevision--;
                actor.RPC_Perform(guest, request);
                return;
        }
        if (!game.HasStateAuthority || !game.IsServing) return;
        var waiter = Owner(PlayerRole.Blind);
        var chef = Owner(PlayerRole.Deaf);
        switch (args[1])
        {
            case "atShelf": Move(chef, BeefShelf().transform, Vector3.back); break;
            case "atHob": Move(chef, FindObjectsByType<Hob>(FindObjectsSortMode.None).First(h=>h.IsFirst).transform, Vector3.forward); break;
            case "bothShop":
                var terminalLocation = FindFirstObjectByType<RestockStation>().transform;
                Move(chef, terminalLocation, Vector3.left);
                Move(waiter, terminalLocation, Vector3.back);
                break;
            case "atShop": Move(chef, FindFirstObjectByType<RestockStation>().transform, Vector3.left); break;
            case "discard":
                if (chef.heldItem && chef.heldItem.itemName == "BeefStrips")
                {
                    var discarded = chef.heldItem;
                    chef.heldItem = null;
                    runner.Despawn(discarded.Object);
                }
                break;
            case "fund": game.AddScore(20); break;
            case "sample":
            case "admit":
            case "offer":
            case "guest":
                var c = runner.Spawn(manager.customerPrefab, window.customerStandPoint.position, Quaternion.identity)
                    .GetComponent<Customer>();
                if (args[1] == "sample")
                {
                    c.SetCustomerType(Customer.CustomerType.Standard);
                    c.myOrder = "Lumpia";
                    game.Admit(c, .1f);
                }
                else if (args[1] == "admit")
                {
                    c.SetCustomerType(game.NextGuest(args[3] == "vip" ? .3f : .8f));
                    game.Admit(c);
                }
                else c.SetCustomerType(args[1] == "offer" ? Customer.CustomerType.Karen : Customer.CustomerType.Standard);
                if (args[1] != "sample") c.myOrder = args[2];
                if (args[1] == "guest") c.currentPatience = 165;
                c.CurrentState = Customer.CustomerState.WaitingToOrder;
                window.TryAssignCustomer(c);
                Move(waiter, window.transform, Vector3.forward);
                break;
            case "late": Guest().currentPatience = Guest().maxPatience - Customer.ReservationSeconds; break;
            case "age": Guest().currentPatience = .5f; break;
            case "change":
                var changed = Guest();
                changed.myOrder = args[3];
                changed.IssueRequest();
                break;
            case "cook":
                if (chef.heldItem) return;
                var dish = RecipeDatabase.Instance.GetRecipeByName(args[2]).platedPrefab;
                chef.heldItem = runner.Spawn(dish).GetComponent<HoldableItem>();
                chef.heldItem.ParentId = chef.Object.Id;
                Move(chef, pass.transform, Vector3.forward);
                break;
            case "collect": Move(waiter, pass.transform, Vector3.back); break;
            case "approach": Move(waiter, Guest().assignedTable.transform, Vector3.back); break;
        }
    }

    private void Trial(string command)
    {
        var local = NetworkPlayerController.Local;
        if (!local || !GameManager.Instance) return;
        var actor = local.GetComponent<PlayerInteract>();
        if (TicketTrialEnabled && command == "relight")
        {
            ManagerMonitorUI.Instance.BroadcastDishSignal("Beef Tapa", ManagerMonitorUI.RecipeColors["Beef Tapa"]);
            return;
        }
        if (TicketTrialEnabled && command.StartsWith("ticket:"))
        {
            TicketTrial(command, actor);
            return;
        }
        switch (command)
        {
            case "window":
                FindFirstObjectByType<OrderWindow>().Interact(actor);
                break;
            case "stock":
            case "dish":
                Prepare(command, GameManager.Instance);
                break;
            case "pickup":
                Crate().SetBoxOpen(true);
                Crate().Interact(actor);
                break;
            case "deliver":
                Seat().Interact(actor);
                break;
            case "deadline":
                scheduled = command;
                break;
            case "cues":
                var ping = local.GetComponent<PingSystem>();
                ping.TriggerPing(FindFirstObjectByType<OrderWindow>().transform.position + Vector3.up);
                ping.TriggerPing(Table.allTables.First(t => !t.seatPosition).transform.position + Vector3.up);
                ping.TriggerPing(Seat().transform.position + Vector3.up * 0.9f);
                ping.BroadcastSignal(ManagerMonitorUI.RecipeColors["Lumpia"]);
                actor.Send(local.GetComponent<EmoteSystem>(), PlayerInteract.Command.Emote, emote: 1);
                break;
        }
    }

    private void Run(string command)
    {
        if (command == "quit") { Application.Quit(); return; }
        if (command == "leave") { AutoKicker.Active.Leave(); return; }
        if (command == "cancel") { GameObject.Find("CloseButton").GetComponent<Button>().onClick.Invoke(); return; }
        if (command == "host" || command == "invalid" || command.StartsWith("join"))
        {
            FindFirstObjectByType<MainMenuUI>().OnPlayClicked();
            if (command != "host")
            {
                var code = command == "invalid" ? "INVALID" :
                    File.ReadAllText(Path.Combine(directory, "..", int.Parse(command.Substring(4)).ToString(), "invite"));
                GameObject.Find("InviteCode").GetComponent<TMP_InputField>().text = code;
            }
            GameObject.Find(command == "host" ? "HostButton" : "JoinButton").GetComponent<Button>().onClick.Invoke();
            return;
        }
        if (Enum.TryParse(command, out PlayerRole role))
        {
            LobbyUI.Instance.OpenRoleSelection();
            LobbyUI.Instance.SelectRolePreview(role);
            LobbyUI.Instance.ConfirmRoleSelection();
        }
        Trial(command);
        if (command == "start") RoleManager.Instance.TryStartLevel();
        var game = GameManager.Instance;
        if (command == "portion" || command == "buffer")
        {
            var choice = command == "portion" ? PrepChoice.Portion : PrepChoice.BurnBuffer;
            if (game.HasStateAuthority && game.CanPlan)
                GameObject.Find(choice.ToString()).GetComponent<Button>().onClick.Invoke();
            else game.TogglePrep(choice, game.ShiftNumber);
        }
        if (command == "expire" && game.HasStateAuthority) game.timeRemaining = 0.25f;
        if (command == "next") game.RequestRestart(game.ShiftNumber);
        if (command == "return") game.ReturnToLobby();
        if (command == "designate" || command == "change")
        {
            var tables = Table.allTables.Where(t => t.seatPosition).OrderBy(t => t.name).Take(2).ToArray();
            tables[0].DesignateOrder(command == "change" ? "" : "Lumpia");
            tables[1].DesignateOrder(command == "change" ? "Beef Tapa" : "Tocino");
        }
    }
}
#endif
