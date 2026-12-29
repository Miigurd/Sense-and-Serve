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
        var hashes = new HashSet<string>();
        foreach(string name in new[]{"FlipDue","Soft","Firm","Crackle","Burnt","Flipped","Released","Sizzle"})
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
