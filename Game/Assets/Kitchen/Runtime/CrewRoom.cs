using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        bool crew, crewCheck, full, frozen, aborted;
        bool Host => station==Station.Cook;
        string roomCode, problem="", address;
        TcpListener listener;
        CrewLink server;
        readonly List<CrewLink> peers=new List<CrewLink>();
        readonly Queue<KeyValuePair<Station,string>> inbox=new Queue<KeyValuePair<Station,string>>();
        readonly string[] notes=new string[3], replies=new string[3];
        CrewFrame frame;
        double lastFrame, heartbeat, lostAt, checkStart;
        int round;
        SeatPlate Seat => frame?.rail?[slot];
        static readonly string[] words={"Tapa","Tocino","n1","n2","Soft","Firm","repeatPlease"};
        static readonly string[] labels3={"Tapa","Tocino","One","Two","Soft","Firm","Repeat?"};

        bool OpenCrew()
        {
            var args=Environment.GetCommandLineArgs();
            int k=Array.IndexOf(args,"-crew");
            if (k<0)
            {
                if (Array.IndexOf(args,"-crewLobby")<0) return false;
                EnterLobby();
                int test=Array.IndexOf(args,"-checkOnline");
                int service=Array.IndexOf(args,"-checkShift");
                if(service>=0) StartCoroutine(CheckShift(args,service));
                else if(test>=0) StartCoroutine(CheckOnline(args,test));
                else if(Array.IndexOf(args,"-checkLobby")>=0) StartCoroutine(CheckLobbyCamera());
                return true;
            }
            JoinCrew(args,k);
            return true;
        }

        void JoinCrew(string[] args,int k)
        {
            crew=true;
            Application.runInBackground=true;
            Application.targetFrameRate=60;
            checkStart=Time.unscaledTimeAsDouble;
            try
            {
                if (args.Length<=k+3 || !Enum.TryParse(args[k+1],true,out station) ||
                    !Enum.IsDefined(typeof(Station),station)) throw new ArgumentException();
                var ip=IPAddress.Parse(args[k+2]);
                address=ip.ToString();
                roomCode=args[k+3];
                if (!CrewLink.Local(ip) || roomCode.Length!=6 || !int.TryParse(roomCode,out _)) throw new ArgumentException();
                crewCheck=IPAddress.IsLoopback(ip) && Array.IndexOf(args,"-crewCheck")>=0;
                AudioListener.volume=station==Station.Prep?0:1;
                if (Host)
                {
                    listener=new TcpListener(ip,CrewLink.Port);
                    listener.Start(4);
                }
                else ConnectSeat(checkStart);
                Debug.Log("Crew room opened "+station);
            }
            catch (Exception e) { problem="Check the local address, seat and room code. "+e.GetType().Name; }
        }

        void ConnectSeat(double now)
        {
            server?.Dispose();
            server=new CrewLink(IPAddress.Parse(address),now);
            server.Send("crew5 "+roomCode+" "+station);
            frame=null;
            ResetStationInput();
        }

        void CloseCrew()
        {
            if (room!=null) { _=room.Leave(); room=null; }
            listener?.Stop();
            server?.Dispose();
            foreach (var p in peers) p.Dispose();
            peers.Clear();
        }

        bool Present(Station role) => peers.Exists(p=>p.Joined && p.Role==role);

        void Receive(CrewLink peer,string line)
        {
            if (!peer.Joined)
            {
                if (line=="crew5 "+roomCode+" Prep") peer.Role=Station.Prep;
                else if (line=="crew5 "+roomCode+" Finish") peer.Role=Station.Finish;
                else throw new FormatException();
                if (Present(peer.Role)) throw new FormatException();
                peer.Joined=true;
                return;
            }
            if (line!="ping" && line.Length<80 && inbox.Count<128)
                inbox.Enqueue(new KeyValuePair<Station,string>(peer.Role,line));
        }

        void HostNetwork(double now)
        {
            if (listener.Pending())
            {
                var c=listener.AcceptTcpClient();
                if (peers.Count>=6 || !CrewLink.Local(((IPEndPoint)c.Client.RemoteEndPoint).Address)) c.Close();
                else peers.Add(new CrewLink(c,now));
            }
            for(int i=peers.Count-1;i>=0;i--)
            {
                var p=peers[i];
                if (p.Pump(now,line=>Receive(p,line))) continue;
                p.Dispose();
                peers.RemoveAt(i);
            }
            bool together=Present(Station.Prep) && Present(Station.Finish);
            if (full!=together)
            {
                full=together;
                if (!full)
                {
                    lostAt=now;
                    if (shift!=null && !shift.Closed)
                    {
                        Array.Clear(waiting,0,waiting.Length);
                        frozen=true;
                        floor.Stop();
                        sound.Clear();
                        sound.Say("lostSeat");
                    }
                }
                else if (shift==null || frozen) sound.Say("readyCrew");
            }
            if (!full && frozen && now-lostAt>=60)
            {
                aborted=true;
                frozen=false;
                shift=null;
                plate=null;
                sound.Clear();
            }
        }

        void Broadcast(double now)
        {
            if (now<lastFrame) return;
            lastFrame=now+.05;
            if(online)
            {
                foreach(var seat in Guests)
                    if(room.CanSend(seat)) room.SendView(seat,ViewFor(GuestRole(seat),room.Actions(seat).Consumed));
                return;
            }
            foreach(var p in peers) if(p.Joined) p.Send(ViewFor(p.Role,0));
        }

        string ViewFor(Station role,int ack)
        {
            var view=CrewRules.View(shift,role);
            view.round=round;
            view.ack=ack;
            view.bodies=floor.state;
            view.messages=new[]{board[(int)role,0]??"",board[(int)role,1]??""};
            view.connected=full;
            view.paused=frozen || pausedPlate;
            view.sketch=sketch.ToArray();
            if(shift!=null && shift.Seconds-gestureStart<2.4 && CrewRules.Find(shift,gestureTicket)!=null)
            {
                view.gesture=gesture;
                view.gestureTicket=gestureTicket;
                view.gestureStart=gestureStart;
            }
            if(shift!=null && shift.Seconds-bellStart<1.65)
            {
                view.bell=bell;
                view.bellStart=bellStart;
            }
            view.message=notes[(int)role];
            view.status=aborted?"Unranked. A seat was absent for 60 seconds.":replies[(int)role];
            return "view "+JsonUtility.ToJson(view);
        }

        void ReadHost(string line)
        {
            if (line.StartsWith("view ",StringComparison.Ordinal))
            {
                var next=JsonUtility.FromJson<CrewFrame>(line.Substring(5));
                if (next.rail==null || next.rail.Length!=2 || next.bodies?.Length!=12 || next.messages?.Length!=2) throw new FormatException();
                for(int i=0;i<2;i++) if (next.rail[i]?.Number==0) next.rail[i]=null;
                int old=Seat?.Number??0;
                bool reset=frame==null || next.round!=frame.round;
                bool stop=reset || next.closed || next.paused || !next.connected;
                if (reset) { slot=0; markingWait=false; helpOpen=false; }
                if (stop) { lastDrive=-1; prediction.Clear(); }
                frame=next;
                if (Seat==null && frame.rail[1-slot]!=null) slot=1-slot;
                if (reset || old!=(Seat?.Number??0)) ResetStationInput();
                if (stop) { sound.Clear(); charging=false; }
            }
            else if (station==Station.Finish && line.StartsWith("fx ",StringComparison.Ordinal))
            {
                string[] parts=line.Split(' ');
                if (parts.Length==3 && Array.IndexOf(new[]{"FlipDue","Soft","Firm","Flipped","Released","Blocked","Crackle","Burnt","Bell","Urgent"},parts[2])>=0)
                {
                    sound.Signal(parts[2],parts[1]=="1"?1:0);
                    if(shiftCheck && parts[2]=="Released") releasedRound=frame.round;
                    if (crewCheck) Debug.Log("Crew kitchen cue "+parts[2]);
                }
            }
        }

        void CrewCue(int side,string id)
        {
            sound.Signal(id,side);
            if(online) { room.TellFinish(round,"fx "+side+" "+id); return; }
            foreach(var p in peers) if (p.Joined && p.Role==Station.Finish) p.Send("fx "+side+" "+id);
        }

        void UpdateCrew(double now,double dt)
        {
            SharedInput();
            if (lobby && room==null && Input.GetKeyDown(KeyCode.Escape)) { Application.Quit(); return; }
            if (crewCheck && now-checkStart>85) { Debug.LogError("Crew check timeout "+station); Application.Quit(1); return; }
            if (lobby) { LobbyInput(); return; }
            if (Key(KeyCode.Slash)) { ClearTransient(); helpOpen=!helpOpen; hideControls=false; }
            if (online) { UpdateOnline(now,dt); return; }
            if (problem!="" || !Host && server==null && Key(KeyCode.B))
            {
                if (Key(KeyCode.B)) EnterLobby();
                return;
            }
            if (Host)
            {
                HostNetwork(now);
                RunKitchen(now,dt);
                Broadcast(now);
            }
            else
            {
                if (server==null)
                {
                    if (!Modal && Input.GetKeyDown(KeyCode.Return) || crewCheck && now>heartbeat) ConnectSeat(now);
                    return;
                }
                if (!server.Pump(now,ReadHost))
                {
                    server.Dispose();
                    server=null;
                    sound.Clear();
                    heartbeat=now+1;
                    return;
                }
                if (now>=heartbeat) { server.Send("ping"); heartbeat=now+1; }
                if (Serving)
                {
                    GuestControls(now,dt);
                }
                if (station==Station.Finish && frame!=null && frame.connected && !frame.paused && !frame.closed) sound.Pump(null,null,frame.rail);
            }
            if (crewCheck) ExerciseCrew(now);
        }
    }
}
