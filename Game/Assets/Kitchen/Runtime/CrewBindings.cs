using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kitchen.Cooking
{
    // Bind service controls only. Lobby text entry, practice and menu navigation
    // always use their own fixed keys.
    public sealed class CrewBindings
    {
        public static readonly KeyCode[] Actions={
            KeyCode.C,KeyCode.E,KeyCode.B,KeyCode.Q,KeyCode.M,KeyCode.T,KeyCode.Tab,
            KeyCode.W,KeyCode.A,KeyCode.S,KeyCode.V,KeyCode.D,
            KeyCode.G,KeyCode.F,KeyCode.Space,KeyCode.R,KeyCode.Home,KeyCode.P,
            KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Return,KeyCode.Backspace,
            KeyCode.Slash,KeyCode.H,KeyCode.F2,KeyCode.X,KeyCode.Delete,
            KeyCode.J,KeyCode.K,KeyCode.U,KeyCode.I,KeyCode.Y,KeyCode.N,
            KeyCode.Alpha3,KeyCode.Alpha4,KeyCode.Alpha5,KeyCode.Alpha6,
            KeyCode.Alpha7,KeyCode.Alpha8,KeyCode.Alpha9,KeyCode.Alpha0,KeyCode.L
        };
        public static readonly string[] Names={
            "Work / walk","Use / inspect","Pass","Ticket","Signals","Talk","Sketch",
            "Forward","Left / lower","Back","Right / raise","Right alternate",
            "Handle / reuse","Flip","Release","Repeat call","Recenter","Pause",
            "Select 1","Select 2","Check / send","Undo / remake","Help","Spoken help","Hide controls",
            "Discard","Discard saved","Left bell","Left urgent","Right bell","Right urgent",
            "Nod","Shake","Tapa / egg","Tocino","One","Two","Soft","Firm","Repeat?","Clear","Mark wait"
        };
        readonly Dictionary<KeyCode,KeyCode> keys=new Dictionary<KeyCode,KeyCode>();
        public bool toggleSignals,toggleSketch,toggleTalk,toggleScale,reducedMotion;
        readonly string Prefix;
        public CrewBindings(bool load=false,string profile="Morning.Controls.1.")
        {
            Prefix=profile;
            foreach(var key in Actions) keys[key]=key;
            if(!load) return;
            var used=new HashSet<KeyCode>();
            foreach(var key in Actions)
            {
                var value=(KeyCode)PlayerPrefs.GetInt(Prefix+key,(int)key);
                if(!Allowed(value) || !used.Add(value))
                {
                    foreach(var original in Actions) keys[original]=original;
                    break;
                }
                keys[key]=value;
            }
            int bits=PlayerPrefs.GetInt(Prefix+"mode");
            toggleSignals=(bits&1)!=0;
            toggleSketch=(bits&2)!=0;
            toggleTalk=(bits&4)!=0;
            toggleScale=(bits&8)!=0;
            reducedMotion=(bits&16)!=0;
        }
        public KeyCode this[KeyCode key] => keys.TryGetValue(key,out var bound)?bound:key;
        public static bool Allowed(KeyCode k) =>
            k>=KeyCode.A && k<=KeyCode.Z || k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9 ||
            k>=KeyCode.F1 && k<=KeyCode.F12 || k>=KeyCode.Keypad0 && k<=KeyCode.Keypad9 ||
            k==KeyCode.Space || k==KeyCode.Home || k==KeyCode.End || k==KeyCode.Insert ||
            k==KeyCode.Delete || k==KeyCode.Backspace || k==KeyCode.Return || k==KeyCode.Tab ||
            k==KeyCode.Slash || k==KeyCode.Comma || k==KeyCode.Period || k==KeyCode.Minus ||
            k==KeyCode.Equals || k==KeyCode.Mouse3 || k==KeyCode.Mouse4;
        public string Bind(int index,KeyCode value)
        {
            if(!Allowed(value)) return "Reserved key. Choose a letter, number, function key or side button.";
            for(int i=0;i<Actions.Length;i++)
                if(i!=index && this[Actions[i]]==value) return "Already used by "+Names[i]+". Choose another key.";
            keys[Actions[index]]=value;
            return "";
        }
        public void Save()
        {
            foreach(var pair in keys) PlayerPrefs.SetInt(Prefix+pair.Key,(int)pair.Value);
            PlayerPrefs.SetInt(Prefix+"mode",(toggleSignals?1:0)|(toggleSketch?2:0)|
                (toggleTalk?4:0)|(toggleScale?8:0)|(reducedMotion?16:0));
            PlayerPrefs.Save();
        }
        public string Name(KeyCode key)
        {
            var k=this[key];
            if(k==KeyCode.Slash) return "/";
            return k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9?((int)(k-KeyCode.Alpha0)).ToString():k.ToString();
        }
    }
}
