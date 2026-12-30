using System;
using System.IO;
using Kitchen.Cooking;
using static Kitchen.Cooking.Station;

static class ServiceTests
{
    static int checks;
    static void Check(bool ok,string why)
    {
        if (!ok) throw new Exception(why);
        checks++;
    }

    static int Dish(PlateSession p) => p.Call(Cook)[4]-'0';
    static void Prepare(PlateSession p)
    {
        p.Choose(Prep,(MainDish)(Dish(p)/4));
        for (int j=1;j<=3;j++) p.Slice(Prep,25*j);
        p.Measure(Prep,p.Target);
        Check(p.AddEgg(Prep),"ready");
    }

    static void Light(PlateSession p,int side)
    {
        Check(p.Seal(Prep,side),"seal");
        p.HeatStep(Cook,side,1);
        p.HeatStep(Cook,side,1);
    }

    static void Arrange(PlateSession p)
    {
        int dish=Dish(p);
        bool left=p.Layout(Finish).StartsWith("Rice");
        for (int j=0;j<1+(dish/2)%2;j++) p.Scoop(Finish,1);
        p.Place(Finish,Food.Rice,left?0:2);
        p.Place(Finish,Food.Main,1);
        p.Place(Finish,Food.Egg,left?2:0);
        Check(!p.Send(Finish) && p.Confirming,"confirm");
    }

    static void Perfect(ServiceShift s,PlateSession p,int late=0)
    {
        Prepare(p);
        Light(p,0);
        int t=p.Main==MainDish.Tapa?6:8;
        s.Advance(t+late);
        p.Flip(Cook,0);
        s.Advance(t+3*(Dish(p)%2)+late);
        Check(p.Release(Cook,0) && p.Take(Finish),"handoff");
        Arrange(p);
    }

    static void Main(string[] args)
    {
        for(int i=0;i<8;i++) Check(File.Exists(Path.Combine(args[0],"dish"+i+".wav")),"voice");
        var s=new ServiceShift(42);
        Check(s[0]!=null && s[1]==null && s.Seconds==0 && s.Remaining(s[0])==120,"open");
        s.Advance(29.999);
        Check(s[1]==null,"not early");
        s.Advance(.001);
        Check(s.Admitted==2 && s.Remaining(s[1])==120,"second");
        s.Advance(30);
        Check(s.Waiting(s[0])==100,"waiting grace");
        s.Advance(30);
        Check(s.Waiting(s[0])==50 && s.Waiting(s[1])==100,"independent wait");
        s.Advance(30);
        Check(s.Missed==1 && s[0]==null && s[1]!=null,"expire");
        s.Advance(9.999);
        Check(s.Admitted==2,"wait vacancy");
        s.Advance(.001);
        Check(s.Admitted==3 && s[0].Number==3,"refill");
        s.Advance(170);
        Check(s.Closed && s.Missed==4 && s.Average==0 && !s.Cleared && s[0]==null && s[1]==null,"no play");

        s=new ServiceShift(5);
        var a=s[0];
        Perfect(s,a,1);
        s.Advance(90-s.Seconds);
        Check(a.Send(Finish) && a.CookPoints==70 && a.Score==88 && a.Payment==125,"round half up");
        Check(!a.Send(Finish) && s.Earnings==125 && s.Paid==1,"one payout");
        s.Advance(10);
        a=s[0];
        Perfect(s,a);
        s.Advance(220-s.Seconds);
        Check(!a.Send(Finish) && a.Location==Tray.Expired && a.Rice==0 && !a.Confirming,"deadline wins");
        s.Advance(10);
        Check(s[0].Number==5 && s.Remaining(s[0])==70,"230 to 300");
        Check(s.Spare==a && !s.Reuse(Prep,s[0]) && s.Reuse(Finish,s[0]) && !s.Reuse(Finish,s[0]),"one spare");
        Check(s[0].Rice==0 && s[0].MainZone==-1 && s[0].Main==a.Main,"no plate inheritance");
        s.Advance(70);
        Check(s.Closed && s.Spare==null && s.Admitted==5 && s.Served+s.Missed==5,"close");

        s=new ServiceShift(3);
        a=s[0];
        Prepare(a);
        Light(a,1);
        var b=s[1];
        Check(b!=null && b.Call(Prep)==null && b.Call(Finish)==null,"early call");
        Prepare(b);
        Check(!b.Seal(Prep,1) && b.Location==Tray.Ready,"occupied");
        s.Advance(1);
        a.Release(Cook,1);
        Light(b,1);
        s.Advance(1);
        Check(!b.Release(Cook,1) && b.Power==Heat.Medium && s.Output(1)==a,"blocked");
        Check(a.Take(Finish) && b.Release(Cook,1) && !a.Return(Finish),"occupied return");
        Check(b.Take(Finish) && a.Return(Finish),"free return");
        s.Advance(118);
        Check(!s.DiscardSpare(Finish,false) && s.DiscardSpare(Finish,true),"confirmed discard");

        s=new ServiceShift(8);
        a=s[0];
        a.Choose(Prep,(MainDish)(1-Dish(a)/4));
        for(int i=0;i<3;i++) a.Slice(Prep,0);
        a.Measure(Prep,1);
        a.AddEgg(Prep);
        Light(a,1);
        s.Advance(.1);
        a.Release(Cook,1);
        a.Take(Finish);
        a.Place(Finish,Food.Main,0);
        a.Send(Finish);
        Check(a.Send(Finish) && a.Score<40 && a.Payment==0 && s.Paid==0,"refund");

        foreach (int hz in new[]{30,60,120})
        {
            s=new ServiceShift(101);
            a=s[0];
            Prepare(a);
            Light(a,0);
            b=s[1];
            Prepare(b);
            Light(b,1);
            int[] heard=new int[2];
            for(int i=0;i<300*hz;i++) s.Advance(1.0/hz,(side,id)=>heard[side]++);
            Check(s.Closed && s.Admitted==4 && s.Missed==4 && heard[0]==3 && heard[1]==3,"frame boundaries");
        }
        s=new ServiceShift(2);
        s.Advance(110);
        s.Advance(10);
        s.Advance(10);
        a=s[0];
        Perfect(s,a);
        s.Advance(230-s.Seconds);
        Check(a.Send(Finish),"submit at 230");
        int count=s.Admitted;
        s.Advance(70);
        Check(s.Admitted==count,"no admission at 240");

        s=new ServiceShift(22);
        while (s.Seconds<240)
        {
            a=s[0]??s[1];
            if (a==null) { s.Advance(1); continue; }
            Perfect(s,a);
            Check(a.Send(Finish) && a.Score==100 && a.Payment==140,"perfect");
        }
        if (s[0]!=null || s[1]!=null)
        {
            a=s[0]??s[1]; Perfect(s,a); a.Send(Finish);
        }
        s.Advance(300);
        Check(s.Cleared && s.Earnings==140*s.Paid && s.Best==100 && s.Average==100 && s.CookAccuracy==100,"full clear");
        Check(ServiceShift.MeetsGoal(4,380,5) && !ServiceShift.MeetsGoal(4,360,5) &&
            !ServiceShift.MeetsGoal(3,300,3) && ServiceShift.MeetsGoal(4,375,5),"goal bounds");
        Console.WriteLine("PASS "+checks+" service checks, "+s.Paid+" perfect plates, PHP "+s.Earnings);
    }
}
