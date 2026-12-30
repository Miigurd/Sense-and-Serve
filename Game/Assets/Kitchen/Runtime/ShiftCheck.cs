using System;
using System.Collections;
using Kitchen.Network;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        bool shiftCheck;
        int verifiedSeats, releasedRound;
        static ServiceShift FixtureShift(int number)
        {
            for(int seed=0;seed<512;seed++)
            {
                var s=new ServiceShift(seed);
                if(s[0].Call(Station.Cook)[4]-'0'==(number-1)/2 &&
                    s[0].Layout(Station.Finish).StartsWith("Rice")==((number&1)==1)) return s;
            }
            throw new InvalidOperationException("Missing fixture");
        }

        // Isolated test rooms. Only Cook chooses the seed. Guests act on the
        // same private projections, manual relays and acknowledgements as players.
        IEnumerator CheckShift(string[] args,int at)
        {
            testing=shiftCheck=true;
            Application.targetFrameRate=30;
            string who=args[at+1];
            void Press(KeyCode key,double dt=0)
            {
                checkKey=key;
                UpdateCrew(Time.unscaledTimeAsDouble,dt);
                checkKey=KeyCode.None;
                PresentKitchen(dt);
            }
            Press(KeyCode.Tab);
            Press(who=="Cook"?KeyCode.Alpha1:who=="Prep"?KeyCode.Alpha2:KeyCode.Alpha3);
            if(!Host) roomCode=args[at+2];
            Press(KeyCode.Return);
            double limit=Time.unscaledTimeAsDouble+90;
            bool announced=false;
            while(room!=null && !room.Ready && Time.unscaledTimeAsDouble<limit)
            {
                if(Host && room.Phase==RoomPhase.Waiting && !announced)
                {
                    Debug.Log("SHIFT ROOM "+room.Code);
                    announced=true;
                }
                yield return null;
                Press(KeyCode.None);
            }
            if(room==null || !room.Ready) throw new InvalidOperationException("Test room failed "+problem);
            if(Host) Press(KeyCode.Return);
            bool stress=OnlineRoom.Stress, dropped=false, restored=false;
            Vector2 saved=default;
            int done=0, step=0, stopAck=0;
            bool sent=false, pauseSeen=false;
            double moveAt=0;
            int stride=0, loggedHold=0;
            limit=Time.unscaledTimeAsDouble+35;
            while(done<16)
            {
                yield return null;
                double now=Time.unscaledTimeAsDouble;
                if(now>limit || room==null)
                {
                    string state=Host ? $"{shift?[0]?.Location} {shift?[0]?.Owner} {floor.state[0]} {floor.state[8]}" :
                        $"{Seat?.Location} {frame?.status} x={frame?.bodies[(int)station*4]} z={frame?.bodies[(int)station*4+1]}";
                    throw new InvalidOperationException($"Shift timeout {who} round {done+1} step {step} {state}");
                }
                Press(KeyCode.None,Math.Min(.08,Time.unscaledDeltaTime));
                if(lobby || recovering) { stride=stopAck=0; continue; }
                if(Host)
                {
                    if(!pauseSeen)
                    {
                        if(!pausedPlate)
                        {
                            Press(KeyCode.P);
                            completedAt=shift.Seconds;
                        }
                        if(verifiedSeats!=6) continue;
                        if(shift.Seconds!=completedAt) throw new InvalidOperationException("Paused clock moved");
                        verifiedSeats=0;
                        Press(KeyCode.P);
                        pauseSeen=true;
                        Debug.Log("PASS shared pause and resume");
                    }
                    if(shift.Closed || round==16 && shift.Paid==1)
                    {
                        if(verifiedSeats!=6) continue;
                        if(shift.Paid!=1 || shift.Earnings!=140 || shift.Best!=100 || round==16 && shift.Closed)
                            throw new InvalidOperationException("Final payment or shutdown state");
                        Debug.Log("PASS online plate "+round+" score 100 PHP 140");
                        verifiedSeats=0;
                        done=round;
                        step=0;
                        limit=now+35;
                        if(done<16) Press(KeyCode.Return);
                        continue;
                    }
                    if(shift.Paid>0)
                    {
                        if(shift.Paid!=1 || shift.Earnings!=140 || shift.Best!=100)
                            throw new InvalidOperationException("Payment mismatch "+shift.Earnings);
                        Press(KeyCode.None,300);
                        continue;
                    }
                    var p=shift[0];
                    int dish=p.Call(Station.Cook)[4]-'0';
                    if(step==0)
                    {
                        CheckSpawn(floor.state);
                        Press(KeyCode.Home);
                        Press(dish<4?KeyCode.Alpha3:KeyCode.Alpha4);
                        Press(dish/2%2==0?KeyCode.Alpha5:KeyCode.Alpha6);
                        step=1;
                    }
                    if(p.Location==Tray.Input)
                    {
                        Press(p.Side==0?KeyCode.Alpha1:KeyCode.Alpha2);
                        Press(KeyCode.V);
                        Press(KeyCode.V);
                        int t=dish<4?6:8;
                        // Advance the simulation clock without fast-forwarding a guest's walk.
                        shift.Advance(t,CrewCue);
                        Press(KeyCode.F);
                        shift.Advance(t+3*(dish%2),CrewCue);
                        Press(KeyCode.Space);
                        if(p.Location!=Tray.Output) throw new InvalidOperationException("Cook release");
                    }
                    continue;
                }
                if(frame==null || frame.round<=done) continue;
                if(frame.paused)
                {
                    if(stress && pauseSeen && loggedHold!=frame.round && (frame.round==4 || frame.round==5))
                    {
                        loggedHold=frame.round;
                        Debug.Log("PASS held view "+frame.round+" "+frame.seconds.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
                    }
                    if(!pauseSeen) room.Submit("paused "+frame.round);
                    pauseSeen=true;
                    continue;
                }
                if(frame.round!=done+1) throw new InvalidOperationException("Skipped round");
                if(frame.closed || frame.round==16 && frame.paid==1)
                {
                    if(frame.paid!=1 || frame.earnings!=140 || frame.closed && frame.best!=100 ||
                       station==Station.Finish && releasedRound!=frame.round)
                        throw new InvalidOperationException("Guest score or audio");
                    done=frame.round;
                    Debug.Log("PASS online plate "+done+" score 100 PHP 140");
                    room.Submit("checked "+done);
                    step=0;
                    sent=false;
                    limit=now+35;
                    continue;
                }
                var a=frame.rail[0];
                if(a==null) continue;
                bool prep=station==Station.Prep;
                frame.message=frame.message??"";
                if(prep && (!string.IsNullOrEmpty(a.Placement) || a.Rice!=0 || frame.message.Contains("One") || frame.message.Contains("Two")) ||
                   !prep && (a.Cuts!=0 || a.Portion!=0) || frame.message.Contains("Firm") || frame.message.Contains("Soft"))
                    throw new InvalidOperationException("Wrong role information");
                int side=frame.round%2;
                float x=frame.bodies[4*(int)station],z=frame.bodies[4*(int)station+1];
                bool bay=frame.round==2 || frame.round==3;
                if(stress && stride>0)
                {
                    if(frame.ack<stride) continue;
                    stride=0;
                    moveAt=now+.36;
                }
                if(stress && now<moveAt) continue;
                if(stopAck>0 && frame.ack<stopAck) continue;
                void Move(int direction)
                {
                    if(now<moveAt) return;
                    moveAt=now+.07;
                    SendSeat("move",direction);
                    if(stress) stride=room.LastCommand;
                }
                bool StopAt(bool inRange,int direction)
                {
                    if(!inRange) { stopAck=0; Move(direction); return false; }
                    if(stopAck==0) { SendSeat("move",4); stopAck=room.LastCommand; return false; }
                    stopAck=0;
                    return true;
                }
                if(stress && !room.Relayed) throw new InvalidOperationException("Expected relay");
                if(stress && !dropped && (prep && frame.round==4 && step==1 && a.Location==Tray.Packed ||
                    !prep && frame.round==5 && step==3 && a.Location==Tray.Transit))
                {
                    saved=new Vector2(x,z);
                    dropped=true;
                    limit=now+85;
                    _=room.Leave();
                    continue;
                }
                if(dropped && !restored)
                {
                    if(a.Owner!=(int)station || a.Location!=(prep?Tray.Packed:Tray.Transit) ||
                        new Vector2(x,z)!=saved || a.Number!=1) throw new InvalidOperationException("Lost custody");
                    restored=true;
                    Debug.Log("PASS restored tray via relay "+who);
                }
                if(step==0)
                {
                    if(string.IsNullOrEmpty(frame.message)) continue;
                    bool pork=frame.message.Contains("Tocino");
                    if(prep)
                    {
                        SendSeat("focus",1);
                        SendSeat("scoop",1);
                        Carry(pork?Transfer.Pork:Transfer.Beef);
                        Carry(Transfer.Board);
                        for(int i=1;i<=3;i++) SendSeat("cut",25*i);
                        SendSeat("fill",pork?120:100);
                        SendSeat("egg");
                        Carry(Transfer.Pack);
                        SendSeat("focus",0);
                    }
                    else
                    {
                        SendSeat("note",pork?1:0);
                        SendSeat("cut",25);
                        Carry(Transfer.Lift);
                    }
                    step=1;
                }
                if(step==1)
                {
                    float target=side==0?-.70f:.70f;
                    if(prep && a.Location!=Tray.Packed) continue;
                    if(!StopAt(Math.Abs(x-target)<=.40f,x<target?5:3)) continue;
                    step=bay?10:2;
                }
                if(step==10)
                {
                    if(!StopAt(z<-.64f,1)) continue;
                    if(prep)
                    {
                        Carry(side==0?Transfer.ParkA:Transfer.ParkB);
                        step=12;
                    }
                    else step=11;
                }
                if(step==11 && a.Bay==side)
                {
                    Carry(Transfer.Collect);
                    Carry(Transfer.Collect);
                    step=12;
                }
                if(step==12 && a.Owner==2)
                {
                    if(prep) continue;
                    if(!StopAt(z>.68f,7)) continue;
                    Carry(side==0?Transfer.Left:Transfer.Right);
                    Debug.Log("PASS shared bay "+side);
                    step=2;
                }
                if(step==2 && prep && !sent)
                {
                    if(frame.round==1)
                    {
                        if(!KitchenHands.Reach(KitchenFloor.Position(frame.bodies,0),KitchenFloor.Position(frame.bodies,2))) continue;
                        Carry(Transfer.GiveFinish);
                        Carry(Transfer.GiveFinish);
                    }
                    else Carry(side==0?Transfer.Left:Transfer.Right);
                    sent=true;
                }
                if(prep) continue;
                if(step==2 && frame.round==1 && a.Location==Tray.Packed && a.Owner==2 && !sent)
                {
                    Carry(Transfer.Right);
                    sent=true;
                    Debug.Log("PASS direct tray exchange");
                }
                if(step==2 && a.Location==Tray.Output)
                {
                    if(!KitchenHands.Reach(new Vector2(x,z),KitchenHands.Slot(a.Side,true)))
                        throw new InvalidOperationException("Outside pickup reach "+x+" "+z);
                    if(a.Rice!=0) throw new InvalidOperationException("Unauthorized scoop");
                    Carry(Transfer.Lift);
                    Carry(Transfer.Lift);
                    step=3;
                }
                if(step==3 && a.Location==Tray.Transit)
                {
                    if(!StopAt(x>=2.18f && x<=3.32f,x<2.18f?5:3)) continue;
                    SendSeat("focus",1);
                    Carry(Transfer.Plate);
                    bool left=a.Placement.StartsWith("Rice");
                    SendSeat("scoop",1);
                    if(frame.message.Contains("Two")) SendSeat("scoop",1);
                    SendSeat("place",left?0:2);
                    SendSeat("place",4);
                    SendSeat("place",left?8:6);
                    SendSeat("confirm");
                    step=4;
                }
                if(step==4 && a.Confirming)
                {
                    SendSeat("send");
                    SendSeat("send");
                    step=5;
                }
            }
            if(!Host)
            {
                limit=Time.unscaledTimeAsDouble+75;
                while(!lobby && Time.unscaledTimeAsDouble<limit)
                {
                    yield return null;
                    Press(KeyCode.None);
                }
                if(!lobby || room!=null || !problem.Contains("1 paid, PHP 140")) throw new InvalidOperationException("Lost result");
                if(recovering || frame!=null || shift!=null) throw new InvalidOperationException("Uncleared room");
                Debug.Log("PASS host exit and confirmed receipt");
                while(OnlineRoom.HasActiveRunner && Time.unscaledTimeAsDouble<limit) yield return null;
                if(OnlineRoom.HasActiveRunner) throw new InvalidOperationException("Stale runner");
            }
            if(room!=null)
            {
                Debug.Log("PASS host left during paid shift");
                var leave=room.Leave();
                while(!leave.IsCompleted) yield return null;
            }
            Debug.Log("PASS online service "+who);
            Application.Quit(0);
        }
    }
}
