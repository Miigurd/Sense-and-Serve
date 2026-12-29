using System;
using System.IO;
using System.Globalization;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed class BlindPractice : MonoBehaviour
    {
        readonly PracticeSession session = new PracticeSession(Environment.TickCount);
        static readonly string[] demos = { "FlipDue", "Soft", "Firm", "Crackle", "Burnt" };
        static readonly string[] labels = { "Double pop", "Short bell", "Long bell", "Crackle", "Low buzz" };
        static readonly string[] meanings = { "Flip once", "Soft egg", "Firm egg", "J   Heads up", "K   Urgent" };
        string attempt;
        double nextWarning;
        bool logError;
        PanAudio sound;
        int cursor, preview = -1;
        double previous;
        bool showHelp;
        bool testing;

        void Start()
        {
            Application.targetFrameRate = 120;
            try { sound = new PanAudio(gameObject); }
            catch { enabled = false; throw; }
            previous = Time.unscaledTimeAsDouble;
            sound.Say("intro");
            testing = Array.IndexOf(Environment.GetCommandLineArgs(), "-practiceCheck") >= 0;
            if (testing)
            {
                Application.runInBackground = true;
                Debug.Log("Checking one-pan player");
                StartCoroutine(CheckPlayer());
            }
        }

        void OnDestroy() { RecordAttempt("closed"); sound?.Dispose(); }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && !testing && sound != null && session.Mode == ScreenMode.Live) TogglePause();
            previous = Time.unscaledTimeAsDouble;
        }

        void Update()
        {
            if (testing) return;
            double now = Time.unscaledTimeAsDouble;
            session.Advance(Math.Max(0, now - previous));
            previous = now;
            Dispatch();
            HandleKeys();
            Dispatch();
            sound.Pump(session.Mode == ScreenMode.Live ? session.Pan : null);
        }

        void Dispatch()
        {
            var pan = session.Pan;
            while (pan != null && cursor < pan.Events.Count)
            {
                Cue cue = pan.Events[cursor++].Id;
                if (PracticeSession.IsAutomatic(cue)) sound.Signal(cue.ToString());
            }
        }

        void TogglePause()
        {
            session.TogglePause();
            sound.Clear();
            sound.Say(session.Mode == ScreenMode.Paused ? "paused" : "resume");
        }

        void Begin(bool retry)
        {
            sound.Clear();
            session.Start(retry);
            nextWarning = 0;
            if (!testing)
            {
                attempt = Guid.NewGuid().ToString("N");
                RecordAttempt("started");
            }
            cursor = 0;
            showHelp = false;
            sound.Order(session.Call, "ready");
        }

        void Preview(int index)
        {
            preview = index;
            showHelp = false;
            sound.Clear();
            sound.Signal(demos[index]);
            sound.Say("demo" + (index + 1));
        }

        void HandleKeys()
        {
            var mode = session.Mode;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                RecordAttempt("abandoned");
                session.Home();
                preview = -1;
                showHelp = false;
                sound.Clear();
                sound.Say("intro",session.Partner ? "partner" : "solo");
                return;
            }
            if (Input.GetKeyDown(KeyCode.LeftBracket)) sound.Adjust(true, -1);
            if (Input.GetKeyDown(KeyCode.RightBracket)) sound.Adjust(true, 1);
            if (Input.GetKeyDown(KeyCode.Minus)) sound.Adjust(false, -1);
            if (Input.GetKeyDown(KeyCode.Equals)) sound.Adjust(false, 1);
            if (Input.GetKeyDown(KeyCode.H))
            {
                if (mode == ScreenMode.Live) TogglePause();
                showHelp = true;
                sound.Say("help");
                return;
            }
            if (mode == ScreenMode.Menu || mode == ScreenMode.Results)
            {
                if (mode == ScreenMode.Menu && Input.GetKeyDown(KeyCode.Tab))
                {
                    session.TogglePartner();
                    sound.Say(session.Partner ? "partner" : "solo");
                }
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Begin(true);
                else if (Input.GetKeyDown(KeyCode.N)) Begin(false);
                else if (mode == ScreenMode.Results && Input.GetKeyDown(KeyCode.R)) sound.Say(session.Summary());
                else if (mode == ScreenMode.Menu && Input.GetKeyDown(KeyCode.Q)) StartCoroutine(QuitPlayer());
                else if (mode == ScreenMode.Menu)
                    for (int i = 0; i < demos.Length; i++)
                        if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Preview(i);
                return;
            }
            if (Input.GetKeyDown(KeyCode.P)) { TogglePause(); return; }
            if (mode == ScreenMode.Paused) return;
            if (session.Partner && Time.unscaledTimeAsDouble >= nextWarning &&
                (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.K)))
            {
                sound.Signal(session.Warn(Input.GetKeyDown(KeyCode.K)));
                nextWarning = Time.unscaledTimeAsDouble + .8;
            }
            if (Input.GetKeyDown(KeyCode.V)) sound.ConfirmHeat(session.ChangeHeat(1));
            if (Input.GetKeyDown(KeyCode.A)) sound.ConfirmHeat(session.ChangeHeat(-1));
            if (Input.GetKeyDown(KeyCode.R)) sound.Order(session.Replay());
            if (Input.GetKeyDown(KeyCode.E)) sound.Say(session.Inspect());
            if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0)) sound.Say(session.Flip());
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (!session.Release()) { sound.Say("cold"); return; }
                sound.Say(session.Summary());
                RecordAttempt("served");
            }
        }

        void RecordAttempt(string status)
        {
            if (attempt == null || testing) return;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "one-pan-v2.csv");
                if (!File.Exists(path)) File.WriteAllText(path,
                    "id,utc,status,partner,order,heat_changes,cold_inputs,units,stage,warnings,first_warning,last_warning,replays,flip_error,release_error,flip_pass,release_pass,score\n");
                string values = FormattableString.Invariant(
                    $"{attempt},{DateTime.UtcNow:O},{status},{session.Partner},{session.Call},{session.HeatChanges},{session.ColdAttempts},{session.Pan.Units},{session.Pan.Doneness},{session.Warnings},{session.FirstWarning},{session.LastWarning},{session.Replays},{session.FlipError},");
                values += status == "served" ? FormattableString.Invariant(
                    $"{session.ReleaseError},{session.FlipPass},{session.ReleasePass},{session.Points}") : ",,,";
                File.AppendAllText(path, values + "\n");
            }
            catch (Exception ex) { logError = true; Debug.LogWarning("Attempt log unavailable: " + ex.Message); }
            if (status != "started") attempt = null;
        }

        static readonly Color cream = new Color32(248,244,225,255);
        static readonly Color gold = new Color32(255,187,102,255);
        static readonly Color mint = new Color32(131,224,189,255);
        static readonly Color dim = new Color32(181,195,198,255);
        static readonly Color panel = new Color32(28,45,51,255);
        static void Box(float x,float y,float w,float h,Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        GUIStyle style;
        void Text(float x, float y, string text, int size, Color color, bool bold = false)
        {
            if (style == null) style = new GUIStyle(GUI.skin.label);
            style.normal.textColor = color;
            style.fontSize = size;
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            GUI.Label(new Rect(x, y, 1050-x, size*2), text, style);
        }

        void OnGUI()
        {
            if (sound == null || Event.current.type != EventType.Repaint) return;
            Box(0,0,Screen.width,Screen.height,new Color32(14,27,32,255));
            float scale = Mathf.Min(Screen.width/1080f, Screen.height/640f);
            Matrix4x4 save = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1080*scale)/2,
                (Screen.height-640*scale)/2,0), Quaternion.identity,Vector3.one*scale);
            Text(54,35,"SENSE  /  SERVE      +      BREAKFAST COUNTER",16,mint,true);
            Text(730,35,logError ? "ATTEMPT LOG UNAVAILABLE" :
                session.Partner ? "01    /    SHARED KEYBOARD" : "01    /    SOLO PRACTICE",16,dim,true);
            Box(56,78,968,2,panel);
            switch (session.Mode)
            {
                case ScreenMode.Menu:
                    Text(54,103,"Cook by ear",54,cream,true);
                    Text(55,183,"Listen to the order. Flip at the double pop. Serve at the requested bell.",23,dim);
                    for (int i=0; i<5; i++)
                    {
                        int x=56+i*196;
                        Box(x,255,184,148,panel);
                        Box(x,255,184,4,preview==i ? gold : mint);
                        Text(x+14,274,"KEY   "+(i+1),15,gold,true);
                        Text(x+14,314,labels[i],22,cream,true);
                        Text(x+14,353,meanings[i],18,dim);
                    }
                    Text(54,445,"ENTER    Start an order",28,mint,true);
                    Text(490,450,"TAB    "+(session.Partner ? "Switch to solo" : "Add a teammate"),23,gold,true);
                    Text(55,500,showHelp ? "A / V   Heat     F   Flip     Space   Serve     R   Replay     E   Inspect     P   Pause" :
                        "1 - 5   Preview sounds       J / K   Teammate warnings only       Q   Quit",20,cream);
                    break;
                case ScreenMode.Results:
                    Text(54,105,session.Pan.Main+"   /   "+session.Pan.Requested+" egg",37,cream,true);
                    Text(54,184,session.Points+" / 100",68,mint,true);
                    Text(58,285,"COOKING SCORE",16,dim,true);
                    Text(55,370,"Finish    "+session.Pan.Doneness,24,gold,true);
                    TimingRow(195,"FLIP",session.FlipError,session.Pan.FlipTarget);
                    TimingRow(315,"RELEASE",session.ReleaseError,session.Pan.ReleaseTarget);
                    Text(55,492,"ENTER   Retry dish       N   New call       R   Hear results       ESC   Menu",22,cream,true);
                    break;
                default:
                    bool pause = session.Mode == ScreenMode.Paused;
                    Text(54,145,pause ? "Practice paused" : session.Partner ? "Pan   /   "+session.Pan.Doneness : "Listen to the pan",49,cream,true);
                    Text(55,225,pause ? "P   Resume     H   Hear controls     ESC   Return to menu" :
                        session.Partner ? "TEAMMATE     J   Heads up       K   Urgent       Signals sent   "+session.Warnings :
                        "R   Replay order      E   Heat and flip status      P   Pause",23,mint);
                    if (!pause && session.Partner)
                        Text(55,278,"Heat   "+session.Pan.Power+"      /      "+(session.Pan.FlipAt.HasValue ? "Flipped" : "Not flipped")+"      /      Cook keeps eyes off screen",19,dim);
                    Text(55,358,"A / V    Heat down / up          F    Flip          SPACE    Serve",25,gold,true);
                    Text(55,420,"Double pop   Flip          Short bell   Soft          Long bell   Firm",21,dim);
                    break;
            }
            Box(56,555,968,2,panel);
            Text(54,577,$"[  ]   Voice  {sound.VoiceLevel}/10         -  =   Stove  {sound.StoveLevel}/10",17,dim);
            Text(810,577,"H    Spoken controls",17,dim);
            GUI.matrix = save;
        }

        void TimingRow(int y,string label,decimal? error,int target)
        {
            Box(454,y,570,102,panel);
            Text(474,y+12,label+"    /    TARGET "+target+" UNITS",16,dim,true);
            string value = error.HasValue ? Math.Abs(error.Value).ToString("0.00",CultureInfo.InvariantCulture)+" units  " : "";
            Text(474,y+44,value+PracticeSession.Timing(error),24,cream,true);
        }

        System.Collections.IEnumerator CheckPlayer()
        {
            // Exercise the actual scene and audio mixer without creating a human attempt.
            yield return null;
            for (int i=0; i<5; i++)
            {
                Preview(i);
                sound.Pump(null);
                yield return new WaitForSecondsRealtime(.08f);
                if (!Array.Exists(GetComponents<AudioSource>(), a => a.isPlaying && a.clip.name=="fx"+demos[i]))
                    throw new InvalidOperationException("Silent cue " + demos[i]);
            }
            Debug.Log("PASS stove previews");
            Begin(false);
            sound.ConfirmHeat(session.ChangeHeat(1));
            sound.ConfirmHeat(session.ChangeHeat(1));
            sound.Pump(session.Pan);
            yield return new WaitForSecondsRealtime(.15f);
            if (!Array.Exists(GetComponents<AudioSource>(), a => a.isPlaying && a.clip.name==session.Call))
                throw new InvalidOperationException("Order failed");
            session.Advance(session.Pan.FlipTarget);
            Dispatch();
            sound.Pump(session.Pan);
            yield return new WaitForSecondsRealtime(.1f);
            if (!Array.Exists(GetComponents<AudioSource>(), a => a.isPlaying && a.clip.name=="fxSizzle"))
                throw new InvalidOperationException("Sizzle failed");
            sound.Pump(session.Pan);
            yield return new WaitForSecondsRealtime(.4f);
            sound.Pump(session.Pan);
            if (!Array.Exists(GetComponents<AudioSource>(), a => a.isPlaying && a.clip.name==session.Call))
                throw new InvalidOperationException("Call did not resume after cue");
            session.Flip();
            session.Advance(session.Pan.ReleaseTarget-session.Pan.FlipTarget);
            if (!session.Release() || session.Points != 100) throw new InvalidOperationException("Bad plate");
            Dispatch();
            sound.Say(session.Summary());
            for (int i=0; i<50; i++)
            {
                sound.Pump(null);
                yield return new WaitForSecondsRealtime(.1f);
            }
            Begin(true);
            if (session.Pan.Units != 0) throw new InvalidOperationException("Retry did not reset");
            session.Home();
            session.TogglePartner();
            Begin(false);
            foreach (bool urgent in new[] {false, true})
            {
                sound.Clear();
                sound.Signal(session.Warn(urgent));
                sound.Pump(session.Pan);
                yield return new WaitForSecondsRealtime(.1f);
                if (!Array.Exists(GetComponents<AudioSource>(), a => a.isPlaying &&
                    a.clip.name == (urgent ? "fxBurnt" : "fxCrackle")))
                    throw new InvalidOperationException("Missing partner signal");
            }
            Debug.Log("PASS manual teammate warnings");
            Debug.Log("PASS one-pan player");
            yield return QuitPlayer();
        }

        System.Collections.IEnumerator QuitPlayer()
        {
            testing = true;
            sound.Clear();
            foreach (var source in GetComponents<AudioSource>()) source.clip = null;
            yield return new WaitForSecondsRealtime(.25f);
            Application.Quit(0);
        }
    }
}
