#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit, local, development-only Level 1 comparison. No voice or menu capture.
public sealed class ServiceBaseline : MonoBehaviour
{
    static readonly string[] Args = Environment.GetCommandLineArgs();
    public static readonly bool Automated = Args.Contains("-crewBaseline") && Args.Contains("-crewProbe");
    static readonly string[] Menu = { "Lumpia", "Beef Tapa", "Tocino", "Lumpia", "Tocino", "Beef Tapa" };
    static ServiceBaseline active;
    static int guest;
    public static bool FixedDeck => active && (Automated || Args.Contains("-fixedGuests")) &&
        GameManager.Instance && GameManager.Instance.currentLevel == 1;
    public static string Dish => Menu[guest % Menu.Length];
    public static Customer.CustomerType GuestType => guest % Menu.Length == 5 ? Customer.CustomerType.VIP : Customer.CustomerType.Standard;
    public static Vector3 Motion { get; private set; }
    public static void Arrival(string reason)
    {
        if (!active || !GameManager.Instance || GameManager.Instance.currentLevel!=1) return;
        if (reason == "open") guest++;
        active.Log("arrival", reason == "open" ? FixedDeck ? $"{guest+1} {GuestType} {Dish}" : "open" : "blocked " + reason);
    }
    string folder;
    float elapsed, nextAction, sample, nextPosition;
    int shift, picture;
    int orders, plated, delivered, waypoint;
    string previous;
    readonly HashSet<Customer> known = new();
    readonly HashSet<Customer> marked = new();
    readonly HashSet<Customer> called = new();
    readonly HashSet<string> seen = new();
    PlayerInteract actor;
    Table pass;
    OrderWindow window;
    IngredientCrate[] crates;
    Hob hob;
    bool announced;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Observe()
    {
        if (Automated || !Args.Contains("-recordBaseline")) return;
        var go = new GameObject("Consented baseline capture");
        DontDestroyOnLoad(go);
        go.AddComponent<ServiceBaseline>().Begin(Path.Combine(Application.persistentDataPath,
            "Baselines", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")));
    }

    public void Begin(string directory)
    {
        active = this;
        Directory.CreateDirectory(directory);
        folder = directory;
        guest = -1;
    }

    void Log(string what,string value)
    {
        File.AppendAllText(Path.Combine(folder,"trace.tsv"),
            FormattableString.Invariant($"{shift}\t{elapsed:F2}\t{what}\t{value}\n"));
    }

    void ResetDay(GameManager game)
    {
        shift = game.ShiftNumber;
        picture = 5;
        guest = -1;
        nextAction = sample = nextPosition = orders = plated = delivered = waypoint = 0;
        known.Clear(); marked.Clear(); called.Clear();
        previous = null;
        announced = false;
        pass = Table.allTables.First(t=>!t.seatPosition);
        window = FindFirstObjectByType<OrderWindow>();
        crates = FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None);
        hob = FindObjectsByType<Hob>(FindObjectsSortMode.None).OrderBy(h=>Vector3.Distance(
            h.transform.position, new Vector3(3.6f,0,4.5f))).First();
        Log("start", $"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType}");
    }

    void Update()
    {
        var game = GameManager.Instance;
        var local = NetworkPlayerController.Local;
        if (!game || !game.Object || !game.Object.IsValid || !local || !local.Object || !local.Object.IsValid ||
            game.currentLevel != 1 || SceneManager.GetActiveScene().name!="Level1")
        {
            Motion = Vector3.zero;
            shift = 0;
            return;
        }
        elapsed = 180f-game.timeRemaining;
        if (shift!=game.ShiftNumber && game.IsServing) ResetDay(game);
        if (!game.IsServing || shift!=game.ShiftNumber) { Motion=Vector3.zero; return; }
        actor = local.GetComponent<PlayerInteract>();
        if (elapsed>=nextPosition)
        {
            nextPosition=elapsed+1;
            Log("position",actor.transform.position.ToString("F2",CultureInfo.InvariantCulture));
        }
        if (elapsed >= picture && picture <= 175)
        {
            string key = $"day{shift}-{picture:D3}";
            if (!Application.isBatchMode)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,key+".png"));
                Log("frame",key+" "+local.Role+" "+game.Runner.Tick.Raw);
            }
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                var mesh=r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                string entry=$"{r.gameObject.layer} {r.name} {(mesh ? mesh.name : r.GetType().Name)} " +
                    string.Join("|", r.sharedMaterials.Select(m=>m ? m.name : "-"));
                if (seen.Add(entry)) Log("renderer",entry);
            }
            picture += 5;
        }
        if (elapsed < sample) return;
        sample = elapsed + .10f;
        var guests = FindObjectsByType<Customer>(FindObjectsSortMode.None)
            .Where(c=>c.Object && c.Object.IsValid).OrderBy(c=>c.Object.Id.Raw).ToArray();
        foreach (var c in guests)
            if (c.CurrentState == Customer.CustomerState.Ordering && known.Add(c)) orders++;
        string Item(HoldableItem i) => i ? i.itemName : "-";
        string state = $"{game.teamScore} / {Item(actor.heldItem)} / {Item(hob.currentItem)} / {Item(pass.currentItem)} / " +
            string.Join(" ",guests.Select(c=>c.Object.Id.Raw+"="+c.CurrentState+"@"+(c.assignedTable?c.assignedTable.name:"-")));
        if (previous!=state) { Log("state", state); previous=state; }
        if (Automated && elapsed >= nextAction)
        {
            Motion = Vector3.zero;
            if (local.Role==PlayerRole.Blind) Waiter(guests);
            if (local.Role==PlayerRole.Deaf) Chef();
            if (local.Role==PlayerRole.Mute) Dispatch(guests);
        }
    }

    // Inject movement through the player's usual Fusion input and send interactions
    // from the owning client. The host still checks proximity, revision and hands.
    bool Walk(float x,float z)
    {
        var delta = new Vector3(x,0,z)-actor.transform.position;
        delta.y=0;
        if (delta.magnitude < .70f) return true;
        Motion = delta.normalized;
        return false;
    }

    bool Approach(Component target, float z)
    {
        var t=actor.transform;
        var center=t.position+Vector3.up*.5f+t.forward*.6f;
        if (Physics.OverlapSphere(center,1.66f).Any(h=>ReferenceEquals(h.GetComponentInParent<IInteractable>(),target)))
            return true;
        return Walk(target.transform.position.x,z);
    }

    void Use(Component station)
    {
        Log("use",station.name+" "+actor.transform.position.ToString("F1", CultureInfo.InvariantCulture));
        ((IInteractable)station).Interact(actor);
        nextAction=elapsed+.52f;
    }

    void Chef()
    {
        if (plated>=orders) return;
        var held = actor.heldItem;
        if (held && held.isPlated && !held.isEmptyPlate)
        {
            if (Approach(pass,5.62f) && !pass.currentItem) { Use(pass); announced=true; }
            return;
        }
        if (announced && !held)
        {
            announced=false;
            plated++;
            return;
        }
        if (held)
        {
            if (Approach(hob,5.62f) && (!held.isEmptyPlate ||
                (hob.currentItem && hob.currentItem.platedPrefab))) Use(hob);
            return;
        }
        var recipe = RecipeDatabase.Instance.recipes.First(r=>r.recipeName==Menu[plated%Menu.Length]);
        var crate=crates.First(c=>hob.currentItem ? c.isInfiniteStock : c.ingredientPrefab==recipe.rawPrefab);
        if (Approach(crate,5.75f)) Use(crate);
    }

    void Waiter(Customer[] guests)
    {
        // Level 1's divider spans the direct route between the pass and seats.
        // Walk through its east opening before turning toward a table.
        if (actor.heldItem)
        {
            var c=guests.FirstOrDefault(g=>g.CurrentState==Customer.CustomerState.WaitingForFood && g.assignedTable);
            if (!c) return;
            var t=c.assignedTable;
            float x=t.transform.position.x;
            if (waypoint==0 && Walk(4.08f,3.14f)) waypoint++;
            if (waypoint==1 && Walk(4.08f,0)) waypoint++;
            if (waypoint==2 && Walk(x,0)) waypoint++;
            if (waypoint<3) return;
            if (Approach(t,-1.46f)) { Use(t); announced=true; }
            return;
        }
        if (announced) { delivered++; announced=false; waypoint=4; Log("placed", delivered.ToString()); }
        if (waypoint==4 && Walk(4.08f,0)) waypoint++;
        if (waypoint==5 && Walk(4.08f,3.14f)) waypoint=0;
        if (waypoint!=0) return;
        if (pass.currentItem) { if (Approach(pass,3.17f)) Use(pass); }
        else if (guests.Any(g=>g.CurrentState==Customer.CustomerState.WaitingToOrder))
        {
            if (Approach(window,3.17f)) Use(window);
        }
        else Walk(0,3.17f);
    }

    void Dispatch(Customer[] guests)
    {
        var ping=actor.GetComponent<PingSystem>();
        foreach(var c in guests)
        {
            if (c.CurrentState==Customer.CustomerState.WaitingToOrder && called.Add(c))
            {
                ping.TriggerPing(window.transform.position+Vector3.up);
                Log("call","window");
            }
            if (c.CurrentState==Customer.CustomerState.Ordering && marked.Add(c))
            {
                ping.BroadcastSignal(ManagerMonitorUI.RecipeColors[c.myOrder]);
                Log("signal",c.myOrder);
            }
            if (c.assignedTable && c.CurrentState==Customer.CustomerState.WaitingForFood &&
                string.IsNullOrEmpty(c.assignedTable.designatedOrder))
            {
                c.assignedTable.DesignateOrder(c.myOrder);
                Log("mark",c.assignedTable.name+" "+c.myOrder);
                nextAction=elapsed+.6f;
            }
        }
        if (pass.currentItem && !announced)
        {
            ping.TriggerPing(pass.transform.position+Vector3.up);
            Log("call","pass");
        }
        announced=pass.currentItem;
    }

    void OnDestroy() { if (active==this) {active=null; Motion=Vector3.zero;} }
}
#endif
