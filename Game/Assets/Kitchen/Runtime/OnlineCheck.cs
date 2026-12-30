using System;
using System.Collections;
using System.IO;
using Kitchen.Network;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        // Drive the same lobby inputs as the Windows player. A unique stop file
        // lets the test release individual seats without killing their process.
        IEnumerator CheckOnline(string[] args,int at)
        {
            testing=true;
            Application.targetFrameRate=30;
            var seat=args[at+1];
            var id=Guid.ParseExact(args[at+2],"N");
            string stop=Path.Combine(Application.dataPath,"../../Logs",id.ToString("N")+".leave");
            void Press(KeyCode key)
            {
                checkKey=key;
                LobbyInput();
                checkKey=KeyCode.None;
                PresentKitchen(0);
            }
            Press(KeyCode.Tab);
            Press(seat=="Cook"?KeyCode.Alpha1:seat=="Finish"?KeyCode.Alpha3:KeyCode.Alpha2);
            if (seat=="Cook") { Press(KeyCode.RightArrow); Press(KeyCode.LeftArrow); }
            else roomCode=args[at+3];
            Press(KeyCode.Return);
            if (room==null) { Debug.LogError("No online attempt"); Application.Quit(1); yield break; }
            if (seat=="Cancel") Press(KeyCode.B);
            int last=0;
            while (room!=null)
            {
                yield return null;
                Press(File.Exists(stop)?KeyCode.B:KeyCode.None);
                if (room==null || room.Phase!=RoomPhase.Waiting || last==room.Mask) continue;
                last=room.Mask;
                Debug.Log("ROOM "+room.Code+" "+seat+" MASK "+last);
            }
            if (problem!="")
            {
                Debug.Log("ROOM REJECTED "+problem);
                Press(KeyCode.B);
            }
            yield return null;
            if (!choosing || !online || OnlineRoom.HasActiveRunner) { Debug.LogError("Lobby reset failed"); Application.Quit(1); yield break; }
            Press(KeyCode.Tab);
            if (online) { Application.Quit(1); yield break; }
            Debug.Log("PASS lobby return "+seat);
            Application.Quit(0);
        }
    }
}
