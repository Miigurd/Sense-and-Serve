using System;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        bool checkReady, checkPlate, rejoined, heardOrder, heardBell, sawRelay;
        int checkStep;
        double completedAt;
        int walkCheck;
        static void CheckSpawn(float[] positions)
        {
            for(int i=0;i<3;i++)
                if(KitchenFloor.Position(positions,i)!=KitchenFloor.Home(i) || positions[4*i+3]!=0)
                    throw new InvalidOperationException("Stale position "+i);
        }

        void ExerciseCrew(double now)
        {
            foreach (var a in GetComponents<AudioSource>())
            {
                if (!a.isPlaying) continue;
                if (station==Station.Prep || (!Host && !a.clip.name.StartsWith("fx") && !a.clip.name.StartsWith("right")))
                    throw new InvalidOperationException("Unexpected audio on "+station);
                if (a.clip.name.StartsWith("dish")) heardOrder=true;
                if (a.clip.name=="fxCrackle") heardBell=true;
            }

            if (Host)
            {
                if (round==2)
                {
                    if (now-completedAt>3) Application.Quit(0);
                    return;
                }
                if (full && shift==null && !checkReady)
                {
                    checkReady=true;
                    BeginCrew();
                    CheckSpawn(floor.state);
                    burner=1;
                    floor.Recenter(1);
                    burner=0;
                    floor.Recenter(0);
                    Message(station,1,0);
                }
                if (shift==null) return;
                if (frozen)
                {
                    if (full)
                    {
                        frozen=false;
                        rejoined=true;
                        sound.Clear();
                        Debug.Log("PASS crew reconnect");
                    }
                    return;
                }
                var p=shift[0];
                if(walkCheck==0 && floor.Working(Station.Prep) && floor.Working(Station.Finish))
                {
                    walkCheck++;
                    Debug.Log("PASS live stations");
                }
                if (p!=null && p.Location==Tray.Input && heardOrder && heardBell)
                {
                    p.HeatStep(station,p.Side,1);
                    p.HeatStep(station,p.Side,1);
                }
                if (p!=null && p.Location==Tray.Heating)
                {
                    if (p.AudioPan.Units>=6 && !p.Flipped)
                    {
                        p.Flip(station,p.Side);
                        CrewCue(p.Side,"Flipped");
                    }
                    if (p.AudioPan.Units>=12 && p.Release(station,p.Side)) CrewCue(p.Side,"Released");
                }
                if (shift.Paid==1 && rejoined && !shift.Closed)
                {
                    if (completedAt==0) completedAt=now;
                    if (now-completedAt>1)
                    {
                        shift.Advance(300);
                        completedAt=now;
                        Debug.Log("PASS crew host paid "+shift.Earnings);
                    }
                }
                if (shift.Closed && now-completedAt>2)
                {
                    BeginCrew();
                    CheckSpawn(floor.state);
                    completedAt=now;
                    if (shift.Paid!=0 || sketch.Count!=0 || notes[0]!=null || notes[2]!=null)
                        throw new InvalidOperationException("Stale crew state");
                    Debug.Log("PASS crew restart");
                }
                return;
            }
            if (frame==null || frame.round==0) return;
            if (frame.round==2)
            {
                CheckSpawn(frame.bodies);
                if (!checkPlate || frame.paid!=0 || frame.earnings!=0 || frame.sketch?.Length>0 ||
                    !string.IsNullOrEmpty(frame.message) || Seat?.Number!=1)
                    throw new InvalidOperationException("Stale seat");
                Debug.Log("PASS clean seat");
                Application.Quit(0);
                return;
            }
            if (!frame.connected || frame.paused) return;
            if(walkCheck==0)
            {
                SendSeat(station==Station.Prep?"bin":"scoop",1);
                SendSeat("move",7);
                walkCheck=1;
                return;
            }
            if(walkCheck==1)
            {
                int seat=(int)station;
                if(frame.bodies[seat*4+1]<KitchenFloor.Home(seat).y+.06f) return;
                SendSeat("move",4);
                SendSeat("focus",1);
                walkCheck=2;
                return;
            }
            if(walkCheck==2)
            {
                if(frame.bodies[3]==0 || frame.bodies[11]==0 || frame.bodies[7]==0) return;
                if(Seat==null || station==Station.Prep && Seat.Location!=Tray.Bin || Seat.Rice!=0)
                    throw new InvalidOperationException("Work outside station");
                walkCheck=3;
                Debug.Log("PASS live stations");
            }
            if (frame.closed)
            {
                if (!checkPlate && frame.paid==1 && sawRelay && (station==Station.Prep || heardBell))
                {
                    checkPlate=true;
                    Debug.Log("PASS crew "+station+" paid "+frame.earnings);
                }
                return;
            }
            if (station==Station.Finish && !rejoined && Seat?.Owner==(int)station && Seat.Location==Tray.Transit)
            {
                rejoined=true;
                server.Dispose();
                server=null;
                heartbeat=now+1;
                return;
            }
            if (Seat==null || Seat.Number!=1) return;
            if (!sawRelay && frame.message!=null && frame.message.Contains("Tapa"))
            {
                sawRelay=true;
                SendSeat("note",0);
                if (station==Station.Finish)
                {
                    SendSeat("draw",1010);
                    SendSeat("bell",0);
                    SendSeat("bin",1);
                }
            }
            if (!sawRelay) return;
            if (station==Station.Prep && (frame.sketch==null || frame.sketch.Length!=1 || frame.sketch[0]!=1010)) return;
            if (station==Station.Prep && checkStep==0 && Seat.Location==Tray.Bin)
            {
                SendSeat("scoop",1);
                Carry(Transfer.Beef);
                Carry(Transfer.Board);
                SendSeat("cut",25);
                SendSeat("cut",50);
                SendSeat("cut",75);
                SendSeat("fill",100);
                SendSeat("egg");
                Carry(Transfer.Pack);
                SendSeat("focus",0);
                checkStep++;
            }
            float x=frame.bodies[(int)station*4];
            if(station==Station.Prep && checkStep==1 && Seat.Location==Tray.Packed)
            {
                if(Seat.Owner!=(int)station) throw new InvalidOperationException("Missing sealed tray");
                if(x<.3f) { SendSeat("move",5); return; }
                SendSeat("move",4);
                Carry(Transfer.Right);
                checkStep++;
            }
            if(station==Station.Prep && checkStep==2 && Seat.Location>=Tray.Input)
            {
                Debug.Log("PASS carried input");
                checkStep++;
            }
            if (station==Station.Finish && checkStep==0 && Seat.Location==Tray.Output)
            {
                if (Seat.Rice!=0 || Seat.Main!=MainDish.Tapa) throw new InvalidOperationException("Role check failed");
                SendSeat("focus",0);
                if(x>1.18f) { SendSeat("move",3); return; }
                SendSeat("move",4);
                Carry(Transfer.Lift);
                checkStep++;
            }
            if(station==Station.Finish && checkStep==1 && rejoined)
            {
                if(Seat.Owner!=(int)station || Seat.Location!=Tray.Transit)
                    throw new InvalidOperationException("Lost cooked tray on reconnect");
                if(x<2.2f) { SendSeat("move",5); return; }
                Debug.Log("PASS carried output reconnect");
                SendSeat("move",4);
                SendSeat("focus",1);
                Carry(Transfer.Plate);
                SendSeat("scoop",1);
                SendSeat("place",0);
                SendSeat("place",4);
                SendSeat("place",8);
                SendSeat("confirm");
                checkStep++;
            }
            if (station==Station.Finish && checkStep==2 && Seat.Confirming)
            {
                SendSeat("send");
                SendSeat("send");
                checkStep++;
            }
        }
    }
}
