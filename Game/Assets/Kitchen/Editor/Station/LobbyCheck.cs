using System.IO;
using UnityEditor;
using UnityEngine;
using Kitchen.Network;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    public static class LobbyCheck
    {
        [MenuItem("Kitchen/Verify online lobby")]
        public static void Verify() => Debug.Log(Run());

        public static string Run()
        {
            FusionCheck.Inspect();
            for (int i=0;i<OnlineRoom.RegionCount;i++)
                if (OnlineRoom.RegionOf(OnlineRoom.NewCode(i))!=i) throw new System.Exception("Region mismatch");
            foreach(var bad in new string[]{null,"","00000000","1234567","123456789","10A45678","71234567"})
                if (OnlineRoom.RegionOf(bad)>=0) throw new System.Exception("Bad room code accepted");
            Directory.CreateDirectory("Builds/Interface-Views");
            var stage=new ServiceStage();
            try
            {
                var hud=stage.hud;
                void Shot(string name) => InterfaceCheck.Shot(stage.camera,"Lobby-"+name,1080,640);
                hud.online=true;
                Shot("Stations");
                hud.entering=true;
                hud.role=Station.Cook;
                Shot("Create");
                hud.role=Station.Prep;
                hud.pin="12345678";
                Shot("Join");
                hud.roomPhase=RoomPhase.Waiting;
                hud.occupied=3;
                Shot("Waiting");
                hud.occupied=7;
                Shot("Ready");
                hud.role=Station.Cook;
                Shot("Start");
                hud.role=Station.Prep;
                hud.roomPhase=null;
                hud.notice="Room not found. Check the code and ask Cook to stay in the lobby.";
                Shot("Retry");
            }
            finally { Object.DestroyImmediate(stage.model.gameObject); }
            return "PASS six region prefixes, invalid codes, configuration and seven lobby renders";
        }
    }
}
