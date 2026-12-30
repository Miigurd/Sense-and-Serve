using System;
using Kitchen.Cooking;
using static Kitchen.Cooking.Station;
using static Kitchen.Cooking.CrewRules;

static class CrewTests
{
    static int count;
    static void Check(bool ok,string reason)
    {
        if (!ok) throw new Exception(reason);
        count++;
    }

    static void Main()
    {
        for(int seed=0;seed<32;seed++)
        {
            var s=new ServiceShift(seed);
            var p=s[0];
            Check(p.Call(Prep)==null && p.Call(Finish)==null && p.Call(Cook)!=null,"private speech");
            Check(View(s,Prep).rail[0].Placement==null && View(s,Finish).rail[0].Placement!=null,"layout");
            Check(!Apply(s,Prep,1,"scoop",1) && !Apply(s,Finish,1,"bin",1) && !Apply(s,Cook,1,"bin",1),"seat boundary");
            Check(!Apply(s,Prep,2,"bin",0) && Apply(s,Prep,1,"bin",seed%2),"ticket");
            for (int j=1;j<4;j++) Check(Apply(s,Prep,1,"cut",25*j),"cut");
            Check(Apply(s,Prep,1,"fill",p.Target) && Apply(s,Prep,1,"egg",0),"portion");
            Check(Apply(s,Prep,1,"seal",0) && !Apply(s,Prep,1,"seal",1) && s.Admitted==2,"one seal");
            Check(!Apply(s,Prep,1,"heat",1) && !Apply(s,Finish,1,"flip",1),"stove ownership");
            p.HeatStep(Cook,0,1);
            p.HeatStep(Cook,0,1);
            Check(!Apply(s,Prep,1,"reopen",0) && Apply(s,Finish,1,"scoop",1),"overlap");
            s.Advance(6);
            Check(View(s,Cook).rail[0].Stage==null && View(s,Finish).rail[0].Browning>0,"visibility");
            p.Flip(Cook,0);
            s.Advance(8);
            Check(p.Release(Cook,0) && Apply(s,Finish,1,"take",0) && !Apply(s,Finish,1,"take",0),"handoff");
            Check(!Apply(s,Finish,1,"send",0) && Apply(s,Finish,1,"place",4),"raw send");
            Check(Apply(s,Finish,1,"confirm",0) && !Apply(s,Finish,1,"confirm",0),"confirmation");
            Check(Apply(s,Finish,1,"send",0) && !Apply(s,Finish,1,"send",0) && s.Served==1,"one sale");
            s.Advance(10);
            Check(!Apply(s,Prep,1,"bin",0) && s[0].Location==Tray.Bin,"stale input");
            s.Advance(300);
            Check(!Apply(s,Finish,2,"send",0) && View(s,Prep).earnings==View(s,Finish).earnings,"close");
        }
        Console.WriteLine("PASS "+count+" crew checks");
    }
}
