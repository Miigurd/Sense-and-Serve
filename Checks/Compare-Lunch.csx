// Run through Unity. Exercise the production clock with open and blocked queues.
using System.Linq;
using UnityEngine;
foreach(int day in new[]{1,2,3})
{
    int count=day==1?4:day==2?5:6;
    var plan=new RestaurantEvent{Day=day,Kind=day==1?RestaurantEventKind.Normal:RestaurantEventKind.Lunch};
    float shortest=180,earliest=180,latest=0;
    for(int seed=0;seed<1000;seed++)
    {
        var clock=new DinerRhythm(new System.Random(seed),plan);
        var slots=Enumerable.Range(0,clock.Slots).Select(i=>clock.Due(i)).ToArray();
        var lunch=slots.Where(t=>t>=35 && t<75).ToArray();
        if(lunch.Length!=count || slots.Last()>DinerRhythm.LastCall ||
            (day!=1 && slots.Any(t=>t>=75 && t<RestaurantEvent.Resume)))
            throw new System.Exception("Bad arrival window "+seed);
        earliest=Mathf.Min(earliest,lunch[0]); latest=Mathf.Max(latest,lunch[0]);
        for(int i=1;i<slots.Length;i++)shortest=Mathf.Min(shortest,slots[i]-slots[i-1]);
        foreach(float t in slots)
        {
            bool room=t<35 || t>=75 || t<=lunch[3];
            int slot=clock.Advance(t,room);
            if((slot>=0)!=room || clock.Pending>=0 || clock.Advance(t,true)!=-1)
                throw new System.Exception("Deferred or duplicate arrival "+seed);
        }
        if(clock.Lost!=count-4 || clock.Admitted!=slots.Length-clock.Lost ||
            clock.Advance(150,true)!=-1 || clock.Advance(179,true)!=-1)
            throw new System.Exception("Bad cutoff or capacity "+seed);
    }
    if(shortest<3.999f || latest-earliest<2)throw new System.Exception("Missing spacing or jitter");
    Debug.Log($"[Lunch] PASS 1000 day {day} schedules, {count} rush slots, shortest gap {shortest:F2}, first {earliest:F2}-{latest:F2}");
}
return "Lunch schedules passed";
