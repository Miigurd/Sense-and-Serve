using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;

namespace Kitchen.Network
{
    public enum LobbySeat : byte { Cook, Prep, Finish }
    public enum RoomPhase { Connecting, Waiting, Closing, Closed }

    // One instance per attempt. A stopped Fusion runner cannot be restarted.
    public sealed partial class OnlineRoom : INetworkRunnerCallbacks
    {
        static readonly string[] Regions = { "asia", "jp", "eu", "us", "usw", "au" };
        static readonly string[] Names = { "Singapore", "Tokyo", "Europe", "US East", "US West", "Australia" };
        public static int RegionCount => Regions.Length;
        public static string RegionName(int region) => Names[region];
        public static int RegionOf(string code)
        {
            if (code == null || code.Length != 8) return -1;
            foreach (char c in code) if (c < '0' || c > '9') return -1;
            int i = code[0] - '1';
            return i >= 0 && i < RegionCount ? i : -1;
        }
        public static string NewCode(int region)
        {
            if ((uint)region >= RegionCount) throw new ArgumentOutOfRangeException(nameof(region));
            return (region+1).ToString() + UnityEngine.Random.Range(0,10000000).ToString("D7");
        }

        public readonly LobbySeat Seat;
        public readonly string Code;
        public RoomPhase Phase { get; private set; } = RoomPhase.Connecting;
        public string Error { get; private set; } = "";
        public int Mask { get; private set; }
        public static bool HasActiveRunner => NetworkRunner.Instances.Count>0;
        public bool Ready => Phase == RoomPhase.Waiting && Mask == 7;
        const int Roster = 73102;
        const byte Protocol = 5;
        readonly CancellationTokenSource stop = new CancellationTokenSource();
        NetworkRunner runner;
        CrewSeats seats;
        int revision;
        Task start;
        Task closing;

        public OnlineRoom(LobbySeat seat, string code)
        {
            if (RegionOf(code)<0 || (byte)seat>2) throw new ArgumentException("Invalid room or seat");
            Seat=seat;
            Code=code;
        }

        public void Connect()
        {
            if (start!=null || Phase!=RoomPhase.Connecting) return;
            start=Start();
            _=Timeout();
        }

        async Task Timeout()
        {
            try { await Task.Delay(35000,stop.Token); }
            catch (OperationCanceledException) { return; }
            if (Phase==RoomPhase.Connecting) Fail(ShutdownReason.ConnectionTimeout);
        }

        async Task Start()
        {
            try
            {
                var root = new GameObject("Kitchen lobby");
                runner = root.AddComponent<NetworkRunner>();
                runner.AddCallbacks(this);
                var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
                settings.FixedRegion=Regions[RegionOf(Code)];
                settings.AppVersion=Array.IndexOf(Environment.GetCommandLineArgs(),"-checkShift")>=0?(Stress?"kitchen-stress-5":"kitchen-verify-5"):"kitchen-service-5";
                var args = new StartGameArgs {
                    GameMode = Seat==LobbySeat.Cook ? GameMode.Host : GameMode.Client,
                    PlayerCount=KitchenSession.Capacity,
                    SessionName="breakfast-"+Code,
                    IsVisible=false, IsOpen=true,
                    EnableClientSessionCreation=false,
                    CustomPhotonAppSettings=settings,
                    ConnectionToken=Credential(),
                    SceneManager=root.AddComponent<NetworkSceneManagerDefault>(),
                    ObjectProvider=root.AddComponent<NetworkObjectProviderDefault>(),
                    StartGameCancellationToken=stop.Token
                };
                ConfigureTrial(ref args);
                var result=await runner.StartGame(args);
                if (Phase!=RoomPhase.Connecting) return;
                if (!result.Ok) { Fail(result.ShutdownReason); return; }
                if (Seat==LobbySeat.Cook)
                {
                    if (!runner.IsServer || runner.SessionInfo.IsVisible ||
                        runner.SessionInfo.MaxPlayers!=KitchenSession.Capacity)
                    { Fail(ShutdownReason.IncompatibleConfiguration); return; }
                    seats.Cook=runner.LocalPlayer;
                    Publish();
                }
                while (Phase==RoomPhase.Connecting && (Mask & (1<<(int)Seat))==0)
                {
                    if (!runner || !runner.IsRunning) { Fail(ShutdownReason.ConnectionTimeout); return; }
                    await Task.Yield();
                }
                if (Phase==RoomPhase.Connecting) Phase=RoomPhase.Waiting;
            }
            catch (Exception ex)
            {
                if (Phase==RoomPhase.Connecting)
                {
                    Debug.LogWarning("Room startup: "+ex.GetType().Name);
                    Fail(ShutdownReason.Error);
                }
            }
        }

