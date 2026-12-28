using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Command = PlayerInteract.Command;

// Local-only prototype. All decisions go through the avatar's validated action RPC.
public sealed partial class TicketHUD : MonoBehaviour
{
    private enum Focus { Window, Pass, Table }
    private Focus focus;
    private GameManager game;
    private Table pass;
    private OrderWindow window;
    private readonly List<Customer> calls = new();
    private Customer selected;
    private StationReadout stations;
    private int lastDestination;
    private float nextRecall;
    private Fusion.NetworkId passId;
    private string route, priority;
    private AudioClip bell;
    private int announcedShift, cueShift;
    private EventCue lastCue;

    public static int EventSound(EventCue signal, PlayerRole role) =>
        role == PlayerRole.Deaf ? -1 : signal switch
        {
            EventCue.Briefing => 5,
            EventCue.Pressure => 6,
            EventCue.Ready => 7,
            EventCue.Paid => 8,
            _ => -1
        };
    private WaiterNavigation navigation;
    private bool spatial = true;

    private void OnDisable() => navigation?.Stop();
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) { pressing = false; navigation?.Stop(); }
    }
    private HoldableItem carrying;
    private List<RecipeData> menu;
    private int day;
    private float refresh, nextSound, until;
    private string message, ready, directions, carriedDish;
    private AudioSource cue, result;
    private AudioClip[] clips;
    private GUIStyle text;
    private static TicketHUD active;

    private void Awake()
    {
        game = GetComponent<GameManager>();
        PrepareDiner();
        active = this;
    }

    private void OnDestroy()
    {
        navigation?.Dispose();
        if (active == this) active = null;
        if (clips != null) foreach (var clip in clips) Destroy(clip);
    }

    private bool Visible => game && game.Object && game.Object.IsValid && game.IsServing &&
        NetworkPlayerController.Local && !PauseMenuUI.IsPaused;

    public static void Notify(int ticket, bool success, int tip = 0)
    {
        if (!active || !active.Visible) return;
        active.message = $"#{ticket}  " + (success ? "Served" : "Not served. Plate still on table.");
        if (tip > 0) active.message += $"   /   Team tip +${tip}";
        active.until = Time.unscaledTime + 4;
        if (!success && NetworkPlayerController.Local.Role == PlayerRole.Blind && !Application.isBatchMode)
        {
            active.EnsureAudio();
            active.result.PlayOneShot(active.clips[3]);
        }
    }

    private void Refresh()
    {
        refresh = Time.unscaledTime + 0.12f;
        if (day != game.ShiftNumber || lastRole != NetworkPlayerController.Local.Role)
        {
            day = game.ShiftNumber;
            lastRole = NetworkPlayerController.Local.Role;
            focus = Focus.Window;
            until = 0;
            selected = null;
            carrying = null;
            menu = RecipeDatabase.Instance.GetRecipesForLevel(game.currentLevel);
            newest = 0;
            pressing = false;
            lastDestination = 0;
            passId = default;
            nextRecall = 0;
            stations = new StationReadout();
        }
        if (!pass) pass = Table.allTables.Find(t => t && !t.seatPosition && t.Runner == game.Runner);
        if (!window) window = FindFirstObjectByType<OrderWindow>();
        calls.Clear();
        foreach (var c in FindObjectsByType<Customer>(FindObjectsSortMode.None))
            if (c.Object && c.Object.IsValid && c.Runner == game.Runner && c.Open) calls.Add(c);
        calls.Sort((a,b) => a.Ticket.CompareTo(b.Ticket));
        bool lostFocus = focus == Focus.Table && (!selected || !calls.Contains(selected));
        bool lost = !selected || !calls.Contains(selected);
        var local = NetworkPlayerController.Local;
        if (local.Role == PlayerRole.Deaf)
        {
            if (lost || selected.Posted.Length == 0) selected = calls.FirstOrDefault(c => c.Posted.Length > 0);
        }
        else if (lost)
        {
            selected = calls.FirstOrDefault();
            if (focus == Focus.Table) focus = Focus.Window;
        }
        stations.Refresh(local.Role);
        priority = game.DispatchPriority switch
        {
            GameManager.WindowFirst => "  / ! Window",
            GameManager.PassFirst => "  / ! Pass",
            > 0 => $"  / ! #{game.DispatchPriority}",
            _ => ""
        };
        var onPass = pass ? pass.currentItem : null;
        var plate = Customer.Plate(onPass);
        var id = plate ? onPass.Object.Id : default;
        if (id != passId && plate && local.Role != PlayerRole.Deaf && !Application.isBatchMode)
        {
            EnsureAudio();
            if (!bell) bell = Resources.Load<AudioClip>("Audio/Bistro_ServiceBell_Ping");
            if (bell) result.PlayOneShot(bell, .55f);
        }
        passId = id;
        ready = plate ? "READY  " + plate.recipeName + Destination(onPass) :
            onPass ? "Pass occupied" : "Pass clear";
        if (local.Role == PlayerRole.Mute && window && window.Object && window.Object.IsValid)
        {
            if (window.WaitingCount > 0)
                ready += $"   / Line {window.WaitingCount}" + (window.AtCapacity ? " · Hold" : "");
            var guest = window.GetWaitingCustomer();
            if (window.WaitingCount == 0 && guest && guest.Object && guest.Object.IsValid && guest.CurrentState == Customer.CustomerState.WaitingToOrder)
                ready += "   / Guest waiting";
        }

        var item = PlateRoutes.Source(game.Runner, Command.RouteHands);
        var held = Customer.Plate(item);
        route = held ? "Waiter   " + held.recipeName + Destination(item) : null;
        if (local.Role != PlayerRole.Blind) return;
        if (calls.Count > 0 && calls[^1].Ticket > newest)
        {
            selected = calls[^1];
            newest = selected.Ticket;
            focus = Focus.Table;
            pressing = false;
        }
        else if (lostFocus && plate && !held)
            focus = Focus.Pass;

        // A lost private reply can be requested again without broadcasting the recipe.
        if (Time.unscaledTime >= nextRecall)
        {
            var missing = calls.FirstOrDefault(c => string.IsNullOrEmpty(c.WaiterRequest));
            if (missing)
            {
                nextRecall = Time.unscaledTime + 1;
                local.GetComponent<PlayerInteract>().Send(missing, Command.Recall);
            }
        }
        var destination = held ? Match(item) : null;
        int number = destination ? destination.Ticket : 0;
        if (item != carrying || number != lastDestination)
        {
            pressing = false;
            if (lastDestination > 0 && !item) focus = plate ? Focus.Pass : Focus.Window;
            carrying = item;
            carriedDish = held ? held.recipeName : null;
            lastDestination = number;
            if (destination)
            {
                selected = destination;
                focus = Focus.Table;
                PlayFocus();
            }
        }
    }

    private Customer Match(HoldableItem item) => calls.FirstOrDefault(c => c.RoutedPlate == item.Object.Id);

    private string Destination(HoldableItem item)
    {
        var match = Match(item);
        return match ? $"  #{match.Ticket}" : "  / unmarked";
    }

    private PlayerRole? lastRole;
    private int newest;
    private bool pressing;
    private float pressedAt;
    private Customer pressedGuest;
    private int pressedRevision;
    private PlayerRole pressedRole;
    private const float HoldSeconds = .45f;

    private static bool Live(Customer c) => c && c.Object && c.Object.IsValid && c.Open;

    private void Cycle(PlayerRole role)
    {
        pressing = false;
        if (role == PlayerRole.Deaf)
        {
            for (int i = 1; i <= calls.Count; i++)
            {
                var job = calls[(calls.IndexOf(selected) + i) % calls.Count];
                if (Live(job) && job.Posted.Length > 0) { selected = job; break; }
            }
            return;
        }
        int index = focus == Focus.Window ? 0 : focus == Focus.Pass ? 1 : 2 + calls.IndexOf(selected);
        index = (index + 1) % (calls.Count + 2);
        focus = index == 0 ? Focus.Window : index == 1 ? Focus.Pass : Focus.Table;
        if (index >= 2) selected = calls[index - 2];
        PlayFocus();
    }

    private bool CanRespond(PlayerRole role) => Live(selected) && (role == PlayerRole.Blind
        ? focus == Focus.Table && !string.IsNullOrEmpty(selected.WaiterRequest)
        : role == PlayerRole.Deaf && selected.Posted.Length > 0);

    private bool OfferLate => Live(selected) && selected.ChoiceOpen && selected.Reply == Customer.KitchenReply.Next;

    private void Respond(PlayerRole role, bool held)
    {
        pressing = false;
        if (role == PlayerRole.Blind && !held) { nextSound = 0; PlayFocus(); return; }
        if (!CanRespond(role)) return;
        var actor = NetworkPlayerController.Local.GetComponent<PlayerInteract>();
        if (role == PlayerRole.Blind) actor.Send(selected, Command.Call, selected.WaiterRequest);
        else actor.Send(selected, held ? Command.Out : OfferLate ? Command.Late : Command.Next);
    }

    private void Update()
    {
        if (diner && !Application.isBatchMode) BoardStyle();
        if (!Visible)
        {
            pressing = false;
            navigation?.Stop();
            return;
        }
        if (Time.unscaledTime >= refresh || day != game.ShiftNumber || lastRole != NetworkPlayerController.Local.Role) Refresh();
        var player = NetworkPlayerController.Local;
        var role = player.Role;
        var signal = game.CurrentCue;
        if (signal != lastCue || cueShift != game.ShiftNumber)
        {
            int sound = EventSound(signal, role);
            // Collection restores the standing supplier reminder without replaying the briefing.
            if (sound >= 0 && !Application.isBatchMode &&
                (signal != EventCue.Briefing || cueShift != game.ShiftNumber))
            {
                EnsureAudio();
                result.PlayOneShot(clips[sound], .45f);
            }
            lastCue = signal;
            cueShift = game.ShiftNumber;
        }
        if (game.LastCall && announcedShift != game.ShiftNumber && !Application.isBatchMode)
        {
            announcedShift = game.ShiftNumber;
            if (role != PlayerRole.Deaf)
            {
                EnsureAudio();
                result.PlayOneShot(clips[4], .55f);
            }
        }
        var keys = Keyboard.current;
        if (role == PlayerRole.Blind && !Application.isBatchMode)
        {
            navigation ??= new WaiterNavigation(transform, game.roomAmbience);
            if (spatial && Application.isFocused) navigation.Tick(player.transform.position);
            directions = Direction();
        }
        else navigation?.Stop();

        if (keys == null || !Application.isFocused || role == PlayerRole.Mute || ManagerMonitorUI.BlocksWorld ||
            keys.escapeKey.wasPressedThisFrame)
        {
            pressing = false;
            return;
        }
        if (keys.qKey.wasPressedThisFrame) Cycle(role);
        if (keys.eKey.wasPressedThisFrame)
        {
            pressing = true;
            pressedAt = Time.unscaledTime;
            pressedGuest = selected;
            pressedRevision = Live(selected) ? selected.Revision : -1;
            pressedRole = role;
        }
        if (!pressing) return;
        if (role != pressedRole || selected != pressedGuest || pressedRevision != (Live(selected) ? selected.Revision : -1))
            pressing = false;
        else if (keys.eKey.wasReleasedThisFrame)
            Respond(role, Time.unscaledTime - pressedAt >= HoldSeconds && CanRespond(role));
        else if (!keys.eKey.isPressed) pressing = false;
    }

    private Transform Target()
    {
        if (focus == Focus.Pass) return pass ? pass.transform : null;
        if (focus == Focus.Window || (selected && selected.Object && selected.Object.IsValid && !selected.assignedTable)) return window ? window.transform : null;
        return selected && selected.Object && selected.Object.IsValid && selected.assignedTable
            ? selected.assignedTable.transform : null;
    }

    private Vector3 Bearing()
    {
        var target = Target();
        if (!target) return Vector3.zero;
        var delta = target.position - NetworkPlayerController.Local.transform.position;
        delta.y = 0;
        var cam = Camera.main;
        if (!cam) return delta;
        var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        var right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
        return new Vector3(Vector3.Dot(delta, right), 0, Vector3.Dot(delta, forward));
    }

    private string Direction()
    {
        if (!Target()) return "No destination yet";
        var delta = Bearing();
        if (delta.magnitude < 1.4f) return "Nearby";
        var unit = delta.normalized;
        string keys = (unit.z > .38f ? "W" : unit.z < -.38f ? "S" : "") +
                      (unit.x > .38f ? "D" : unit.x < -.38f ? "A" : "");
        string side = unit.x > .38f ? " right" : unit.x < -.38f ? " left" : "";
        return $"{keys}{side}  {delta.magnitude:0.0} m";
    }

    private void EnsureAudio()
    {
        if (!cue)
        {
            cue = gameObject.AddComponent<AudioSource>();
            result = gameObject.AddComponent<AudioSource>();
            clips = new[] { Tone(360, .05f), Tone(880, .27f), Tone(1320, .12f), Tone(580, .08f, true), Tone(460, .29f, true),
                Tone(715, .17f), Tone(285, .14f, true), Tone(1080, .22f, true), Tone(510, .12f) };
        }
    }

    private void PlayFocus()
    {
        if (!Target() || Time.unscaledTime < nextSound || Application.isBatchMode) return;
        nextSound = Time.unscaledTime + (spatial ? .65f : .4f);
        if (spatial)
        {
            navigation ??= new WaiterNavigation(transform, game.roomAmbience);
            navigation.Play(Target().position, (int)focus, Bearing());
            return;
        }
        EnsureAudio();
        var delta = Bearing();
        cue.Stop();
        cue.panStereo = delta.normalized.x;
        cue.volume = Mathf.Lerp(.85f, .28f, delta.magnitude / 12);
        cue.pitch = delta.z < 0 ? .84f : 1;
        cue.clip = clips[(int)focus];
        cue.Play();
    }

    internal static AudioClip Tone(float hz, float decay, bool twice = false)
    {
        const int rate = 24000;
        var samples = new float[rate / 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            if (twice && t >= .16f) t -= .16f;
            float phase = 2 * Mathf.PI * hz * t;
            samples[i] = (.6f * Mathf.Sin(phase) + .25f * Mathf.Sin(phase * 2.31f)) *
                Mathf.Exp(-4 * t / decay) * Mathf.Min(1, t * 500);
        }
        var clip = AudioClip.Create("Service cue", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    internal static string Slip(Customer c, PlayerRole role)
    {
        var seat = c.assignedTable ? c.assignedTable.name.Replace("DiningTable_", "T") : "Seating";
        string line = $"#{c.Ticket}  {seat}  " + (c.PartyMember ? "Pair / " : "") + (c.Priority ? "! " : "");
        if (role == PlayerRole.Blind)
            return line + (c.RequestVersion > 1 ? "Changed: " : "") + c.WaiterRequest +
                (c.RepeatRequested ? "  / Repeat!" : c.Relayed.Length > 0 ? "  / Sent" : "");
        if (role == PlayerRole.Mute && c.Relayed.Length > 0) line += c.Relayed + " > ";
        line += c.Posted.Length == 0 ? (c.RequestVersion > 1 ? "Changed" : "Awaiting mark") : c.Posted.ToString();
        if (c.Reply != Customer.KitchenReply.None) line += " / " + c.Reply;
        if (role == PlayerRole.Mute && c.ChoiceOpen) line += $" / Tab: switch? {c.ChoiceSeconds}s";
        return line;
    }

    // No dish, table assignment or hidden request is exposed by the announcement.
    public static string ChallengeLine(GameManager shift)
    {
        if (!shift.IsServing) return "";
        if (shift.GuidedOpening)
        {
            var first = shift.GuidedOrder;
            if (!first || !first.Object || !first.Object.IsValid) return "First order / Waiter takes the window call";
            if (first.Posted.Length > 0) return "Chef plates at pass / Waiter serves #" + first.Ticket;
            if (first.RepeatRequested) return "Waiter repeats the call / Manager checks it";
            return first.Relayed.Length == 0 ? "Waiter relays / Manager checks dispatch" : "Manager marks the dish for the Chef";
        }
        if (shift.currentLevel == 2 && shift.ShiftNumber == 1)
        {
            if (shift.Admissions <= 2) return "Split prep / One board, one pot, two hobs";
            if (shift.Admissions <= 5) return "Share the pot / Clear it before the next batch";
        }
        return shift.Party switch
        {
            GameManager.PairState.Expected or GameManager.PairState.Together =>
                $"Pair / Serve both within {GameManager.PairSeconds}s for +${GameManager.PairTip}",
            GameManager.PairState.FirstPaid when shift.PairRemaining > 0 =>
                $"Pair / First paid / {Mathf.CeilToInt(shift.PairRemaining)}s left for +${GameManager.PairTip}",
            GameManager.PairState.Tipped => $"Pair served / +${GameManager.PairTip} team tip",
            GameManager.PairState.FirstPaid or GameManager.PairState.Missed => "Pair tip missed / Each sale still pays",
            _ => ""
        };
    }

    public static string ReservationLine(GameManager shift)
    {
        switch (shift.Booking)
        {
            case GameManager.BookingState.Expected:
                return $"3rd guest reserved   /   +${Customer.ReservationTip} in {Customer.ReservationSeconds}s seated";
            case GameManager.BookingState.Tipped:
                return $"Reservation served   /   +${Customer.ReservationTip} team tip";
            case GameManager.BookingState.BaseOnly:
                return "Reservation served   /   Base price paid";
            case GameManager.BookingState.Missed:
                return "Reservation left   /   No sale";
            case GameManager.BookingState.Active:
                var guest = shift.ReservedGuest;
                if (!guest || !guest.Object || !guest.Object.IsValid || guest.Ticket == 0)
                    return $"Reserved guest   /   +${Customer.ReservationTip} in {Customer.ReservationSeconds}s seated";
                string label = $"Reservation #{guest.Ticket}   /   ";
                if (guest.CurrentState != Customer.CustomerState.WaitingForFood)
                    return label + $"+${Customer.ReservationTip} in {Customer.ReservationSeconds}s seated";
                int left = Mathf.CeilToInt(Mathf.Min(guest.TipSecondsLeft, shift.timeRemaining));
                return label + (left > 0 ? $"Serve in {left}s for +${Customer.ReservationTip}" : "Tip expired, base pay remains");
            default:
                return "";
        }
    }

    private void OnGUI()
    {
        if (Application.isBatchMode || !NetworkPlayerController.Local) return;
        var role = NetworkPlayerController.Local.Role;
        if (PauseMenuUI.IsPaused) { DrawOptions(role); if(diner && role==PlayerRole.Deaf) StillOption(); return; }
        if (!Visible || day != game.ShiftNumber || menu == null) return;
        text ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false };
        if (diner && bistro) text.font=bistro;
        if (diner && role==PlayerRole.Deaf) StationFlags();
        if (diner && role!=PlayerRole.Blind && SignalReceiver.Instance is { Lit:true } lamp && lamp.LastDish!=null)
        {
            float width=Mathf.Min(270,Screen.width*.34f);
            float x=(Screen.width-width)/2;
            float top=role==PlayerRole.Mute && ManagerMonitorUI.BlocksWorld && ManagerMonitorUI.Instance.FloorView ? 50 : 9;
            Block(new Rect(x,top,width,46),Carbon);
            Block(new Rect(x,top,width,5),lamp.Signal);
            DishMark(lamp.LastDish,x+5,top+8,32);
            Print(new Rect(x+43,top+5,width-46,39),"LIGHT   /   "+lamp.LastDish,Cream,18);
        }
        if (role == PlayerRole.Mute && ManagerMonitorUI.BlocksWorld) { DrawDispatch(); return; }
        var old = GUI.matrix;
        var color = GUI.color;
        var depth = GUI.depth;
        GUI.depth = -5;
        float scale = Mathf.Clamp(Screen.width / 1280f, .65f, 1.5f);
        bool manager = role == PlayerRole.Mute;
        bool waiter = role == PlayerRole.Blind;
        string booking = ReservationLine(game);
        string challenge = ChallengeLine(game);
        var supply = NetworkPlayerController.Local.GetComponent<PlayerInteract>().SupplyPrompt;
        int extraRows = (challenge.Length > 0 ? 1 : 0) + (supply.Length > 0 ? 1 : 0) + (booking.Length > 0 ? 1 : 0) + stations.Rows.Count + (manager || waiter ? 1 : 0) + (route != null && role != PlayerRole.Blind ? 1 : 0);
        int height=148 + extraRows * 27 + (diner ? (calls.Count-2)*27+calls.Count*15 : 0);
        scale = Mathf.Min(scale, (Screen.width - 24) / 540f, Screen.height * .60f / height);
        GUI.matrix = Matrix4x4.TRS(new Vector3(12, Screen.height - height * scale, 0), Quaternion.identity,
            Vector3.one * scale);
        var ink = new Color32(37,43,50,255);
        var paper = new Color32(255,241,210,255);
        void Row(int y, string value, bool light)
        {
            if (diner)
            {
                bool urgent=value.Contains("Not served")||value.Contains("burns in");
                Block(new Rect(0,y,540,27),urgent?Alert:light?Brass:y==0?Jade:Carbon);
                Print(new Rect(10,y,520,27),value,light&&!urgent?Carbon:Cream,15);
                return;
            }
            GUI.color = light ? paper : ink;
            GUI.DrawTexture(new Rect(0,y,540,26), Texture2D.whiteTexture);
            GUI.color = Color.white;
            text.normal.textColor = light ? ink : paper;
            var content = new GUIContent(value);
            text.fontSize = 16;
            while (text.fontSize > 12 && text.CalcSize(content).x > 524) text.fontSize--;
            GUI.Label(new Rect(8,y,524,26), content, text);
        }
        Row(0, (diner?(waiter?"WAITER     /     ":manager?"MANAGER     /     ":"CHEF     /     "):"")+ ready + priority, false);
        int y = 27;
        if (supply.Length > 0) { Row(y, supply, true); y += 27; }
        if (challenge.Length > 0) { Row(y, challenge, true); y += 27; }
        if (booking.Length > 0)
        {
            Row(y, booking, true);
            y += 27;
        }
        foreach (var c in calls)
        {
            if (!c || !c.Object || !c.Object.IsValid || !c.Open) continue;
            if(diner)
            {
                SlipCard(c,role,y,selected==c && (!waiter||focus==Focus.Table));
                y+=42;
                continue;
            }
            Row(y, (selected == c && (!waiter || focus == Focus.Table) ? ">  " : "    ") + Slip(c,role), selected == c && (!waiter || focus == Focus.Table));
            y += 27;
        }
        if (route != null && role != PlayerRole.Blind) { Row(y, route, false); y += 27; }
        foreach (string row in stations.Rows) { Row(y, row, false); y += 27; }
        if (manager) Row(y, "Tab   Dispatch     /     Hold right mouse   Emotes", false);
        if (waiter)
        {
            string target = focus == Focus.Table && Live(selected) ? $"#{selected.Ticket}" : focus.ToString();
            Row(y, $"Q   Target   /   {target}    {directions}   {carriedDish}", false);
            if (spatial && Target()) navigation?.DrawArc(Bearing(), 520, y + 13);
            y += 27;
        }
        if (!manager)
        {
            bool available = CanRespond(role);
            string tap = waiter ? "Replay" : OfferLate ? "Late" : "Next";
            string hold = waiter ? "Relay" : "Out of stock";
            Row(y, available ? (waiter ? "" : "Q Job   ") + $"E {tap}    Hold E {hold}" :
                waiter ? "E   Replay cue" : "Waiting for a posted job", false);
            if (waiter || available)
            {
                if (ActionButton(new Rect(330,y,90,26), tap)) Respond(role, false);
                if (available && ActionButton(new Rect(422,y,118,26), hold)) Respond(role, true);
                if (pressing && available)
                {
                    GUI.color = new Color32(255,180,62,255);
                    GUI.DrawTexture(new Rect(0,y+23,330*Mathf.Clamp01((Time.unscaledTime-pressedAt)/HoldSeconds),3),Texture2D.whiteTexture);
                    GUI.color = color;
                }
            }
        }
        if (until > Time.unscaledTime) Row(y + 27, message, true);
        else if (diner)
        {
            Block(new Rect(0,y+27,540,25),Cream);
            Print(new Rect(10,y+27,516,25),"W A S V/D   Move      SPACE   Interact      ESC   Options",Carbon,13);
        }
        GUI.matrix = old;
        GUI.color = color;
        GUI.depth = depth;
    }
}
