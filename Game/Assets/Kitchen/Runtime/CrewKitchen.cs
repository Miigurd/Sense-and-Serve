using System;
using System.IO;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        readonly bool[] waiting=new bool[3];
        readonly double[] idle=new double[3], stretch=new double[3];
        readonly int[] longWaits=new int[3];
        int blocked,remakes;
        readonly string[,] board=new string[3,2];

        int gesture,gestureTicket,bell;
        double gestureStart,bellStart;

        void BeginCrew()
        {
            CancelTouch();
            round++;
            gesture=gestureTicket=bell=0;
            lastPoint=-1;
            floor.Reset();
            hideControls=helpOpen=false;
            frozen=aborted=false;
            inbox.Clear();
            Array.Clear(notes,0,3);
            Array.Clear(replies,0,3);
            Array.Clear(board,0,board.Length);
            Array.Clear(waiting,0,3);
            Array.Clear(idle,0,3);
            Array.Clear(stretch,0,3);
            Array.Clear(longWaits,0,3);
            sketch.Clear();
            blocked=remakes=0;
            StartService();
            Debug.Log("Crew shift started");
        }

        void Message(Station sender,int ticket,int value)
        {
            var p=CrewRules.Find(shift,ticket);
            if (p==null || value<0 || value>9 || sender!=Station.Finish && value>7) return;
            if (sender==Station.Prep)
            {
                if (value<7) sound.FromPrep(ticket,words[value]);
                return;
            }
            int to=(int)(sender==Station.Cook?Station.Finish:Station.Prep);
            int pos=shift[0]==p?0:1;
            string prefix="#"+ticket+" ";
            string old=board[to,pos]??"";
            if (!old.StartsWith(prefix,StringComparison.Ordinal) || old.Length>31) old=prefix;
            board[to,pos]=value==7?"":old+(value==8?"Yes":value==9?"No":labels3[value])+" ";
            notes[to]=(board[to,0]+"    "+board[to,1]).Trim();
        }

        void Command(Station role,string line)
        {
            string[] a=line.Split(' ');
            if (a.Length!=4 || !int.TryParse(a[0],out int cycle) || cycle!=round ||
                !int.TryParse(a[1],out int id) || !int.TryParse(a[3],out int n)) return;
            if (a[2]=="wait") { waiting[(int)role]=n==1; return; }
            if (a[2]=="move") { floor.LookMove(role,n); return; }
            if (a[2]=="focus")
            {
                if(n!=0 && n!=1) return;
                if(n==0 && role==Station.Finish)
                    for(int i=0;i<2;i++) shift[i]?.CancelSend(role);
                replies[(int)role]=floor.Focus(role,n==1)?"":"Stand on your striped mat.";
                return;
            }
            if (role==Station.Finish && a[2]=="draw")
            {
                if (n==-2) sketch.Clear();
                else if (n>=-1 && n<200*100 && sketch.Count<320) sketch.Add(n);
                return;
            }
            if (CrewRules.Find(shift,id)==null) return;
            if(role==Station.Finish && a[2]=="point" && n>=0 && n<4)
            {
                gesture=5+n;
                gestureTicket=id;
                gestureStart=shift.Seconds;
                return;
            }
            if(role==Station.Finish && a[2]=="note" && n>=0 && n<=9)
            {
                gesture=n==8?1:n==9?2:n==2?3:n==3?4:0;
                gestureTicket=id;
                gestureStart=shift.Seconds;
            }
            if (a[2]=="note") { Message(role,id,n); return; }
            if (role==Station.Finish && a[2]=="bell" && n>=0 && n<4)
            {
                if(bell!=0 && shift.Seconds-bellStart<.22) return;
                bell=n+1;
                bellStart=shift.Seconds;
                CrewCue(n/2,n%2==0?"Bell":"Urgent");
                return;
            }
            if(a[2]=="carry") { HandleFood(role,id,(Transfer)n); return; }
            if(a[2]=="bin" || a[2]=="seal" || a[2]=="reopen" || a[2]=="take" ||
               a[2]=="return" || a[2]=="discard") return;
            if(!floor.Working(role) && a[2]!="cancel") return;
            bool ok=CrewRules.Apply(shift,role,id,a[2],n);
            replies[(int)role]=ok?"":"Check ticket, tray and occupied slots.";
        }

        void HandleFood(Station role,int id,Transfer action)
        {
            int count=shift.Admitted;
            var p=CrewRules.Find(shift,id);
            bool ok=KitchenHands.Try(shift,floor,role,id,action);
            replies[(int)role]=ok?"":"Check your hands, ticket and distance.";
            if(!ok)
            {
                if(role==Station.Cook) sound.Feedback("blocked");
                return;
            }
            if(action==Transfer.Change || action==Transfer.Discard) remakes++;
            if(shift.Admitted>count) sound.ServiceCall(shift[1]);
            if(p.Location==Tray.Input)
            {
                int n=p.Side;
                sound.Signal("Knock",n);
                var ids=new System.Collections.Generic.List<string>(PanAudio.Label(id));
                ids.Add(n==0?"trayLeft":"trayRight");
                ids.Add(p.Main.ToString());
                sound.Feedback(ids.ToArray());
            }
            else if(p.Owner==(int)Station.Cook) sound.Feedback(p.Main.ToString());
            else if(role==Station.Cook) sound.Feedback("empty");
        }

        void RunKitchen(double now,double dt)
        {
            if (full && Key(KeyCode.Return))
            {
                if (shift==null || shift.Closed) { BeginCrew(); dt=0; }
                else if (frozen)
                {
                    frozen=pausedPlate=false;
                    sound.Clear();
                    sound.ServiceCall(plate);
                    sound.ServiceCall(shift[1-slot]);
                    dt=0;
                }
            }
            if (shift==null || shift.Closed || frozen || !full)
            {
                inbox.Clear();
                sound.Pump(null);
                return;
            }
            if (Key(KeyCode.P)) { PausePlate(); dt=0; }
            if (pausedPlate) { floor.Stop(); inbox.Clear(); sound.Pump(null); return; }
            HostWalk();
            floor.Advance(dt);
            int before=shift.Admitted, missed=shift.Missed;
            waiting[(int)Station.Cook]=Held(KeyCode.L);
            for(int i=0;i<3;i++)
            {
                if (!waiting[i]) { stretch[i]=0; continue; }
                double elapsed=Math.Min(300-shift.Seconds,dt);
                idle[i]+=elapsed;
                if (stretch[i]<=15 && stretch[i]+elapsed>15) longWaits[i]++;
                stretch[i]+=elapsed;
            }
            shift.Advance(dt,CrewCue);
            for (int i=0;i<2;i++)
            {
                if (shift[i]!=null) continue;
                for (int j=0;j<3;j++)
                {
                    board[j,i]="";
                    notes[j]=(board[j,0]+"    "+board[j,1]).Trim();
                }
            }
            if (shift.Closed)
            {
                sound.Clear();
                sound.Say("shiftEnd");
                SaveTrial();
                return;
            }
            bool expired=missed!=shift.Missed;
            bool replaced=plate!=shift[slot] || (plate==null && shift[1-slot]!=null);
            if (replaced) SelectTicket(shift[slot]!=null?slot:1-slot);
            if (expired)
            {
                sound.Say();
                sound.ServiceCall(plate);
                sound.ServiceCall(shift[1-slot]);
            }
            else for (int i=0;i<2;i++)
                if (shift[i]!=null && shift[i].Number>before) sound.ServiceCall(shift[i]);
            while (inbox.Count>0)
            {
                var action=inbox.Dequeue();
                Command(action.Key,action.Value);
            }
            if (plate!=shift[slot]) { SelectTicket(1-slot); replaced=true; }
            bool used=PointStove(dt);
            if (!used && !replaced && plate!=null && !helpOpen && !Modal)
            {
                if (TicketChange && shift[1-slot]!=null)
                {
                    SelectTicket(1-slot);
                    sound.Feedback(new System.Collections.Generic.List<string>(PanAudio.Label(plate.Number)).ToArray());
                }
                else if (Key(KeyCode.H)) sound.Feedback("crewHelp");
                else
                {
                    RelayKeys();
                    if(Key(KeyCode.G) || Key(KeyCode.B))
                    {
                        Transfer op=Key(KeyCode.B)?Give(floor.state,station):
                            KitchenHands.Use(new SeatPlate(plate,station),floor.state,station);
                        HandleFood(station,plate.Number,op);
                    }
                    else if(floor.Working(station))
                    {
                        int old=burner;
                        ServiceStove();
                        if(old!=burner) floor.Recenter(burner);
                    }
                    else if(Key(KeyCode.R)) sound.ServiceCall(plate);
                }
            }
            sound.Pump(shift.Burner(0)?.AudioPan,shift.Burner(1)?.AudioPan);
        }

        void SaveTrial()
        {
            if (crewCheck || shiftCheck) return;
            try
            {
                string path=Path.Combine(Application.persistentDataPath,"crew-trials.csv");
                if (!File.Exists(path)) File.WriteAllText(path,
                    "utc,shift,admitted,paid,missed,earnings,blocked,remakes,prep_wait,cook_wait,finish_wait,prep_long,cook_long,finish_long\n");
                File.AppendAllText(path,FormattableString.Invariant(
                    $"{DateTime.UtcNow:O},{round},{shift.Admitted},{shift.Paid},{shift.Missed},{shift.Earnings},{blocked},{remakes},{idle[0]:F1},{idle[1]:F1},{idle[2]:F1},{longWaits[0]},{longWaits[1]},{longWaits[2]}\n"));
            }
            catch (Exception e) { Debug.LogWarning("Trial log unavailable "+e.Message); }
        }
    }
}
