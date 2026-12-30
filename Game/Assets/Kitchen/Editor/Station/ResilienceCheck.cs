using System;
using System.Reflection;
using Kitchen.Cooking;
using Kitchen.Network;

namespace Kitchen.Editor
{
    public static class ResilienceCheck
    {
        static void Require(bool valid)
        {
            if(!valid) throw new InvalidOperationException("Recovery invariant");
        }

        public static string Run()
        {
            // Exercise both arrival orders on the same tick, including a repeated grab.
            foreach(var first in new[]{Station.Prep,Station.Finish})
            {
                var second=first==Station.Prep?Station.Finish:Station.Prep;
                var s=new ServiceShift(42);
                var floor=new KitchenFloor();
                floor.state[0]=-.8f;
                floor.state[8]=-.16f;
                floor.state[1]=floor.state[9]=-.8f;
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                typeof(PlateSession).GetMethod("MoveTo",flags).Invoke(s[0],new object[]{Tray.Packed,-1,0});
                bool Grab(Station role)=>KitchenHands.Try(s,floor,role,1,Transfer.Collect);
                Require(Grab(first) && !Grab(second) && !Grab(first) && s[0].Owner==(int)first && s[0].Bay==-1);

                var cook=new OnlineRoom(LobbySeat.Cook,"12345678");
                var seat=first==Station.Prep?LobbySeat.Prep:LobbySeat.Finish;
                var guest=new OnlineRoom(seat,cook.Code);
                var stranger=new OnlineRoom(seat,cook.Code);
                var type=typeof(OnlineRoom);
                int Join(OnlineRoom person)
                {
                    var token=type.GetMethod("Credential",flags).Invoke(person,null);
                    return (int)type.GetMethod("Admit",flags).Invoke(cook,new object[]{token,true});
                }
                Require(Join(guest)==(int)seat);
                guest.Leave().GetAwaiter().GetResult();
                stranger.Leave().GetAwaiter().GetResult();
                Require(Join(guest.Retry())<0);
                type.GetProperty("InService").SetValue(cook,true);
                Require(Join(stranger)<0 && Join(stranger.Retry())<0 && Join(guest.Retry())==(int)seat);
            }
            return "PASS reserved seats, rejected replacement and stale joins, both simultaneous grab orders";
        }
    }
}
