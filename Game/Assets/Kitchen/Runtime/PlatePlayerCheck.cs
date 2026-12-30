using System;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        void PlateInput(KeyCode key, double elapsed=0, float x=0)
        {
            checkKey = key;
            checkPointer = new Vector2(x,300);
            UpdatePlate(elapsed);
            checkKey = KeyCode.None;
        }

        System.Collections.IEnumerator CheckPlate()
        {
            pair.Home();
            StartPlate();
            PlateInput(KeyCode.None);
            yield return new WaitForSecondsRealtime(.15f);
            var sources = GetComponents<AudioSource>();
            if (!Array.Exists(sources,s=>s.isPlaying && s.clip.name=="plateIntro"))
                throw new InvalidOperationException("Opening instructions delayed");
            double deadline=Time.realtimeSinceStartupAsDouble+16;
            while (Time.realtimeSinceStartupAsDouble<deadline && !Array.Exists(sources,s=>s.isPlaying && s.clip.name=="meal7"))
            {
                PlateInput(KeyCode.None);
                yield return null;
            }
            if (!Array.Exists(sources,s=>s.isPlaying && s.clip.name=="meal7"))
                throw new InvalidOperationException("Missing private ticket");
            PlateInput(KeyCode.F1);
            yield return null;
            if (Array.Exists(sources,s=>s.isPlaying)) throw new InvalidOperationException("Prep heard speech");
            PlateInput(KeyCode.Alpha2);
            yield return null;
            for (int i=1; i<=3; i++) PlateInput(KeyCode.Mouse0,0,100+220*i);
            PlateInput(KeyCode.E,2.5);
            yield return null;
            PlateInput(KeyCode.None);
            PlateInput(KeyCode.E);
            PlateInput(KeyCode.Alpha2);
            if (plate.Location!=Tray.Input || plate.Side!=1) throw new InvalidOperationException("Input failed");
            PlateInput(KeyCode.F2);
            yield return null;
            PlateInput(KeyCode.V);
            PlateInput(KeyCode.V);
            PlateInput(KeyCode.F3,2);
            PlateInput(KeyCode.V);
            PlateInput(KeyCode.V);
            PlateInput(KeyCode.Mouse0,0,352);
            yield return null;
            PlateInput(KeyCode.P);
            PlateInput(KeyCode.None,20);
            PlateInput(KeyCode.P);
            PlateInput(KeyCode.F2,3);
            PlateInput(KeyCode.F,3);
            PlateInput(KeyCode.Space,11);
            if (plate.Location!=Tray.Output) throw new InvalidOperationException("Output failed");
            PlateInput(KeyCode.F3);
            PlateInput(KeyCode.E);
            PlateInput(KeyCode.Mouse0,0,540);
            PlateInput(KeyCode.Alpha3);
            PlateInput(KeyCode.Mouse0,0,728);
            yield return null;
            PlateInput(KeyCode.Return);
            PlateInput(KeyCode.Backspace);
            if (plate.Confirming || plate.Done) throw new InvalidOperationException("Confirmation failed");
            PlateInput(KeyCode.Return);
            PlateInput(KeyCode.Return);
            yield return null;
            if (!plate.Done || plate.Score!=100 || plate.Payment!=140)
                throw new InvalidOperationException("Plate result "+plate.Location+" "+plate.Score);
            PlateInput(KeyCode.N);
            if (plate.Location!=Tray.Bin || plate.Payment!=0 || plate.Rice!=0) throw new InvalidOperationException("Plate reset");
            PlateInput(KeyCode.Escape);
            Debug.Log("PASS complete plate player");
        }
    }
}
