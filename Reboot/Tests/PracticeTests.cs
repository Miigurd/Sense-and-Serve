using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Kitchen.Cooking;

static class PracticeTests
{
    static int checks;
    static void Check(bool pass, string reason)
    {
        if (!pass) throw new Exception(reason);
        checks++;
    }

    static void Main(string[] args)
    {
        var files = new HashSet<string>(Directory.GetFiles(args[0], "*.wav").Select(Path.GetFileNameWithoutExtension));
        var calls = new HashSet<string>();
        var scores = new HashSet<int>();
        for (int i=0; i<=100; i++)
        {
            var s = new PracticeSession(i);
            s.Start(false);
            string call = s.Call;
            calls.Add(call);
            Check(files.Contains(call) && s.Pan.Power == Heat.Off, "missing order or hot start");
            Check(s.Flip()=="cold" && !s.Release(), "cold input");
            Check(s.ChangeHeat(-1)=="Off" && s.ChangeHeat(1)=="Low", "heat bounds");
            Check(s.ChangeHeat(1)=="Medium", "medium");
            double penalty = (100-i)/20.0;
            s.Advance(s.Pan.FlipTarget + penalty);
            Check(s.Flip()=="flipped" && s.Flip()=="again", "flip");
            s.TogglePause();
            decimal units = s.Pan.Units;
            s.Advance(200);
            Check(!s.Release() && s.ChangeHeat(1)==null && units==s.Pan.Units, "pause");
            s.TogglePause();
            Check(s.Replay()==call && s.Replays==1 && units==s.Pan.Units, "replay");
            s.Advance(s.Pan.ReleaseTarget-s.Pan.FlipTarget);
            Check(s.Release() && !s.Release() && s.Mode==ScreenMode.Results, "submit once");
            Check(s.Points==i && s.Summary().All(files.Contains), "score speech " + i);
            scores.Add(s.Points);
            Check(s.FlipPass==(penalty<=2) && s.ReleasePass==(penalty<=2), "pass boundaries");
            s.Start(true);
            Check(s.Call==call && s.Replays==0 && s.Pan.Units==0 && !s.Pan.FlipAt.HasValue, "retry");
            s.Home();
            Check(s.Mode==ScreenMode.Menu && s.Pan==null, "home");
        }
        Check(calls.Count==4 && scores.Count==101, "coverage");
        foreach (int hz in new[]{30,60,120,137})
        {
            var s = new PracticeSession(1);
            s.Start(false);
            s.ChangeHeat(1);
            s.ChangeHeat(1);
            for(int j=0;j<hz*25;j++) s.Advance(1.0/hz);
            Check(s.Pan.Units==25 && s.Pan.Events.Count==5, "frame carry");
            s.Release();
            Check(s.Points==0 && s.Summary().Contains("missed"), "missed flip");
        }
        var team = new PracticeSession(7);
        team.Start(false);
        Check(team.Warn(true)==null && team.Warnings==0, "solo ignores partner keys");
        team.Home();
        team.TogglePartner();
        team.Start(false);
        Check(team.ChangeHeat(1)=="Low" && team.ChangeHeat(1)=="Medium", "two heat increases");
        team.Advance(1);
        Check(team.Warn(false)=="Crackle" && team.FirstWarning==1, "early voluntary signal");
        team.TogglePause();
        Check(team.Warn(true)==null && team.Warnings==1, "no paused warnings");
        team.TogglePause();
        team.Advance(25);
        Check(team.Pan.Doneness==Stage.Burnt && team.Warnings==1, "no forced warnings");
        Check(team.Pan.Events.Where(e=>PracticeSession.IsAutomatic(e.Id)).Select(e=>e.Id)
            .SequenceEqual(new[]{Cue.FlipDue,Cue.Soft,Cue.Firm}), "only neutral milestones automatic");
        Check(team.Inspect().SequenceEqual(new[]{"Medium","unflipped"}), "no spoken doneness");
        Check(team.Warn(true)=="Burnt" && team.LastWarning==26 && team.Warnings==2, "late voluntary signal");
        Check(team.Release() && team.Warn(true)==null, "no post-release warnings");
        team.Start(true);
        Check(team.Warnings==0 && team.Partner && team.FirstWarning==null, "reset signals only");
        foreach (string id in new[]{"pair","pairHelp","left","right","Tapa","Tocino","empty","flagged"})
            Check(files.Contains(id),id);
        foreach (string id in new[]{"Knock","FlipDue","Soft","Firm","Crackle","Burnt","Bell","Urgent","Flipped","Released"})
        {
            var left = StoveSounds.Make(id);
            var right = StoveSounds.Make(id,true);
            Check(right.Length > left.Length && right.Max(x=>Math.Abs(x)) < 1, "right cue length and peak");
            Check(right.Skip(5100).Take(500).Max(x=>Math.Abs(x))>.3, "second knock");
            Check(!left.Take(3000).SequenceEqual(right.Take(3000)), "distinct mono knock");
        }
        var combinations = new HashSet<string>();
        foreach (int hz in new[]{30,60,120})
        for (int seed=0; seed<64; seed++)
        {
            var pair = new TwoPanSession(seed);
            pair.Start(false,true);
            string combo = pair[0].Call+pair[1].Call;
            combinations.Add(combo);
            Check(pair.Focus==0 && pair[1].Partner && !pair.MarkWrong(), "pair start");
            pair.Act("up"); pair.Act("up");
            pair.Select(1);
            Check(pair.Act("flip")=="cold" && pair[0].ColdAttempts==0, "isolated inputs");
            pair.Select(0);
            Check(pair.MarkWrong() && !pair.MarkWrong() && pair.LastSide==1, "flag once after switch");
            pair.Select(1);
            pair.Act("up");
            for(int j=0;j<hz*2;j++) pair.Advance(1.0/hz);
            pair.TogglePause();
            pair.Advance(20);
            Check(pair.Act("up")==null && pair[0].Pan.Units==2 && pair[1].Pan.Units==1, "independent heat and pause");
            pair.TogglePause();
            pair.Act("up");
            pair.Advance(4);
            var cues = new List<string>();
            Action<int,string> emit = (side,id)=>cues.Add(side+id);
            pair.Dispatch(emit);
            Check(pair.Inspect().SequenceEqual(new[]{"right",pair[1].Pan.Main.ToString(),"Medium","unflipped"}), "inspection");
            pair.Select(0);
            pair.Advance(pair.Selected.Pan.FlipTarget-6);
            pair.Act("flip");
            pair.Advance(pair.Selected.Pan.ReleaseTarget-pair.Selected.Pan.FlipTarget);
            pair.Act("serve");
            Check(pair.Mode==ScreenMode.Live && pair.Selected.Points==100 && pair.Act("up")=="empty", "first served");
            Check(pair.Inspect().SequenceEqual(new[]{"left","empty"}), "empty inspection");
            decimal before = pair[1].Pan.Units;
            pair.TogglePause(); pair.TogglePause();
            pair.Advance(10);
            Check(pair[1].Pan.Units==before+10 && pair[0].Mode==ScreenMode.Results, "remaining pan keeps cooking");
            pair.Select(1);
            pair.Act("serve");
            pair.Dispatch(emit); pair.Dispatch(emit);
            Check(pair.Mode==ScreenMode.Results && pair.Results().Last()=="retry", "combined results");
            Check(cues.Count(x=>x=="0FlipDue")==1 && cues.Count(x=>x=="1FlipDue")==1 &&
                cues.Count(x=>x.EndsWith("Released"))==2 && !cues.Any(x=>x.EndsWith("Burnt")), "event delivery");
            pair.Start(true,true);
            Check(combo==pair[0].Call+pair[1].Call && pair.WrongCount==0 && pair[1].Pan.Units==0, "retry pair");
            pair.Home();
            pair.Start(false,false);
            Check(pair[0].Warn(true)==null && pair[1].Warn(false)==null, "no solo signals");
        }
        Check(combinations.Count==16,"all pair combinations");
        var hashes = new HashSet<string>();
        foreach(string name in new[]{"FlipDue","Soft","Firm","Crackle","Burnt","Bell","Urgent","Flipped","Released","Sizzle"})
        {
            var pcm = StoveSounds.Make(name);
            Check(pcm.Max(x=>Math.Abs(x))<1 && pcm.Average(x=>x*x)>.0001, "level "+name);
            Check(pcm.SequenceEqual(StoveSounds.Make(name)), "repeatability");
            Check(hashes.Add(string.Join(",",pcm.Skip(4700).Take(12))), "distinct waveform");
        }
        foreach(var path in Directory.GetFiles(args[0],"*.wav"))
        {
            var bytes = File.ReadAllBytes(path);
            Check(bytes.Length>2048 && BitConverter.ToInt16(bytes,22)==1 &&
                  BitConverter.ToInt16(bytes,34)==16 && bytes.Skip(512).Any(b=>b>5), path);
        }
        Console.WriteLine($"PASS {checks} practice checks, {calls.Count} calls, {scores.Count} scores, {files.Count} phrases");
    }
}
