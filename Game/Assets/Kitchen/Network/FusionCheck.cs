using System;
using System.Linq;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;

namespace Kitchen.Network
{
    // Smoke test only. Normal practice and LAN launches never start a runner.
    public static class FusionCheck
    {
        public static string Inspect()
        {
            var config = NetworkProjectConfig.Global;
            var id = PhotonAppSettings.Global.AppSettings.AppIdFusion;
            if (!Guid.TryParse(id, out var app) || app == Guid.Empty)
                throw new InvalidOperationException("Set the local Fusion App ID.");
            if (config.Simulation.PlayerCount != KitchenSession.Capacity ||
                !config.AssembliesToWeave.Contains(typeof(KitchenSession).Assembly.GetName().Name))
                throw new InvalidOperationException("Check the Fusion project configuration.");
            if (!typeof(CrewSeats).CustomAttributes.Any(a => a.AttributeType.Name == "NetworkStructWeavedAttribute"))
                throw new InvalidOperationException("Fusion did not process the crew seat structure.");
            return "PASS Fusion settings, three seats, App ID present and Kitchen.Network weaving";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void CheckHost()
        {
            if (Application.isEditor || !Environment.GetCommandLineArgs().Contains("-checkFusionHost")) return;
            Application.runInBackground = true;
            NetworkRunner runner = null;
            int code = 1;
            try
            {
                Debug.Log(Inspect());
                var root = new GameObject("Closed Fusion check");
                runner = root.AddComponent<NetworkRunner>();
                var args = KitchenSession.ClosedHost("check-" + Guid.NewGuid().ToString("N"));
                args.SceneManager = root.AddComponent<NetworkSceneManagerDefault>();
                args.ObjectProvider = root.AddComponent<NetworkObjectProviderDefault>();
                var result = await runner.StartGame(args);
                if (!result.Ok)
                {
                    Debug.LogError("Fusion host startup failed: " + result.ShutdownReason);
                    return;
                }
                var room = runner.SessionInfo;
                if (!runner.IsRunning || !runner.IsCloudReady || !runner.IsServer || runner.GameMode != GameMode.Host ||
                    !room.IsValid || room.IsOpen || room.IsVisible || room.MaxPlayers != KitchenSession.Capacity)
                    throw new InvalidOperationException("Unexpected Fusion session.");
                Debug.Log("PASS closed unlisted Fusion cloud host, three seats");
                code = 0;
            }
            catch (Exception ex)
            {
                Debug.LogError("Fusion check failed: " + ex.GetType().Name + " " + ex.StackTrace);
            }
            finally
            {
                try
                {
                    if (runner && !runner.IsShutdown) await runner.Shutdown();
                    if (code == 0) Debug.Log("PASS Fusion shutdown");
                }
                catch (Exception ex)
                {
                    Debug.LogError("Fusion shutdown failed: " + ex.GetType().Name);
                    code = 1;
                }
                Application.Quit(code);
            }
        }
    }

    // Only public seat occupancy belongs here. Keep the order and cues private.
    public struct CrewSeats : INetworkStruct
    {
        public PlayerRef Cook;
        public PlayerRef Prep;
        public PlayerRef Finish;
    }
}
