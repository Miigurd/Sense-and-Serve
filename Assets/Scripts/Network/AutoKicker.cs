using UnityEngine;
using Fusion;
using Fusion.Sockets;
using System.Collections.Generic;
using System;
using UnityEngine.SceneManagement;

public class AutoKicker : MonoBehaviour, INetworkRunnerCallbacks
{
    public static AutoKicker Active { get; private set; }
    public string Invite { get; private set; }
    public string Notice { get; private set; }
    private NetworkRunner session;
    private bool leaving;
    private bool playing;
    public bool AbortPending { get; private set; }

    public void Connected(NetworkRunner runner, string invite)
    {
        session = runner;
        Invite = invite;
        Active = this;
        if (!Application.isBatchMode && VivoxManager.Instance)
            VivoxManager.Instance.JoinPositionalChannel("Kitchen-" + invite);
    }

    public void BeginShift()
    {
        if (!playing) Notice = null;
        playing = true;
        if (session.IsServer) session.SessionInfo.IsOpen = false;
    }

    public void LobbyReady()
    {
        playing = false;
        AbortPending = false;
        if (session.IsServer) session.SessionInfo.IsOpen = true;
    }

    public async void Leave()
    {
        if (leaving) return;
        leaving = true;
        Active = null;
        GameManager.CarryoverProfit = 0;
        if (VivoxManager.Instance) VivoxManager.Instance.LeavePositionalChannel();
        try
        {
            if (session && session.IsRunning) await session.Shutdown();
        }
        finally
        {
            SceneManager.LoadScene(0);
        }
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }

    public async void OnShutdown(NetworkRunner runner, ShutdownReason reason)
    {
        if (Active != this || leaving || !Application.isPlaying) return;
        leaving = true;
        Active = null;
        GameManager.CarryoverProfit = 0;
        DisconnectHandler.ShowDisconnectPopup = true;
        await Awaitable.NextFrameAsync();
        if (Application.isPlaying && !Active) SceneManager.LoadScene(0);
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (Active != this || leaving || !playing) return;
        if (runner == session) RequestAbort();
    }

    internal void RequestAbort()
    {
        Notice = "A teammate left. Invite a replacement to restart.";
        if (session.IsServer) AbortPending = true;
    }

    // Let Fusion finish dispatching all departures before starting one scene load.
    private void LateUpdate()
    {
        if (!AbortPending || Active != this || leaving || !session || !session.IsRunning ||
            session.IsShutdown || session.IsSceneManagerBusy) return;
        var game = GameManager.Instance;
        if (!game || !game.Object || !game.Object.IsValid || game.Runner != session ||
            !game.HasStateAuthority || game.Phase == ShiftPhase.Transitioning) return;
        AbortPending = false;
        game.AbortShift();
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) {  }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}

