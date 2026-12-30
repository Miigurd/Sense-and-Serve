using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        void DrawCrew()
        {
            if (lobby) return;
            Text(54,19,"BREAKFAST    /    "+station.ToString().ToUpperInvariant(),20,mint,true);
            Text(908,20,online?"ESC   Leave":"ESC   Exit",16,dim);
            if (problem!="") { Text(55,211,problem+"    B   Setup",20,gold); return; }
            if(recovering)
            {
                int left=Mathf.Max(0,Mathf.CeilToInt((float)(recoveryUntil-Time.unscaledTimeAsDouble)));
                Text(55,172,Host?"Shift on hold":"Reconnecting crew",40,cream,true);
                Text(55,263,"Waiting for all three stations    /    "+left+" s",25,gold);
                Text(55,327,"Keep this window open. Your station will resume automatically.",20,mint);
                Text(55,411,Host?"ESC    End this room":"ESC    Leave this shift",18,dim);
                return;
            }
            bool ended=Host?shift!=null && shift.Closed:frame!=null && frame.closed;
            if (ended)
            {
                var f=Host ? CrewRules.View(shift,station) : frame;
                Text(55,101,f.cleared?"Shift cleared":"Shift complete",45,cream,true);
                Text(55,190,$"PHP {f.earnings}       {f.paid} paid       {f.missed} missed       {f.average:0.0} average",26,mint,true);
                Text(55,266,f.served>0?$"Best #{f.bestId}    {f.best} points     /     Prep {f.prep:0.#}     Cook {f.cook:0.#}     Finish {f.finish:0.#}":"No plates sent",21,dim);
                Text(55,343,f.advice,24,gold);
                Text(55,435,"Rotate seats together before the next round.",23,cream,true);
                Text(55,510,Host?"ENTER    Start next shift when everyone is ready":"Cook starts the next shift.",21,mint);
                return;
            }
            if (!Host && !online && server==null)
            {
                Text(55,185,"Connection lost",41,cream,true);
                Text(55,275,"Enter to retry. B to change seat, address or code.",22,gold);
                return;
            }
            if (online && (Host?pausedPlate:frame==null || frame.paused))
            {
                Text(55,220,Host?"Paused. Press P to resume.":"Waiting for Cook to resume.",28,mint);
                return;
            }
            if (Host ? !full || shift==null || frozen || pausedPlate :
                frame==null || !frame.connected || frame.paused || frame.round==0 || !string.IsNullOrEmpty(frame.status) && frame.status.StartsWith("Unranked"))
            {
                Text(55,124,"Breakfast crew",44,cream,true);
                if (Host)
                {
                    Text(55,219,"Prep   "+(Present(Station.Prep)?"Ready":"Waiting")+"       Finish   "+(Present(Station.Finish)?"Ready":"Waiting"),25,mint);
                    Text(55,303,full ? pausedPlate && !frozen?"P   Resume":"ENTER   Start or resume service" :
                        frozen?"Disconnected. Shift held for up to 60 seconds.":"Waiting for both seats on "+address,21,gold);
                    Text(55,357,address+"     Room code   "+roomCode,20,dim);
                    if (aborted) Text(55,388,"Previous shift ended unranked.",20,dim);
                }
                else Text(55,244,frame==null?"Joining "+address:frame.paused?"Paused. Waiting for the crew.":
                    !string.IsNullOrEmpty(frame.status)?frame.status:"Waiting for Cook to start.",23,gold);
                return;
            }
            if (!Host && Input.GetKey(KeyCode.Tab)) DrawPad();
        }
    }
}
