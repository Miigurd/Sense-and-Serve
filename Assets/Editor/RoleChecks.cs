using System;
using System.Reflection;
using System.Threading.Tasks;
using Fusion;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class RoleChecks
{
    [MenuItem("SenseAndServe/Verify Crew Rules")]
    public static void VerifyCrew()
    {
        var a = PlayerRef.FromIndex(0);
        var b = PlayerRef.FromIndex(1);
        var c = PlayerRef.FromIndex(2);
        var crew = new RoleManager.Crew();
        Check(crew.CanClaim(a, PlayerRole.Deaf), "Chef should be available");
        crew.Include(a, PlayerRole.Deaf);
        Check(!crew.Ready && !crew.CanClaim(b, PlayerRole.Deaf), "Second Chef claim accepted");
        Check(crew.CanClaim(b, PlayerRole.Mute), "Loser cannot retry");
        crew.Include(b, PlayerRole.Mute);
        Check(!crew.Ready, "Two-player start");
        var disconnected = crew;
        disconnected.Include(c, null);
        Check(!disconnected.Ready, "Missing avatar allowed");
        var duplicate = crew;
        duplicate.Include(a, PlayerRole.Blind);
        Check(!duplicate.Ready, "Duplicate owner allowed");
        crew.Include(c, PlayerRole.Blind);
        Check(crew.Ready && !crew.CanClaim(c, (PlayerRole)99), "Invalid full roster");
        crew.Include(PlayerRef.FromIndex(3), null);
        Check(!crew.Ready, "Fourth player allowed");
        Debug.Log("[PASS] Crew capacity, distinct owners, contention and retry");
    }

    [MenuItem("SenseAndServe/Verify Lobby Roles (Play Mode)")]
    public static async void Run()
    {
        Check(Application.isPlaying && SceneManager.GetActiveScene().buildIndex == 0 &&
              !Object.FindFirstObjectByType<NetworkRunner>(), "Start in a fresh MainMenu Play session");
        VerifyCrew();
        var go = new GameObject("Offline roster verification");
        Object.DontDestroyOnLoad(go);
        var runner = go.AddComponent<NetworkRunner>();
        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.Single, Scene = SceneRef.FromIndex(1),
            SceneManager = go.AddComponent<NetworkSceneManagerDefault>()
        });
        Check(result.Ok, result.ToString());
        await Until(() => RoleManager.Instance && RoleManager.Instance.InLobby && LobbyUI.Instance);
        var manager = RoleManager.Instance;
        var ui = LobbyUI.Instance;
        var selection = Field<GameObject>(ui, "selectionPanel");
        var start = Field<Button>(ui, "startLevelButton");
        Check(selection.activeSelf && !manager.TryStartLevel(), "Empty roster started");
        ui.SelectRolePreview(PlayerRole.Deaf);
        ui.ConfirmRoleSelection();
        Check(selection.activeSelf, "Selection dismissed before roster refresh");
        await Until(() => !selection.activeSelf);
        var avatar = runner.GetPlayerObject(runner.LocalPlayer);
        await CheckPlacement(avatar, PlayerRole.Deaf);
        Check(avatar && manager.Roster.Owner(PlayerRole.Deaf) == runner.LocalPlayer &&
            !start.interactable && !manager.TryStartLevel(), "Solo start or missing Chef");
        ui.OpenRoleSelection();
        ui.SelectRolePreview(PlayerRole.Mute);
        ui.ConfirmRoleSelection();
        await Until(() => !selection.activeSelf);
        Check(manager.Roster.Owner(PlayerRole.Deaf) == PlayerRef.None &&
              manager.Roster.Owner(PlayerRole.Mute) == runner.LocalPlayer &&
              runner.GetPlayerObject(runner.LocalPlayer) == avatar, "Switch duplicated or lost a claim");
        await CheckPlacement(avatar, PlayerRole.Mute);
        Check(manager.TryStartOffline(), "Offline route unavailable");
        await Until(() => GameManager.Instance && GameManager.Instance.Object &&
            GameManager.Instance.Object.IsValid && GameManager.Instance.IsServing);
        Check(!RoleManager.Instance && runner.GetPlayerObject(runner.LocalPlayer) == avatar &&
              avatar.GetComponent<NetworkPlayerController>().Role == PlayerRole.Mute, "Role lost in Level 1");
        await CheckPlacement(avatar, PlayerRole.Mute);
        var game = GameManager.Instance;
        game.daysRemaining = 1;
        game.timeRemaining = 0.01f;
        await Until(() => game.isFired);
        game.ReturnToLobby();
        await Until(() => RoleManager.Instance && RoleManager.Instance.InLobby && LobbyUI.Instance &&
            !Field<GameObject>(LobbyUI.Instance, "selectionPanel").activeSelf);
        Check(RoleManager.Instance.Roster.Owner(PlayerRole.Mute) == runner.LocalPlayer &&
              runner.GetPlayerObject(runner.LocalPlayer) == avatar &&
              Object.FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None).Length == 1,
              "Lobby return lost or duplicated the avatar");
        await CheckPlacement(avatar, PlayerRole.Mute);
        avatar.GetComponent<NetworkPlayerController>().PlayerLeft(runner.LocalPlayer);
        await Until(() => Field<GameObject>(LobbyUI.Instance, "selectionPanel").activeSelf);
        Check(RoleManager.Instance.Roster.Claimed == 0 && !avatar, "Departed player retained a claim");
        Debug.Log("[PASS] Lobby confirmation, solo gate, role switch, offline start and lobby return");
    }

    private static async Task CheckPlacement(NetworkObject avatar, PlayerRole role)
    {
        // Wait for physics to step so a transform-only change cannot mask a stale body.
        double start = Time.fixedTimeAsDouble;
        await Until(() => Time.fixedTimeAsDouble >= start + 0.2);
        var scene = SceneManager.GetActiveScene();
        var marker = Array.Find(scene.GetRootGameObjects(), root => root.name == role + "Spawn");
        Check(marker && avatar, $"Missing {role} avatar or marker in {scene.name}");
        var expected = marker.transform.position + Vector3.up;
        Check(Vector3.Distance(avatar.GetComponent<Rigidbody>().position, expected) < 0.45f &&
              Vector3.Distance(avatar.transform.position, expected) < 0.45f,
              $"{role} spawned at {avatar.transform.position} in {scene.name}, expected {expected}");
    }

    private static T Field<T>(LobbyUI ui, string field) =>
        (T)typeof(LobbyUI).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui);

    private static async Task Until(Func<bool> done)
    {
        float deadline = Time.realtimeSinceStartup + 60;
        do
        {
            await Task.Yield();
            Check(Application.isPlaying && Time.realtimeSinceStartup < deadline, "Lobby test timed out");
        } while (!done());
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
