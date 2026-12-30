using Kitchen.Network;
using System;
using System.Net;
using System.Net.NetworkInformation;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        bool lobby, choosing, codeEntry, online;
        int region;
        OnlineRoom room;
        bool quitAfterLeave;

        void OnlineInput()
        {
            if (room!=null)
            {
                if (room.Phase==RoomPhase.Closed)
                {
                    problem=room.Error;
                    room=null;
                    if (quitAfterLeave) { Application.Quit(); return; }
                    if (problem=="") { choosing=true; roomCode=""; }
                    return;
                }
                if(room.Ready && (Host ? (Key(KeyCode.Return) || Key(KeyCode.KeypadEnter)) && room.LockKitchen() : room.InService))
                {
                    StartOnline();
                    return;
                }
                if (Key(KeyCode.B) || Key(KeyCode.Escape))
                {
                    quitAfterLeave=Key(KeyCode.Escape);
                    _=room.Leave();
                }
                else if (room.Phase==RoomPhase.Waiting && Key(KeyCode.C))
                    GUIUtility.systemCopyBuffer=room.Code;
                return;
            }
            if (Key(KeyCode.B)) { choosing=true; problem=roomCode=""; return; }
            if (Host)
            {
                int change=Key(KeyCode.RightArrow)?1:Key(KeyCode.LeftArrow)?-1:0;
                region=(region+change+OnlineRoom.RegionCount)%OnlineRoom.RegionCount;
            }
            else
            {
                string input=Input.inputString;
                if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Key(KeyCode.V))
                {
                    input=GUIUtility.systemCopyBuffer;
                    roomCode="";
                }
                foreach (char c in input)
                {
                    if (c=='\b' && roomCode.Length>0) roomCode=roomCode.Substring(0,roomCode.Length-1);
                    if (c>='0' && c<='9' && roomCode.Length<8) roomCode+=c;
                }
                if (input.Length>0) problem="";
            }
            if (!Key(KeyCode.Return) && !Key(KeyCode.KeypadEnter)) return;
            if (Host) roomCode=OnlineRoom.NewCode(region);
            if (OnlineRoom.RegionOf(roomCode)<0) { problem="Enter all eight digits from Cook."; return; }
            problem="";
            var seat=Host?LobbySeat.Cook:station==Station.Prep?LobbySeat.Prep:LobbySeat.Finish;
            room=new OnlineRoom(seat,roomCode);
            room.Connect();
        }

        System.Collections.IEnumerator CheckLobbyCamera()
        {
            yield return null;
            var camera=kitchen.camera;
            var original=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1080,640,24);
            var pixels=new Texture2D(1080,640,TextureFormat.RGB24,false);
            bool ok=false;
            try
            {
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1080,640),0,0);
                var data=pixels.GetPixels32();
                int ink=0,letters=0;
                foreach(var c in data)
                {
                    if(c.r==23 && c.g==37 && c.b==53) ink++;
                    if(c.r==255 && c.g==245 && c.b==217) letters++;
                }
                ok=overlay && choosing && ink>90000 && letters>500;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../../Lobby.png"),pixels.EncodeToPNG());
                if(ok) Debug.Log("PASS 3D lobby");
            }
            finally
            {
                camera.targetTexture=null;
                RenderTexture.active=original;
                RenderTexture.ReleaseTemporary(target);
                Destroy(pixels);
                Application.Quit(ok?0:1);
            }
        }

        void EnterLobby()
        {
            CloseCrew();
            OpenStage();
            sound.Clear();
            server=null;
            listener=null;
            problem=address=roomCode="";
            lobby=crew=choosing=true;
            online=quitAfterLeave=codeEntry=false;
            Application.runInBackground=true;
        }

        static string SuggestedAddress()
        {
            try
            {
                foreach(var device in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (device.OperationalStatus!=OperationalStatus.Up) continue;
                    foreach(var entry in device.GetIPProperties().UnicastAddresses)
                        if (!IPAddress.IsLoopback(entry.Address) && CrewLink.Local(entry.Address))
                            return entry.Address.ToString();
                }
            }
            catch (Exception) { /* Manual address entry works without adapter enumeration. */ }
            return "";
        }

        void LobbyInput()
        {
            if (choosing)
            {
                if (Key(KeyCode.Tab)) { online=!online; problem=roomCode=""; return; }
                if (Key(KeyCode.Alpha1)) station=Station.Cook;
                else if (Key(KeyCode.Alpha2)) station=Station.Prep;
                else if (Key(KeyCode.Alpha3)) station=Station.Finish;
                else return;
                choosing=false;
                if (online) { problem=""; return; }
                if (Host)
                {
                    address=SuggestedAddress();
                    roomCode=UnityEngine.Random.Range(100000,1000000).ToString();
                }
                return;
            }
            if (online) { OnlineInput(); return; }
            if (Key(KeyCode.B)) { EnterLobby(); return; }
            if (!Host && Key(KeyCode.Tab)) codeEntry=!codeEntry;
            string text=codeEntry?roomCode:address;
            foreach(char c in Input.inputString)
            {
                if (c=='\b' && text.Length>0) text=text.Substring(0,text.Length-1);
                if ((c>='0' && c<='9' || c=='.' && !codeEntry) && text.Length<(codeEntry?6:15)) text+=c;
            }
            if (codeEntry) roomCode=text; else address=text;
            if (!Key(KeyCode.Return) && !Key(KeyCode.KeypadEnter)) return;
            if (!IPAddress.TryParse(address,out var ip) || !CrewLink.Local(ip) || ip.ToString()!=address)
            {
                problem="Use a private IPv4 address on your shared network.";
                codeEntry=false;
                return;
            }
            problem="";
            if (!Host && (!codeEntry || roomCode.Length!=6)) { codeEntry=true; return; }
            lobby=false;
            JoinCrew(new[]{"-crew",station.ToString(),address,roomCode},0);
        }
    }
}
