using System;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        void ServiceInput(KeyCode key, double dt=0, float x=0)
        {
            checkKey=key;
            checkPointer=new Vector2(x,300);
            UpdateService(dt);
            checkKey=KeyCode.None;
        }

        System.Collections.IEnumerator CheckService()
        {
            StartService();
            ServiceInput(KeyCode.None);
            yield return new WaitForSecondsRealtime(.15f);
            if (!Array.Exists(GetComponents<AudioSource>(),s=>s.isPlaying && s.clip.name=="ticket"))
                throw new InvalidOperationException("Service call missing");
            double limit=Time.realtimeSinceStartupAsDouble+8;
            var sources=GetComponents<AudioSource>();
            while (!Array.Exists(sources,s=>s.isPlaying && s.clip.name==plate.Call(Station.Cook)))
            {
                if (Time.realtimeSinceStartupAsDouble>limit) throw new InvalidOperationException("Private order missing");
                ServiceInput(KeyCode.None);
                yield return null;
            }
            ServiceInput(KeyCode.F1);
            if (Array.Exists(sources,s=>s.isPlaying)) throw new InvalidOperationException("Private audio leak");
            ServiceInput(KeyCode.Alpha1);
            for (int i=1;i<=3;i++) ServiceInput(KeyCode.Mouse0,0,100+220*i);
            ServiceInput(KeyCode.E,100.0/48);
            ServiceInput(KeyCode.None);
            ServiceInput(KeyCode.E);
            ServiceInput(KeyCode.Alpha1);
            if (shift.Admitted!=2) throw new InvalidOperationException("Early second call");
            ServiceInput(KeyCode.Q);
            ServiceInput(KeyCode.F2);
            ServiceInput(KeyCode.Alpha1);
            ServiceInput(KeyCode.V);
            ServiceInput(KeyCode.V);
            ServiceInput(KeyCode.F,6);
            ServiceInput(KeyCode.Space,6);
            ServiceInput(KeyCode.F3);
            ServiceInput(KeyCode.Q);
            ServiceInput(KeyCode.E);
            ServiceInput(KeyCode.Mouse0,0,540);
            ServiceInput(KeyCode.Alpha3);
            ServiceInput(KeyCode.Mouse0,0,728);
            ServiceInput(KeyCode.V);
            ServiceInput(KeyCode.Mouse0,0,352);
            ServiceInput(KeyCode.Return);
            ServiceInput(KeyCode.Return);
            if (shift.Paid!=1 || plate.Number!=2) throw new InvalidOperationException("Service settlement");
            yield return null;
            ServiceInput(KeyCode.P);
            ServiceInput(KeyCode.None,300);
            if (shift.Closed) throw new InvalidOperationException("Pause failed");
            ServiceInput(KeyCode.P);
            ServiceInput(KeyCode.None,10);
            if (shift.Admitted!=3) throw new InvalidOperationException("Replacement failed");
            ServiceInput(KeyCode.None,300);
            yield return null;
            if (!shift.Closed || shift.Missed!=shift.Admitted-1) throw new InvalidOperationException("Shift close");
            ServiceInput(KeyCode.N);
            yield return null;
            if (shift.Admitted!=1 || shift.Seconds!=0 || shift.Earnings!=0 || plate.Location!=Tray.Bin ||
                shift[1]!=null || shift.Spare!=null || shift.Remaining(plate)!=120)
                throw new InvalidOperationException("Shift reset");
            ServiceInput(KeyCode.None);
            yield return new WaitForSecondsRealtime(.1f);
            if (!Array.Exists(sources,s=>s.isPlaying && s.clip.name=="ticket") ||
                Array.Exists(sources,s=>s.isPlaying && s.clip.name!="ticket"))
                throw new InvalidOperationException("Stale audio on restart");
            ServiceInput(KeyCode.Escape);
            Debug.Log("PASS full service player");
        }
    }
}
