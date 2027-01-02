using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        readonly KitchenFloor floor=new KitchenFloor();
        ServiceStage kitchen;
        int lastDrive=-1;
        double nextDrive;
        bool overlay,helpOpen,hideControls;
        bool Serving => !lobby && !recovering && problem=="" && (Host ?
            full && shift!=null && !shift.Closed && !frozen && !pausedPlate :
            (online || server!=null) && frame!=null && frame.connected && frame.round>0 && !frame.paused && !frame.closed &&
            !(frame.status??"").StartsWith("Unranked"));

        void OpenStage()
        {
            if(kitchen!=null) Destroy(kitchen.model.gameObject);
            kitchen=new ServiceStage();
            overlay=true;
            lastDrive=-1;
            helpOpen=hideControls=false;
        }

        void PresentKitchen(double dt)
        {
            if(!Host && (!Serving || Modal || helpOpen || !Application.isFocused || SketchOpen ||
                frame.bodies[4*(int)station+3]==0 || Seat?.Location!=Tray.Measuring))
            {
                charging=false;
                fill=0;
            }
            bool sketchOpen=!Host && SketchOpen;
            bool capture=Serving && !Host && !crewCheck && !testing && !sketchOpen && !Modal && !helpOpen &&
                Application.isFocused && frame.bodies[4*(int)station+3]==0;
            if(capture!=(Cursor.lockState==CursorLockMode.Locked) || Cursor.visible==capture)
            {
                Cursor.lockState=capture?CursorLockMode.Locked:CursorLockMode.None;
                Cursor.visible=!capture;
            }
            overlay=Serving || lobby;
            if(!overlay || !online) room?.MuteVoice();
            if(!overlay)
            {
                if(kitchen!=null) kitchen.camera.enabled=false;
                return;
            }
            if(kitchen==null) OpenStage();
            kitchen.camera.enabled=true;
            if(lobby)
            {
                kitchen.hud.entering=!choosing;
                kitchen.hud.online=online;
                kitchen.hud.region=region;
                kitchen.hud.roomPhase=room?.Phase;
                kitchen.hud.occupied=room?.Mask??0;
                kitchen.hud.role=station;
                kitchen.hud.connection=address+(codeEntry?"":"_");
                kitchen.hud.pin=roomCode+(codeEntry?"_":"");
                kitchen.hud.notice=problem;
                return;
            }
            var hud=kitchen.hud;
            hud.controls=Controls;
            hud.touch=stoveHand;
            hud.hover=target;
            hud.wheelOpen=signals;
            hud.wheelChoice=wheelIndex;
            hud.item=selected;
            hud.fill=fill;
            hud.knife=knife;
            hud.hideCook=hideControls;
            hud.showHelp=helpOpen;
            if(!Host)
            {
                hud.notice=discard?"X again to discard. Backspace cancels.":
                    discardSaved?"Delete again to discard saved food.":
                    Held(KeyCode.L)?"Recording wait":
                    !string.IsNullOrEmpty(frame.status)?frame.status:
                    !string.IsNullOrEmpty(frame.receipt)?frame.receipt:
                    frame.savedNumber>0?"Saved tray "+frame.savedNumber+"   G to reuse":"";
            }
            var view=Host?CrewRules.View(shift,Station.Cook):frame;
            if(Host) view.bodies=floor.state;
            var local=online && !Host?prediction.Project(view,station,Time.unscaledTimeAsDouble):null;
            hud.padOpen=sketchOpen;
            hud.voiceStatus=online && !testing ? room.Speak(Serving,Application.isFocused && !Modal && !helpOpen && talking,
                view.bodies,sound.CuePlaying) : "";
            if(hud.voiceStatus=="Hold T   /   Talk")
                hud.voiceStatus=(Controls.toggleTalk?"Toggle ":"Hold ")+Controls.Name(KeyCode.T)+"   /   Talk";
            kitchen.Show(station,view,slot,burner,(float)dt,local);
        }

        int DriveCode()
        {
            if(!Application.isFocused || Modal) return 4;
            int x=(Input.GetKey(KeyCode.RightArrow)||Held(KeyCode.V)||Held(KeyCode.D)?1:0)
                 -(Input.GetKey(KeyCode.LeftArrow)||Held(KeyCode.A)?1:0);
            int y=(Input.GetKey(KeyCode.UpArrow)||Held(KeyCode.W)?1:0)
                 -(Input.GetKey(KeyCode.DownArrow)||Held(KeyCode.S)?1:0);
            return 4+x+3*y;
        }

        void RemoteWalk(double now)
        {
            if(crewCheck) return;
            bool focused=frame.bodies[4*(int)station+3]>0;
            if(Key(KeyCode.C) && !helpOpen && !SketchOpen)
            {
                SendSeat("focus",focused?0:1);
                ResetStationInput();
                lastDrive=-1;
                return;
            }
            if(focused || kitchen==null) return;
            bool walk=!Modal && !helpOpen && !SketchOpen && Application.isFocused;
            if(walk && Cursor.lockState==CursorLockMode.Locked)
                kitchen.Look(Input.GetAxisRaw("Mouse X")*2.3f,Input.GetAxisRaw("Mouse Y")*2.3f);
            int code=walk?DriveCode():4;
            int input=(Mathf.RoundToInt(kitchen.yaw)%360)*9+code;
            if(code!=lastDrive%9 || now>=nextDrive && (code!=4 || input!=lastDrive))
            {
                SendSeat("move",input);
                lastDrive=input;
                nextDrive=now+.05;
            }
        }

        void PanHome()
        {
            floor.Recenter(burner);
            sound.Signal("Knock",burner);
            sound.Feedback(burner==0?"panLeft":"panRight");
        }

        void HostWalk()
        {
            if(crewCheck || helpOpen || Modal) { floor.Drive(station,4); return; }
            if(Key(KeyCode.F2)) hideControls=!hideControls;
            if(Key(KeyCode.Home)) { PanHome(); return; }
            if(Key(KeyCode.C))
            {
                if(floor.Working(station)) floor.Focus(station,false);
                else if(KitchenFloor.Near(floor.state,1)) PanHome();
                else sound.Signal("Blocked",burner);
                return;
            }
            if(floor.Working(station)) return;
            floor.Drive(station,DriveCode());
            if(Key(KeyCode.Alpha1) || Key(KeyCode.Alpha2))
            {
                burner=Key(KeyCode.Alpha1)?0:1;
                if(plate==null) PanHome();
                else floor.Recenter(burner);
            }
        }
    }
}
