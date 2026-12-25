// Run in the Unity Editor from MainMenu in Play Mode at 1920 x 1080.
// Runs in a disposable single-player shift. Stop Play Mode after the summary.
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

if (!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu" ||
    NetworkRunner.Instances.Count != 0 || Screen.width != 1920 || Screen.height != 1080)
    return "Requires an idle MainMenu in Play Mode and a 1920 x 1080 Game view.";

async void VerifyControls()
{
    var keyboard = InputSystem.AddDevice<Keyboard>();
    var mouse = InputSystem.AddDevice<Mouse>();
    int failures = 0, checks = 0;
    void Test(bool ok, string label)
    {
        checks++;
        if (!ok) failures++;
        Debug.Log("[Controls] " + (ok ? "PASS " : "FAIL ") + label);
    }
    async Task Wait(int ms = 260)
    {
        await Task.Delay(ms);
        if (!Application.isPlaying) throw new System.OperationCanceledException();
    }
    async Task Press(Key key, int duration = 105)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        await Wait(duration);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Wait();
    }
    async Task Click(float x, float y)
    {
        var state = new MouseState { position = new Vector2(x, Screen.height - y) };
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
        await Wait(140);
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
        await Wait(320);
    }
    try
    {
        Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>().First(w => w.GetType().Name == "GameView").Focus();
        var go = new GameObject("Control test");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var runner = go.AddComponent<NetworkRunner>();
        var result = await runner.StartGame(new StartGameArgs {
            GameMode = GameMode.Single, Scene = SceneRef.FromIndex(2),
            SceneManager = go.AddComponent<NetworkSceneManagerDefault>()
        });
        if (!result.Ok) throw new System.Exception("Could not start local service");
        for (int i = 0; i < 200; i++)
        {
            var g = GameManager.Instance;
            if (g && g.Object && g.Object.IsValid && g.IsServing) break;
            await Wait(100);
        }
        var game = GameManager.Instance;
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
        var avatar = runner.Spawn(prefab, new Vector3(0, 1, 3.16f), Quaternion.identity, runner.LocalPlayer);
        runner.SetPlayerObject(runner.LocalPlayer, avatar);
        var player = avatar.GetComponent<NetworkPlayerController>();
        async Task Role(PlayerRole role)
        {
            player.Role = role;
            player.UpdateRoleMechanics();
            await Wait(500);
        }
        player.Role = PlayerRole.Deaf;
        if (!UnityEngine.Object.FindFirstObjectByType<CustomerManager>().StageHandoff())
            throw new System.Exception("Could not stage practice");
        await Wait(900);
        var guests = UnityEngine.Object.FindObjectsByType<Customer>(FindObjectsSortMode.None);
        var first = guests.First(c => c.Open);
        var second = guests.First(c => c.CurrentState == Customer.CustomerState.WaitingToOrder);
        var hud = game.GetComponent<TicketHUD>();
        var monitor = ManagerMonitorUI.Instance;
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        object Field(string name) => typeof(TicketHUD).GetField(name, flags).GetValue(hud);

        await Role(PlayerRole.Blind);
        second.OnOrderTaken();
        await Wait(580);
        Test((Customer)Field("selected") == second && second.WaiterRequest == "Beef Tapa" &&
            second.Relayed.Length == 0, "new private request");
        await Press(Key.E);
        Test(second.Relayed.Length == 0, "replay stays private");
        await Press(Key.E, 650);
        Test(second.Relayed.Length > 0, "manual relay");
        await Press(Key.Q);
        Test(Field("focus").ToString() == "Window", "cycle to window");

        await Role(PlayerRole.Mute);
        await Press(Key.Tab);
        Test(monitor && monitor.isOpen, "dispatch");
        await Click(1480, 488);
        await Click(520, 623);
        Test(second.Posted.ToString() == "Beef Tapa", "click to post");
        await Click(480, 703);
        Test(second.Priority, "click priority");
        await Click(948, 705);
        Test(second.RepeatRequested, "click repeat");
        await Click(480, 348);
        Test(game.DispatchPriority == GameManager.WindowFirst, "window");
        await Click(1243, 226);
        Test(monitor.FloorView, "floor tools");
        await Click(960, 28);
        Test(!monitor.FloorView && monitor.isOpen, "return to dispatch");
        await Press(Key.Tab);
        Test(!monitor.isOpen, "close dispatch");

        await Role(PlayerRole.Deaf);
        Test((Customer)Field("selected") == first, "oldest job");
        await Press(Key.Q);
        Test((Customer)Field("selected") == second, "cycle job");
        await Press(Key.E);
        Test(second.Reply == Customer.KitchenReply.Next, "next");
        await Press(Key.E, 640);
        Test(second.Reply == Customer.KitchenReply.Out, "shortage");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        await Wait();
        await Press(Key.Q);
        Test(first.Reply == Customer.KitchenReply.None, "cancel retarget");
        await Press(Key.Escape);
        await Press(Key.E);
        Test(PauseMenuUI.IsPaused && first.Reply == Customer.KitchenReply.None, "pause");
        await Press(Key.Escape);
        Test(!PauseMenuUI.IsPaused, "resume");
        await Click(566, 1000);
        Test(first.Reply == Customer.KitchenReply.Next, "Chef click Next");

        await Role(PlayerRole.Blind);
        await Click(724, 1000);
        Test(second.Relayed.Length > 0, "Waiter click relay");
        await Press(Key.Escape);
        await Click(185, 281);
        Test(!(bool)Field("spatial"), "classic option");
        Debug.Log($"[Controls] {checks} checks, {failures} failures");
    }
    catch (System.Exception e) { Debug.LogError("[Controls] " + e); }
    finally
    {
        if (mouse.added) InputSystem.RemoveDevice(mouse);
        if (keyboard.added) InputSystem.RemoveDevice(keyboard);
    }
}
VerifyControls();
return "Watch the Console for [Controls].";
