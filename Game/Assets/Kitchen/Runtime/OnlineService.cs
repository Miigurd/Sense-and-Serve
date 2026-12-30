using System;
using System.Collections.Generic;
using Kitchen.Network;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        readonly WalkPrediction prediction=new WalkPrediction();
        static Station GuestRole(LobbySeat seat) => seat==LobbySeat.Prep ? Station.Prep : Station.Finish;
        static readonly LobbySeat[] Guests={LobbySeat.Prep,LobbySeat.Finish};

        void StartOnline()
        {
            lobby=false;
            full=true;
            frozen=aborted=false;
            lastFrame=0;
            frame=null;
            inbox.Clear();
            ResetStationInput();
            AudioListener.volume=station==Station.Prep?0:1;
            Application.targetFrameRate=60;
            if(Host)
            {
                BeginCrew();
                Broadcast(Time.unscaledTimeAsDouble);
            }
            else ReceiveOnline();
        }

        const double RecoverySeconds=60;
        double recoveryUntil,retryAt,heldSeconds;
        bool recovering => recoveryUntil>0;

        void HoldKitchen(double now)
        {
            if(!recovering)
            {
                recoveryUntil=now+RecoverySeconds;
                retryAt=now+1;
                floor.Stop();
                inbox.Clear();
                prediction.Clear();
                ResetStationInput();
                lastDrive=-1;
                sound.Suspend(true);
                if(Host)
                {
                    frozen=true;
                    heldSeconds=shift.Seconds;
                }
            }
            if(Host) sound.Pump(null);
            if(now>=recoveryUntil || room.RoomGone || Host && room.Phase!=RoomPhase.Waiting)
            {
                StopOnline(Host && now>=recoveryUntil?"Seat timed out.":"Room closed.");
                return;
            }
            if(!Host && room.Phase==RoomPhase.Closed && now>=retryAt)
            {
                room=room.Retry();
                retryAt=now+3;
                room.Connect();
            }
            if(!room.Ready) return;
            if(Host)
            {
                Broadcast(now);
                if(!room.ViewsConfirmed) return;
                if(shiftCheck && shift.Seconds!=heldSeconds) throw new InvalidOperationException("Recovery clock moved");
                room.ResumeKitchen();
                frozen=false;
                if(shiftCheck) Debug.Log("PASS recovery clock "+round+" "+heldSeconds.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                if(room.Restoring || !room.InService) return;
                ReceiveOnline();
            }
            recoveryUntil=0;
            sound.Suspend(Host && pausedPlate);
        }

        void StopOnline(string reason)
        {
            int paid=Host?shift.Paid:frame?.paid??0;
            int total=Host?shift.Earnings:frame?.earnings??0;
            recoveryUntil=0;
            sound.Suspend(false);
            sound.Clear();
            AudioListener.volume=1;
            shift=null;
            frame=null;
            plate=null;
            pausedPlate=full=frozen=false;
            round=0;
            prediction.Clear();
            inbox.Clear();
            EnterLobby();
            online=true;
            problem=reason+" Last confirmed: "+paid+" paid, PHP "+total+".";
        }

        void ReceiveOnline()
        {
            var data=room.TakeView();
            if(data!=null) ReadHost(data);
            if(frame==null) return;
            string cue;
            while((cue=room.TakeSound(frame.round))!=null)
                if(Serving) ReadHost(cue);
        }

        void UpdateOnline(double now,double dt)
        {
            if (room==null || Key(KeyCode.Escape))
            {
                StopOnline(Key(KeyCode.Escape)?"Left the online shift.":"Crew disconnected. Start a new room.");
                return;
            }
            if(!room.Ready || room.Restoring || recovering)
            {
                HoldKitchen(now);
                return;
            }
            if(Host)
            {
                foreach(var seat in Guests)
                {
                    var actions=room.Actions(seat);
                    for(int n=0;n<64 && actions.Pop(out var line);n++)
                    {
                        if(shiftCheck && (((shift.Closed || round==16 && shift.Paid==1) && line=="checked "+round) ||
                            (pausedPlate && line=="paused "+round)))
                            verifiedSeats|=1<<(int)seat;
                        else inbox.Enqueue(new KeyValuePair<Station,string>(GuestRole(seat),line));
                    }
                }
                RunKitchen(now,dt);
                Broadcast(now);
                return;
            }
            ReceiveOnline();
            if(Serving && !testing)
            {
                RemoteWalk(now);
                if(!helpOpen && !Key(KeyCode.C)) RemoteInput(dt);
            }
            if(station==Station.Finish && Serving) sound.Pump(null,null,frame.rail);
        }
    }

    // Replay unacknowledged directions only for the local avatar. Host coordinates
    // remain untouched for work, collision checks and item transfers.
    public sealed class WalkPrediction
    {
        readonly KitchenFloor projected=new KitchenFloor();
        readonly Queue<(int sequence,int input,double time)> pending=new Queue<(int,int,double)>();
        public void Clear() => pending.Clear();
        public void Drive(int sequence,int input,double now)
        {
            if(sequence<=0) return;
            if(pending.Count>=32) pending.Dequeue();
            pending.Enqueue((sequence,input,now));
        }
        public float[] Project(CrewFrame frame,Station who,double now)
        {
            while(pending.Count>0 && pending.Peek().sequence<=frame.ack) pending.Dequeue();
            if(pending.Count==0 || frame.bodies[(int)who*4+3]>0) return frame.bodies;
            projected.Stop();
            Array.Copy(frame.bodies,projected.state,12);
            double cursor=Math.Max(now-.25,pending.Peek().time);
            foreach(var move in pending)
            {
                double at=Math.Max(cursor,move.time);
                projected.Advance(at-cursor);
                projected.LookMove(who,move.input);
                cursor=at;
            }
            projected.Advance(Math.Max(0,now-cursor));
            return projected.state;
        }
    }
}