        public Task Leave()
        {
            if (closing!=null) return closing;
            MuteVoice();
            Phase=RoomPhase.Closing;
            return closing=Close();
        }
        async Task Close()
        {
            try
            {
                stop.Cancel();
                if (start!=null) await start;
                if (runner)
                {
                    runner.RemoveCallbacks(this);
                    if (!runner.IsShutdown) await runner.Shutdown();
                }
            }
            catch (Exception ex) { Debug.LogWarning("Lobby cleanup: "+ex.GetType().Name); }
            finally
            {
                if (runner) UnityEngine.Object.Destroy(runner.gameObject);
                stop.Dispose();
                Mask=0;
                Phase=RoomPhase.Closed;
            }
        }

        void Fail(ShutdownReason reason)
        {
            if (Phase==RoomPhase.Closing || Phase==RoomPhase.Closed) return;
            RoomGone=reason==ShutdownReason.GameNotFound;
            switch(reason)
            {
                case ShutdownReason.GameNotFound: Error="Room not found. Check the code and ask Cook to stay in the lobby."; break;
                case ShutdownReason.GameIsFull:
                case ShutdownReason.GameClosed: Error="Room full or closed. Ask Cook for an open room."; break;
                case ShutdownReason.ConnectionRefused: Error="Seat unavailable. Try the other station or ask Cook."; break;
                case ShutdownReason.GameIdAlreadyExists:
                case ShutdownReason.ServerInRoom: Error="Code in use. Create another room."; break;
                case ShutdownReason.InvalidRegion: Error="Region unavailable. Try another region."; break;
                default: Error=Phase==RoomPhase.Waiting?"Room disconnected. Check with Cook and join again.":"Could not connect. Check the code, seat and internet connection."; break;
            }
            _=Leave();
        }

        bool Free(int seat) => seat==1 ? seats.Prep==PlayerRef.None : seat==2 && seats.Finish==PlayerRef.None;
        public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            if (Seat==LobbySeat.Cook && Phase==RoomPhase.Waiting && Admit(token,false)>0) request.Accept();
            else request.Refuse();
        }
        public void OnPlayerJoined(NetworkRunner r, PlayerRef player)
        {
            if (!r.IsServer || player==r.LocalPlayer) return;
            int seat=Admit(r.GetPlayerConnectionToken(player),true);
            // Recheck at commit time in case two requests arrived before either joined.
            if (seat<0) { r.Disconnect(player); return; }
            if (seat==1) seats.Prep=player;
            else seats.Finish=player;
            Publish();
        }
        public void OnPlayerLeft(NetworkRunner r, PlayerRef player)
        {
            if (!r.IsServer || Phase!=RoomPhase.Waiting) return;
            if (player==seats.Prep) seats.Prep=PlayerRef.None;
            else if (player==seats.Finish) seats.Finish=PlayerRef.None;
            else return;
            Publish();
        }
        void Publish()
        {
            Mask=1 | (Free(1)?0:2) | (Free(2)?0:4);
            if(InService)
            {
                ResetStreams();
                runner.SessionInfo.IsOpen=Mask!=7;
            }
            var key=ReliableKey.FromInts(Roster,++revision,InService?1:0,0);
            if(!InService) channel=Guid.NewGuid();
            var state=new byte[17];
            state[0]=(byte)Mask;
            channel.ToByteArray().CopyTo(state,1);
            if (!Free(1)) runner.SendReliableDataToPlayer(seats.Prep,key,state);
            if (!Free(2)) runner.SendReliableDataToPlayer(seats.Finish,key,state);
        }
        public void OnReliableDataReceived(NetworkRunner r, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
        {
            key.GetInts(out int tag,out int version,out int cycle,out int generation);
            if(tag!=Roster) { if(generation==revision) KitchenPacket(r,player,tag,version,cycle,data); return; }
            if (r.IsServer || version<=revision || data.Length!=17 ||
                data[0]>7 || (data[0]&1)==0 || (data[0]&(1<<(int)Seat))==0) return;
            revision=version;
            Mask=data[0];
            channel=new Guid(data.Slice(1));
            if(cycle==1)
            {
                ResetStreams();
                if(Mask==7) r.SendReliableDataToServer(ReliableKey.FromInts(SyncTag,1,0,revision),new byte[]{1});
            }
        }
        public void OnShutdown(NetworkRunner r, ShutdownReason reason)
        {
            if (Phase==RoomPhase.Waiting) Fail(reason);
        }
        public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason)
        {
            if (Phase==RoomPhase.Waiting) Fail(ShutdownReason.Error);
        }

        public void OnInput(NetworkRunner r, NetworkInput input) {}
        public void OnInputMissing(NetworkRunner r, PlayerRef p, NetworkInput input) {}
        public void OnConnectedToServer(NetworkRunner r) {}
        public void OnConnectFailed(NetworkRunner r, NetAddress address, NetConnectFailedReason reason) {}
        public void OnSessionListUpdated(NetworkRunner r,List<SessionInfo> list) {}
        public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string,object> data) {}
        public void OnHostMigration(NetworkRunner r, HostMigrationToken token) {}
        public void OnReliableDataProgress(NetworkRunner r, PlayerRef p, ReliableKey key, float progress) {}
        public void OnSceneLoadStart(NetworkRunner r) {}
        public void OnSceneLoadDone(NetworkRunner r) {}
        public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) {}
        public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef p) {}
    }
}
