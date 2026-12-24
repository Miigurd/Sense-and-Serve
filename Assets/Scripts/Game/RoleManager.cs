using UnityEngine;
using Fusion;

public enum PlayerRole
{
    Blind,
    Mute,
    Deaf
}

public class RoleManager : NetworkBehaviour
{
    public static RoleManager Instance { get; private set; }

    [Header("Spawn Points")]
    public Transform blindSpawnPoint;
    public Transform muteSpawnPoint;
    public Transform deafSpawnPoint;

    [Header("Player Prefab")]
    public NetworkPrefabRef playerPrefab;

    // A snapshot of the runner's connected players and their replicated avatars.
    // Scene changes replace this manager but never create a second set of claims.
    public struct Crew
    {
        public const int Capacity = 3;
        private PlayerRef blind, deaf, mute;
        private bool invalid;
        public int Connected { get; private set; }
        public int Claimed { get; private set; }
        public bool Ready => !invalid && Connected == Capacity && Claimed == Capacity &&
            blind != deaf && blind != mute && deaf != mute;

        public PlayerRef Owner(PlayerRole role) => role switch
        {
            PlayerRole.Blind => blind,
            PlayerRole.Deaf => deaf,
            PlayerRole.Mute => mute,
            _ => PlayerRef.None
        };

        public void Include(PlayerRef player, PlayerRole? role)
        {
            Connected++;
            if (!role.HasValue) return;
            if (!CanClaim(player, role.Value) || Owner(role.Value) != PlayerRef.None)
            {
                invalid = true;
                return;
            }
            switch (role.Value)
            {
                case PlayerRole.Blind: blind = player; break;
                case PlayerRole.Deaf: deaf = player; break;
                case PlayerRole.Mute: mute = player; break;
            }
            Claimed++;
        }

        public bool CanClaim(PlayerRef player, PlayerRole role)
        {
            if (invalid || Connected > Capacity || player == PlayerRef.None ||
                (role != PlayerRole.Blind && role != PlayerRole.Deaf && role != PlayerRole.Mute)) return false;
            var owner = Owner(role);
            return owner == PlayerRef.None || owner == player;
        }
    }

    public bool IsSpawned => Object && Object.IsValid;
    public bool InLobby => IsSpawned && gameObject.scene.buildIndex == 1 && !starting;
    private bool starting;

    public Crew Roster
    {
        get
        {
            var crew = new Crew();
            if (IsSpawned)
                foreach (var player in Runner.ActivePlayers)
                    crew.Include(player, GetPlayerRole(player));
            return crew;
        }
    }

    private Transform SpawnPoint(PlayerRole role) => role == PlayerRole.Blind ? blindSpawnPoint :
        role == PlayerRole.Mute ? muteSpawnPoint : deafSpawnPoint;

    public override void Spawned()
    {
        Instance = this;
        if (AutoKicker.Active) AutoKicker.Active.LobbyReady();
        if (!HasStateAuthority) return;
        foreach (var player in Runner.ActivePlayers)
        {
            if (Runner.TryGetPlayerObject(player, out var avatar) && avatar && avatar.IsValid &&
                avatar.TryGetComponent<NetworkPlayerController>(out var controller))
                controller.TeleportToSpawnPoint(SpawnPoint(controller.Role));
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this) Instance = null;
    }

    public PlayerRole? GetPlayerRole(PlayerRef player)
    {
        if (!IsSpawned || !Runner.TryGetPlayerObject(player, out var avatar) ||
            !avatar || !avatar.IsValid || avatar.InputAuthority != player ||
            !avatar.TryGetComponent<NetworkPlayerController>(out var controller)) return null;
        return controller.Role;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    public void RPC_RequestRole(PlayerRole requestedRole, RpcInfo info = default)
    {
        var player = Runner.GameMode == GameMode.Single ? Runner.LocalPlayer : info.Source;
        if (!HasStateAuthority || !Runner.IsPlayerValid(player)) return;
        var point = SpawnPoint(requestedRole);
        if (!InLobby || !Roster.CanClaim(player, requestedRole) || !point || point.gameObject.scene != gameObject.scene)
        {
            RPC_RejectRole(player, requestedRole);
            return;
        }

        if (Runner.TryGetPlayerObject(player, out var existing) && existing && existing.IsValid)
        {
            if (existing.InputAuthority != player || !existing.TryGetComponent<NetworkPlayerController>(out var controller))
            {
                RPC_RejectRole(player, requestedRole);
                return;
            }
            if (controller.Role != requestedRole)
            {
                controller.Role = requestedRole;
                controller.TeleportToSpawnPoint(point);
            }
            return;
        }

        var avatar = Runner.Spawn(playerPrefab, NetworkPlayerController.SpawnPosition(point), point.rotation, player,
            (_, obj) => obj.GetComponent<NetworkPlayerController>().Role = requestedRole);
        if (avatar) Runner.SetPlayerObject(player, avatar);
        else RPC_RejectRole(player, requestedRole);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_RejectRole(PlayerRef player, PlayerRole role)
    {
        if (Runner.LocalPlayer == player && LobbyUI.Instance) LobbyUI.Instance.RoleRejected(role);
    }

    public bool TryStartLevel()
    {
        if (!InLobby || !HasStateAuthority || !Runner.IsServer || !Roster.Ready) return false;
        starting = true;
        if (AutoKicker.Active) AutoKicker.Active.BeginShift();
        Runner.LoadScene(SceneRef.FromIndex(2));
        return true;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool TryStartOffline()
    {
        if (!InLobby || Runner.GameMode != GameMode.Single || !HasStateAuthority ||
            !GetPlayerRole(Runner.LocalPlayer).HasValue) return false;
        starting = true;
        Runner.LoadScene(SceneRef.FromIndex(2));
        return true;
    }
#endif
}
