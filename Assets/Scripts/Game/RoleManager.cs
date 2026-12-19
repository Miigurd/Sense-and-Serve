using UnityEngine;
using System.Collections.Generic;
using System;
using Fusion;
using Fusion.Sockets;

public enum PlayerRole
{
    Blind,
    Mute,
    Deaf
}

public class RoleManager : NetworkBehaviour, INetworkRunnerCallbacks
{
    public static RoleManager Instance { get; private set; }

    [Header("Spawn Points")]
    public Transform blindSpawnPoint;
    public Transform muteSpawnPoint;
    public Transform deafSpawnPoint;

    [Header("Player Prefab")]
    public NetworkPrefabRef playerPrefab;

    // Networked tracking of role assignments across all clients
    [Networked] public NetworkBool IsBlindClaimed { get; set; }
    [Networked] public PlayerRef BlindPlayer { get; set; }

    [Networked] public NetworkBool IsDeafClaimed { get; set; }
    [Networked] public PlayerRef DeafPlayer { get; set; }

    [Networked] public NetworkBool IsMuteClaimed { get; set; }
    [Networked] public PlayerRef MutePlayer { get; set; }

    

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    public override void Spawned()
    {
        Runner.AddCallbacks(this);
        FindSpawnPointsInActiveScene();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        Runner.RemoveCallbacks(this);
    }

    public void FindSpawnPointsInActiveScene()
    {
        GameObject blindObj = GameObject.Find("BlindSpawn");
        if (blindObj != null) blindSpawnPoint = blindObj.transform;

        GameObject muteObj = GameObject.Find("MuteSpawn");
        if (muteObj != null) muteSpawnPoint = muteObj.transform;

        GameObject deafObj = GameObject.Find("DeafSpawn");
        if (deafObj != null) deafSpawnPoint = deafObj.transform;
    }

    public bool IsSpawned => Object != null && Object.IsValid;

    public bool IsRoleTaken(PlayerRole role)
    {
        if (!IsSpawned) return false;
        switch (role)
        {
            case PlayerRole.Blind: return IsBlindClaimed;
            case PlayerRole.Deaf: return IsDeafClaimed;
            case PlayerRole.Mute: return IsMuteClaimed;
            default: return false;
        }
    }

    public PlayerRef GetRoleOwner(PlayerRole role)
    {
        if (!IsSpawned) return PlayerRef.None;
        switch (role)
        {
            case PlayerRole.Blind: return IsBlindClaimed ? BlindPlayer : PlayerRef.None;
            case PlayerRole.Deaf: return IsDeafClaimed ? DeafPlayer : PlayerRef.None;
            case PlayerRole.Mute: return IsMuteClaimed ? MutePlayer : PlayerRef.None;
            default: return PlayerRef.None;
        }
    }

    public PlayerRole? GetPlayerRole(PlayerRef player)
    {
        if (!IsSpawned) return null;
        if (IsBlindClaimed && BlindPlayer == player) return PlayerRole.Blind;
        if (IsDeafClaimed && DeafPlayer == player) return PlayerRole.Deaf;
        if (IsMuteClaimed && MutePlayer == player) return PlayerRole.Mute;
        return null;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestRole(PlayerRef player, PlayerRole requestedRole)
    {
        // Check if role is already taken by someone else
        if (IsRoleTaken(requestedRole))
        {
            PlayerRef owner = GetRoleOwner(requestedRole);
            if (owner != player)
            {
                Debug.LogWarning($"Role {requestedRole} is already taken by player {owner}!");
                return;
            }
        }

        // Clear player's previous role claim if any
        ClearPlayerRole(player);

        // Assign the requested role
        switch (requestedRole)
        {
            case PlayerRole.Blind:
                IsBlindClaimed = true;
                BlindPlayer = player;
                break;
            case PlayerRole.Deaf:
                IsDeafClaimed = true;
                DeafPlayer = player;
                break;
            case PlayerRole.Mute:
                IsMuteClaimed = true;
                MutePlayer = player;
                break;
        }

        Debug.Log($"Player {player} claimed {requestedRole}!");

        FindSpawnPointsInActiveScene();

        Transform spawnPoint = requestedRole == PlayerRole.Blind ? blindSpawnPoint :
                               requestedRole == PlayerRole.Mute ? muteSpawnPoint : deafSpawnPoint;

        Vector3 spawnPos = spawnPoint != null ? spawnPoint.position + Vector3.up * 0.5f : Vector3.zero;
        Quaternion spawnRot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        // If character is already spawned for this player, update role and position
        NetworkObject existingObj = Runner.GetPlayerObject(player); if (existingObj != null && existingObj.IsValid)
        {
            var controller = existingObj.GetComponent<NetworkPlayerController>();
            if (controller != null)
            {
                controller.Role = requestedRole;
                controller.TeleportToSpawnPoint();
            }
        }
        else
        {
            // Spawn character prefab
            NetworkObject playerObj = Runner.Spawn(
                playerPrefab,
                spawnPos,
                spawnRot,
                player,
                (runner, obj) =>
                {
                    var controller = obj.GetComponent<NetworkPlayerController>();
                    if (controller != null) controller.Role = requestedRole;
                }
            );

            
            Runner.SetPlayerObject(player, playerObj);
        }
    }

    private void ClearPlayerRole(PlayerRef player)
    {
        if (IsBlindClaimed && BlindPlayer == player)
        {
            IsBlindClaimed = false;
            BlindPlayer = PlayerRef.None;
        }
        if (IsDeafClaimed && DeafPlayer == player)
        {
            IsDeafClaimed = false;
            DeafPlayer = PlayerRef.None;
        }
        if (IsMuteClaimed && MutePlayer == player)
        {
            IsMuteClaimed = false;
            MutePlayer = PlayerRef.None;
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_UnclaimRole(PlayerRef player)
    {
        ClearPlayerRole(player);

        NetworkObject obj = Runner.GetPlayerObject(player); if (obj != null && obj.IsValid) { Runner.Despawn(obj); Runner.SetPlayerObject(player, null); }
    }

    // --- INetworkRunnerCallbacks ---
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
    
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (HasStateAuthority)
        {
            NetworkObject obj = Runner.GetPlayerObject(player); if (obj != null && obj.IsValid) { Runner.Despawn(obj); Runner.SetPlayerObject(player, null); }
            ClearPlayerRole(player);
        }
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    
    public void OnSceneLoadDone(NetworkRunner runner)
    {
        FindSpawnPointsInActiveScene();

        // Teleport active players to scene spawn points if moving into Level1
        foreach (PlayerRef p in Runner.ActivePlayers) { NetworkObject obj = Runner.GetPlayerObject(p); if (obj != null && obj.IsValid) { var controller = obj.GetComponent<NetworkPlayerController>(); if (controller != null) controller.TeleportToSpawnPoint(); } }
    }
    
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}

