using System;
using System.IO;
using System.Globalization;
using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice : MonoBehaviour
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
        StationPreview artPreview;
        static void CheckTicketPixels(Camera lens)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var prev=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1080,640,24);
            var image=new Texture2D(1080,640,TextureFormat.RGB24,false);
            try
            {
                lens.targetTexture=target;
                lens.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1080,640),0,0);
                var pixels=image.GetPixels32();
                int ink=0,type=0;
                foreach(var c in pixels)
                {
                    if(c.r==23 && c.g==37 && c.b==53) ink++;
                    if(c.r==255 && c.g==245 && c.b==217) type++;
                }
                if(ink<600000 || type<100) throw new InvalidOperationException("Cook interface failed to render");
                Debug.Log("PASS player interface pixels");
            }
            finally
            {
                lens.targetTexture=null;
                RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }

        void OpenReference()
        {
            sound.Clear();
            artPreview=Instantiate(Resources.Load<GameObject>("Morning")).GetComponent<StationPreview>();
        }
        ScreenMode Mode => paired ? pair.Mode : session.Mode;

        void Start()
        {
            Application.targetFrameRate = 120;
            try { sound = new PanAudio(gameObject); }
            catch { enabled = false; throw; }
            previous = Time.unscaledTimeAsDouble;
            if (OpenCrew()) return;
            sound.Say("intro");
            testing = Array.IndexOf(Environment.GetCommandLineArgs(), "-practiceCheck") >= 0;
            if (testing)
            {
                Application.runInBackground = true;
                Debug.Log("Checking one-pan player");
                StartCoroutine(CheckPlayer());
            }
        }

        void OnDestroy() { CloseCrew(); RecordAttempt("closed"); sound?.Dispose(); }

        void OnApplicationFocus(bool focus)
        {
            if (crew) return;
            if (!focus && !testing && (shift!=null ? !shift.Closed : plate!=null && !plate.Done) && !pausedPlate) PausePlate();
            if (!focus && !testing && sound != null && Mode == ScreenMode.Live) TogglePause();
            previous = Time.unscaledTimeAsDouble;
        }

        void Update()
        {
            if (testing) return;
            if (artPreview)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Destroy(artPreview.gameObject);
                previous=Time.unscaledTimeAsDouble;
                return;
            }
            double now = Time.unscaledTimeAsDouble;
            double dt = Math.Max(0, now - previous);
            if (crew) { previous=now; UpdateCrew(now,dt); PresentKitchen(dt); return; }
            if (shift!=null)
            {
                previous=now;
                UpdateService(dt);
                return;
            }
            if (plate!=null)
            {
                previous = now;
                UpdatePlate(dt);
                return;
            }
            if (paired) pair.Advance(dt); else session.Advance(dt);
            previous = now;
            Dispatch();
            HandleKeys();
            Dispatch();
            if (paired) sound.Pump(pair[0].Pan, pair[1].Pan);
            else sound.Pump(session.Mode == ScreenMode.Live ? session.Pan : null);
        }

        void Dispatch()
        {
            if (paired) { pair.Dispatch((side,id) => sound.Signal(id,side)); return; }
            var pan = session.Pan;
            while (pan != null && cursor < pan.Events.Count)
            {
                Cue cue = pan.Events[cursor++].Id;
                if (PracticeSession.IsAutomatic(cue)) sound.Signal(cue.ToString());
            }
        }

        void TogglePause()
        {
            if (paired)
            {
                pair.TogglePause();
                sound.Suspend(Mode == ScreenMode.Paused);
                return;
            }
            session.TogglePause();
            sound.Clear();
            sound.Say(session.Mode == ScreenMode.Paused ? "paused" : "resume");
        }

        void Begin(bool retry)
        {
            sound.Clear();
            if (paired) { BeginPair(retry); return; }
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
            sound.Signal(demos[index], paired ? index % 2 : 0);
            sound.Say("demo" + (index + 1));
        }

        void HandleKeys()
        {
            var mode = Mode;
            if (mode==ScreenMode.Menu && Key(KeyCode.G)) { OpenReference(); return; }
            if (mode==ScreenMode.Menu && Key(KeyCode.I)) { OpenReference(); artPreview.ToggleStudy(); return; }
            if (mode==ScreenMode.Menu && Key(KeyCode.C)) { EnterLobby(); return; }
            if (mode==ScreenMode.Menu && Key(KeyCode.S)) { StartService(); return; }
            if (mode==ScreenMode.Menu && Key(KeyCode.B)) { StartPlate(); return; }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                RecordAttempt("abandoned");
                pair.Home();
                session.Home();
                preview = -1;
                showHelp = false;
                sound.Clear();
                sound.Say(paired ? "pair" : "intro",session.Partner ? "partner" : "solo");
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
                if (paired && Mode == ScreenMode.Paused) sound.Suspend(true,true);
                else if (paired) sound.Say("pairHelp","help");
                else sound.Say("help");
                return;
            }
            if (mode == ScreenMode.Menu || mode == ScreenMode.Results)
            {
                if (mode == ScreenMode.Menu && Input.GetKeyDown(KeyCode.T))
                {
                    paired = !paired;
                    preview = -1;
                    sound.Clear();
                    sound.Say(paired ? "pair" : "intro");
                }
                else if (mode == ScreenMode.Menu && Input.GetKeyDown(KeyCode.Tab))
                {
                    session.TogglePartner();
                    if (paired && session.Partner) sound.Say("partner","pairHelp");
                    else sound.Say(session.Partner ? "partner" : "solo");
                }
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Begin(true);
                else if (Input.GetKeyDown(KeyCode.N)) Begin(false);
                else if (mode == ScreenMode.Results && Input.GetKeyDown(KeyCode.R)) sound.Say(paired ? pair.Results() : session.Summary());
                else if (paired && mode == ScreenMode.Results && Input.GetKeyDown(KeyCode.Backspace)) FlagWrong();
                else if (mode == ScreenMode.Menu && Input.GetKeyDown(KeyCode.Q)) StartCoroutine(QuitPlayer());
                else if (mode == ScreenMode.Menu)
                    for (int i = 0; i < demos.Length; i++)
                        if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Preview(i);
                return;
            }
            if (Input.GetKeyDown(KeyCode.P)) { TogglePause(); return; }
            if (mode == ScreenMode.Paused) return;
            if (paired) { PairKeys(); return; }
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
            if (paired)
            {
                for (int i=0; i<2; i++)
                    if (!pair[i].Pan.Released) PairRow(i,status);
                attempt = null;
                return;
            }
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
            if(crew && options!=Panel.Closed && Event.current.type==EventType.Repaint) { OptionsView(); return; }
            if (artPreview || crew && overlay || sound == null || Event.current.type != EventType.Repaint) return;
            Box(0,0,Screen.width,Screen.height,crew?new Color32(23,37,53,255):new Color32(14,27,32,255));
            float scale = Mathf.Min(Screen.width/1080f, Screen.height/640f);
            Matrix4x4 save = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1080*scale)/2,
                (Screen.height-640*scale)/2,0), Quaternion.identity,Vector3.one*scale);
            if (crew) { DrawCrew(); GUI.matrix=save; return; }
            if (plate!=null || shift!=null)
            {
                DrawStation();
                GUI.matrix = save;
                return;
            }
            Text(54,35,"SENSE  /  SERVE      +      BREAKFAST COUNTER",16,mint,true);
            Text(730,35,logError ? "ATTEMPT LOG UNAVAILABLE" :
                (paired ? "02" : "01") + (session.Partner ? "    /    SHARED KEYBOARD" : "    /    SOLO PRACTICE"),16,dim,true);
            Box(56,78,968,2,panel);
            if (paired && Mode != ScreenMode.Menu) PairScreen();
            else switch (Mode)
            {
                case ScreenMode.Menu:
                    Text(54,103,paired ? "Two pans by ear" : "Cook by ear",54,cream,true);
                    Text(55,183,paired ? "1    Left, one low knock          2    Right, two high knocks" : "Listen to the order. Flip at the double pop. Serve at the requested bell.",23,dim);
                    for (int i=0; i<5; i++)
                    {
                        int x=56+i*196;
                        Box(x,255,184,148,panel);
                        Box(x,255,184,4,preview==i ? gold : mint);
                        Text(x+14,274,"KEY   "+(i+1),15,gold,true);
                        Text(x+14,314,labels[i],22,cream,true);
                        Text(x+14,353,meanings[i],18,dim);
                    }
                    Text(370,411,"B    Prepare one plate",20,mint,true);
                    Text(650,411,"S    Service",20,gold,true);
                    Text(840,411,"C    Crew lobby",20,mint,true);
                    Text(54,411,paired ? "T    Switch to one pan" : "T    Try two pans",19,dim,true);
                    Text(54,445,paired ? "ENTER    Start both orders" : "ENTER    Start an order",28,mint,true);
                    Text(490,450,"TAB    "+(session.Partner ? "Switch to solo" : "Add a teammate"),23,gold,true);
                    Text(55,500,showHelp ? "A / V   Heat     F   Flip     Space   Serve     R   Replay     E   Inspect     P   Pause" :
                        paired ? "1 - 5   Preview sounds       J / K   Left warnings       U / I   Right warnings       Q   Quit" :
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
            Text(496,577,"G    3D station     I    Interface",17,dim);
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
            sound.Signal("Bell",0);
            sound.Signal("Urgent",1);
            sound.Pump(session.Pan);
            yield return new WaitForSecondsRealtime(.08f);
            if(!Array.Exists(GetComponents<AudioSource>(),a=>a.isPlaying && a.clip.name=="fxBell" && a.clip.channels==1))
                throw new InvalidOperationException("Missing left bell");
            yield return new WaitForSecondsRealtime(.41f);
            sound.Pump(session.Pan);
            yield return new WaitForSecondsRealtime(.08f);
            if(!Array.Exists(GetComponents<AudioSource>(),a=>a.isPlaying && a.clip.name=="rightUrgent" && a.clip.channels==1))
                throw new InvalidOperationException("Missing urgent bell");
            yield return new WaitForSecondsRealtime(.52f);
            sound.Pump(session.Pan);
            if(!Array.Exists(GetComponents<AudioSource>(),a=>a.isPlaying && a.clip.name==session.Call))
                throw new InvalidOperationException("Interrupted call lost");
            Debug.Log("PASS simultaneous mono bells and resumed call");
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
            session.Home();
            paired = true;
            Begin(false);
            for (int i=0; i<2; i++)
            {
                pair.Select(i);
                Cook("up"); Cook("up");
            }
            sound.Pump(pair[0].Pan,pair[1].Pan);
            yield return new WaitForSecondsRealtime(.1f);
            var sources = GetComponents<AudioSource>();
            if (!Array.Exists(sources,a=>a.isPlaying && a.clip.name=="left"))
                throw new InvalidOperationException("Missing first ticket");
            pair.Advance(8);
            Dispatch();
            sound.Pump(pair[0].Pan,pair[1].Pan);
            yield return new WaitForSecondsRealtime(.1f);
            TogglePause();
            pair.Advance(10);
            yield return new WaitForSecondsRealtime(.1f);
            TogglePause();
            bool low=false, high=false, resumed=false, first=false, label=false, second=false, bothBeds=false;
            double until = Time.realtimeSinceStartupAsDouble + 16;
            while (!second && Time.realtimeSinceStartupAsDouble < until)
            {
                sound.Pump(pair[0].Pan,pair[1].Pan);
                int beds=0;
                foreach (var source in sources)
                {
                    if (!source.isPlaying) continue;
                    string id=source.clip.name;
                    if (id=="fxSizzle") beds++;
                    if (id=="fxFlipDue") low=true;
                    if (id=="rightFlipDue" && low) high=true;
                    if (id=="left" && high) resumed=true;
                    if (id==pair[0].Call && resumed) first=true;
                    if (id=="right" && first) label=true;
                    if (id==pair[1].Call && label) second=true;
                }
                bothBeds |= beds==2;
                yield return null;
            }
            if (!bothBeds || !second || pair[0].Pan.Units!=8 || pair[1].Pan.Units!=8)
                throw new InvalidOperationException($"Pair audio failed {bothBeds} {low} {high} {resumed} {first} {second}");
            Cook("flip");
            Cook("serve");
            FocusPan(0);
            FlagWrong();
            Cook("flip");
            Cook("serve");
            Dispatch();
            if (Mode!=ScreenMode.Results || pair.WrongCount!=1 || pair.LastSide!=0)
                throw new InvalidOperationException("Pair results failed");
            Begin(true);
            if (pair.Focus!=0 || pair[1].Pan.Released || pair.WrongCount!=0)
                throw new InvalidOperationException("Pair retry failed");
            Debug.Log("PASS two-pan player");
            yield return CheckPlate();
            yield return CheckService();
            OpenReference();
            yield return null;
            artPreview.Ring();
            artPreview.Pose(StationPreview.View.Finish,true,true,true);
            yield return null;
            artPreview.Pose(StationPreview.View.Cook);
            if (artPreview.lens.cullingMask!=0) throw new InvalidOperationException("Station privacy");
            artPreview.ToggleStudy();
            var ui=artPreview.Study;
            yield return null;
            ui.InputKey(KeyCode.Return);
            ui.InputKey(KeyCode.Q);
            if(ui.Confirming || ui.Slot!=1) throw new InvalidOperationException("Ticket focus");
            ui.ChangeSeat(Station.Cook);
            artPreview.Pose(ui.Angle);
            ui.InputKey(KeyCode.Alpha2);
            ui.InputKey(KeyCode.Alpha3);
            yield return null;
            if(artPreview.lens.cullingMask!=0 || ui.Side!=1 || ui.Message!="")
                throw new InvalidOperationException("Cook preview");
            CheckTicketPixels(artPreview.lens);
            ui.ChangeSeat(Station.Finish);
            if(ui.Message!="Tapa") throw new InvalidOperationException("Manual relay");
            artPreview.ToggleStudy();
            Debug.Log("PASS ticket interface");
            Destroy(artPreview.gameObject);
            yield return null;
            Debug.Log("PASS reference station");
            EnterLobby();
            yield return null;
            checkKey=KeyCode.Alpha1;
            LobbyInput();
            yield return null;
            if (!Host || roomCode.Length!=6 || choosing) throw new InvalidOperationException("Crew host setup");
            EnterLobby();
            checkKey=KeyCode.Alpha2;
            LobbyInput();
            checkKey=KeyCode.None;
            yield return null;
            if (station!=Station.Prep || roomCode!="") throw new InvalidOperationException("Crew seat setup");
            Debug.Log("PASS local lobby");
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
