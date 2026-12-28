// Run in Unity Editor script evaluation. Uses the production clock, no scene edits.
using System.Linq;
using System.Collections.Generic;
int checks=0;
void Check(bool ok,string label){
    if(!ok)throw new System.Exception(label);
    checks++;
}
var waves=new float[]{8,28,48,60,72,98,118,130,142};
var steady=new float[]{8,24.75f,41.5f,58.25f,75,91.75f,108.5f,125.25f,142};
string report="";
foreach(bool even in new[]{true,false})
foreach(bool hold in new[]{false,true})
foreach(bool pressure in new[]{false,true})
{
    var day=new DinerRhythm(even,hold);
    var times=new List<float>();
    var slots=new List<int>();
    for(int i=0;i<=1800;i++){
        float t=i/10f;
        if(!day.NeedsCheck(t))continue;
        bool blocked=pressure && ((t>=59 && t<64)||(t>=117 && t<132)||(t>=142 && t<149.8f));
        int slot=day.Advance(t,!blocked);
        if(slot>=0){
            Check(!blocked && t<150 && (slots.Count==0 || slot>slots.Last()),"capacity, closing and slot order");
            slots.Add(slot);
            times.Add(t);
        }
        Check(day.Admitted+day.Lost+(day.Pending>=0?1:0)==day.Attempts,"single pending guest");
    }
    Check(day.Attempts==9 && day.Pending<0 && day.Lost+day.Admitted==9,"guest accounting");
    if(!pressure){
        var expected=even?steady:waves;
        Check(times.Count==9 && times.Select((t,i)=>t>=expected[i] && t-expected[i]<.101f).All(x=>x),"clock");
    }
    if(pressure && !even){
        Check(day.Admitted==(hold?8:5) && day.Recovered==(hold?3:0),"bounded recovery");
        Check(System.Math.Abs(day.BlockedSeconds-(4f+14f+7.8f))<.02f,"blocked time");
    }
    report+=$"steady={even} defer={hold} blocked={pressure} in={day.Admitted} lost={day.Lost} wait={day.BlockedSeconds:F1} times={string.Join(",",times)}\n";
}
var edge=new DinerRhythm(false,true);
for(int i=0;i<8;i++)edge.Advance(waves[i],true);
Check(edge.Advance(142,false)==-1 && edge.Pending==8,"final held");
Check(edge.Advance(150,true)==-1 && edge.Pending<0 && edge.Lost==1,"exact cutoff");
Check(edge.Advance(170,true)==-1 && edge.Lost==1,"no replay");
var full=new DinerRhythm(false,true);
for(int i=0;i<=180;i++)full.Advance(i,false);
Check(full.Blocked==9 && full.Lost==9 && full.Admitted==0 && full.Pending<0,"no backlog");
var overlap=new DinerRhythm(false,true);
overlap.Advance(8,false);
Check(overlap.Advance(28,true)==0 && overlap.Lost==1 && overlap.Pending<0,"oldest first");
return $"PASS {checks} assertions\n"+report;
