using System;
using System.IO;
using Kitchen.Cooking;
using static Kitchen.Cooking.Station;

static class PlateTests
{
    static int checks;
    static void Require(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        checks++;
    }

    static void Load(PlateSession p, MainDish dish,int pan, int error=0)
    {
        Require(p.Choose(Prep,dish) && !p.Seal(Prep,pan), "choose");
        for (int i=1;i<=3;i++)
        {
            Require(!p.Slice(Cook,i*25) && !p.Slice(Finish,i*25), "private cuts");
            Require(p.Slice(Prep,i*25+error),"guide");
        }
        Require(!p.Measure(Finish,p.Target) && p.Measure(Prep,p.Target+error),"measure");
        Require(!p.Seal(Prep,pan) && p.AddEgg(Prep),"egg");
        Require(!p.Seal(Cook,pan) && !p.Seal(Finish,pan) && p.Seal(Prep,pan),"prep seal");
        Require(!p.Seal(Prep,1-pan) && p.Side==pan && !p.Take(Finish),"single raw tray");
    }

    static void CookBatch(PlateSession p, int pan, bool firm)
    {
        Require(!p.HeatStep(Prep,pan,1) && !p.HeatStep(Finish,pan,1) && !p.HeatStep(Cook,1-pan,1),"owner and side");
        Require(p.HeatStep(Cook,pan,1) && p.HeatStep(Cook,pan,1),"medium");
        Require(!p.Remake(Prep) && !p.Release(Cook,pan) && !p.Take(Finish),"locked");
        int t = p.Main==MainDish.Tapa?6:8;
        string heard="";
        Action<int,string> cue=(i,s)=>heard+=i+s;
        for (int j=0;j<t*60;j++) p.Advance(1.0/60,cue);
        Require(heard==pan+"FlipDue" && p.StageLabel(Cook)==null,"private cues");
        Require(!p.Flip(Prep,pan) && !p.Flip(Finish,pan) && !p.Flip(Cook,1-pan) && p.Flip(Cook,pan) && !p.Flip(Cook,pan),"one flip");
        p.Advance(t+(firm?3:0),cue);
        Require(heard==pan+"FlipDue"+pan+"Soft"+(firm?pan+"Firm":""),"bells");
        Require(!p.Release(Prep,pan) && !p.Release(Finish,pan) && p.Release(Cook,pan) && !p.Release(Cook,pan),"one release");
        Require(!p.Remake(Prep) && !p.Take(Prep) && !p.Take(Cook) && p.Take(Finish) && !p.Take(Finish),"one holder");
    }

    static void Main(string[] args)
    {
        for (int i=0;i<8;i++)
        foreach (bool left in new[]{true,false})
        {
            var p=new PlateSession(i,left);
            Require(p.Call(Prep)==null && p.Call(Finish)==null && p.Call(Cook)=="meal"+i &&
                File.Exists(Path.Combine(args[0],p.Call(Cook)+".wav")), "headset");
            Require(p.Layout(Prep)==null && p.Layout(Cook)==null && p.Layout(Finish)!=null && p.Reveal==null,"placement only");
            Require(!p.Send(Finish) && !p.Place(Finish,Food.Main,1),"no raw");
            int pan=left?0:1;
            Load(p,(MainDish)(i/4),pan);
            Require(!p.Scoop(Prep,1) && !p.Scoop(Cook,1) && p.Scoop(Finish,1),"scoops");
            if ((i&2)!=0) Require(p.Scoop(Finish,1),"double");
            Require(p.Place(Finish,Food.Rice,left?0:2),"early rice");
            CookBatch(p,pan,(i&1)!=0);
            Require(!p.Send(Finish) && !p.Place(Prep,Food.Main,1) && !p.Place(Cook,Food.Egg,0),"finish only");
            Require(p.Place(Finish,Food.Main,1) && p.Place(Finish,Food.Egg,left?2:0),"place");
            Require(!p.Send(Prep) && !p.Send(Cook) && !p.Send(Finish) && p.Confirming && p.Send(Finish),"confirm");
            Require(p.Score==100 && p.Payment==140 && !p.Send(Finish) && !p.Return(Finish) && !p.Scoop(Finish,-1),"perfect final");
        }
        var q=new PlateSession(7,true);
        Load(q,MainDish.Tapa,0);
        Require(q.Main==MainDish.Tapa && q.Remake(Prep),"reopen wrong input");
        Load(q,MainDish.Tapa,1);
        CookBatch(q,1,true);
        Require(q.Place(Finish,Food.Main,1) && !q.Send(Finish) && q.Return(Finish) && !q.Confirming && q.MainZone==-1,"return");
        Require(!q.Remake(Finish) && !q.Remake(Cook,true) && q.Remake(Finish,true),"discard confirmation");
        Load(q,MainDish.Tocino,0);
        CookBatch(q,0,true);
        Require(q.Place(Finish,Food.Main,1) && !q.Send(Finish) && q.Send(Finish) &&
            q.CookPoints==50 && q.LayoutPoints==20 && q.OrderPoints==60 && q.Score==60 && q.Payment==110,"missing sides");
        var wrong=new PlateSession(7,false);
        Load(wrong,MainDish.Tapa,1,10);
        CookBatch(wrong,1,true);
        wrong.Place(Finish,Food.Main,0);
        wrong.Place(Finish,Food.Egg,2);
        wrong.Send(Finish);
        Require(wrong.Send(Finish) && wrong.CookPoints==100 && wrong.PrepPoints==65 &&
            wrong.OrderPoints==0 && wrong.LayoutPoints==0,"wrong main preserved and judged separately");
        Console.WriteLine($"PASS {checks} plate checks, 8 calls x 2 layouts, raw and cooked corrections");
    }
}
