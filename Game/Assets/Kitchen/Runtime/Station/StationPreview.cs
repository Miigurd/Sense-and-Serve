using UnityEngine;

namespace Kitchen.Cooking
{
    // Standalone art study. No access to service state or network seats.
    public sealed class StationPreview : MonoBehaviour
    {
        public Transform room,prep,cook,finish;
        public Camera lens;
        public Material paint;
        public enum View { Counter, Prep, Finish, Cook, Crew, Grip, Approach }
        View view;
        bool neutral,release,tapa,help=true;
        float strike,flip;
        AudioClip ding;
        AudioSource bell;
        MaterialPropertyBlock lightValues;
        Renderer[] surfaces;
        Transform left,right,button,plate;
        public TicketInk Study { get; private set; }
        int switched=-1;

        public void ToggleStudy()
        {
            switched=Time.frameCount;
            if(!Study) Study=lens.gameObject.AddComponent<TicketInk>();
            else Study.enabled=!Study.enabled;
            Study.Silence();
            bell.Stop();
            strike=flip=0;
            if(Study.enabled) FrameStudy(Study);
            else Pose(view,neutral,release,tapa);
        }

        public void FrameStudy(TicketInk ui)
        {
            Pose(ui.Angle,false,false,ui.Beef);
            if(ui.Seat==Station.Cook) return;
            lens.transform.localPosition-=lens.transform.localRotation*Vector3.forward*.15f;
            lens.transform.localPosition+=Vector3.back*.026f;
            bool ready=ui.Slot==0;
            plate.gameObject.SetActive(!ready || !ui.Sent);
            plate.Find("First scoop").gameObject.SetActive(ui.Scoops>=1);
            plate.Find("Second scoop").gameObject.SetActive(ui.Scoops>=2);
            plate.Find("Egg").gameObject.SetActive(ready);
            plate.Find("Tapa").gameObject.SetActive(ready && ui.Beef);
            plate.Find("Tocino").gameObject.SetActive(ready && !ui.Beef);
            room.Find("Tray/Tapa").gameObject.SetActive(ui.Choice!=2);
            room.Find("Tray/Tocino").gameObject.SetActive(ui.Choice!=1);
        }

        void Awake()
        {
            bell=gameObject.AddComponent<AudioSource>();
            float[] samples=StoveSounds.Make("Soft");
            ding=AudioClip.Create("Service bell",samples.Length,1,StoveSounds.Rate,false);
            ding.SetData(samples,0);
            Pose(View.Counter);
        }
        void OnDestroy() { if(ding) Destroy(ding); }

        public void Ring()
        {
            strike=1;
            bell.PlayOneShot(ding);
        }
        void Update()
        {
            if(switched==Time.frameCount) return;
            if(Input.GetKeyDown(KeyCode.I)) { ToggleStudy(); return; }
            if(Study && Study.enabled)
            {
                if(!Input.anyKeyDown) return;
                Study.ReadKeys();
                FrameStudy(Study);
                return;
            }
            bool change=flip>0 || strike>0;
            for(int i=0;i<=6;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i)) { view=(View)i; change=true; }
            if(Input.GetKeyDown(KeyCode.H)) help=!help;
            if(Input.GetKeyDown(KeyCode.L)) { neutral=!neutral; change=true; }
            if(Input.GetKeyDown(KeyCode.T)) { tapa=!tapa; change=true; }
            if(Input.GetKeyDown(KeyCode.Space)) { release=!release; flip=0; change=true; }
            if(Input.GetKeyDown(KeyCode.B)) { Ring(); change=true; }
            if(Input.GetKeyDown(KeyCode.F)) { flip=1; release=false; change=true; }
            if(!change) return;
            Pose(view,neutral,release,tapa,Mathf.Sin(flip*Mathf.PI),strike);
            flip=Mathf.Max(0,flip-Time.unscaledDeltaTime/.48f);
            strike=Mathf.Max(0,strike-Time.unscaledDeltaTime/.16f);
            if(flip==0 && strike==0) Pose(view,neutral,release,tapa);
        }
        void OnGUI()
        {
            if(!help || Study && Study.enabled) return;
            GUI.Box(new Rect(0,Screen.height-48,Screen.width,48),
                "1 Counter    2 Prep    3 Finish    4 Cook    5 Crew    6 Grip    7 Approach\nSpace Release / grip    F Lift    T Dish    B Bell    L Light    I Interface    H Hide    Esc Back");
        }

        public void Pose(View angle,bool flat=false,bool open=false,bool beef=false,float lift=0,float press=0)
        {
            if(surfaces==null)
            {
                surfaces=GetComponentsInChildren<Renderer>(true);
                lightValues=new MaterialPropertyBlock();
                left=room.Find("Left"); right=room.Find("Right");
                plate=room.Find("Plate"); button=room.Find("Bell/Button");
            }
            bool lineup=angle==View.Crew, dark=angle==View.Cook;
            lens.cullingMask=dark?0:~0;
            lens.backgroundColor=dark?Color.black:new Color32(244,232,200,255);
            room.gameObject.SetActive(!lineup);
            prep.gameObject.SetActive(lineup);
            finish.gameObject.SetActive(lineup);
            prep.localPosition=new Vector3(-.99f,0,.565f);
            finish.localPosition=new Vector3(.99f,0,.565f);
            finish.localRotation=Quaternion.Euler(0,66,0);
            prep.localRotation=Quaternion.Euler(0,-34,0);
            cook.Find("Head").localRotation=Quaternion.Euler(lineup?0:-14,lineup?0:-18,0);
            lightValues.SetFloat("_Ink",lineup?1:0);
            lightValues.SetFloat("_Morning",flat?0:1);
            foreach(var surface in surfaces) surface.SetPropertyBlock(lightValues);
            plate.Find("Tapa").gameObject.SetActive(beef);
            plate.Find("Tocino").gameObject.SetActive(!beef);
            plate.gameObject.SetActive(true);
            plate.Find("First scoop").gameObject.SetActive(true);
            plate.Find("Second scoop").gameObject.SetActive(true);
            plate.Find("Egg").gameObject.SetActive(true);
            room.Find("Tray/Tapa").gameObject.SetActive(true);
            room.Find("Tray/Tocino").gameObject.SetActive(true);
            button.localPosition=new Vector3(0,.054f-.011f*press,0);
            right.localPosition=room.Find("Right place").localPosition+new Vector3(0,.128f*lift,0);
            right.localRotation=Quaternion.Euler(13*lift,0,0);
            Arm(left,-1,open || lineup);
            Arm(right,1,open || lineup);
            if(lineup)
            {
                foreach(string name in new[]{"A","B"})
                {
                    var arm=cook.Find(name);
                    arm.Find("Sleeve").localRotation=arm.Find("Forearm").localRotation=Quaternion.Euler(180,0,0);
                    arm.Find("Forearm").localPosition=Vector3.down*.305f;
                    arm.Find("Hand").localPosition=Vector3.down*.568f;
                }
            }
            lens.orthographic=lineup;
            lens.orthographicSize=1;
            lens.fieldOfView=36;
            switch(angle)
            {
                case View.Crew: Aim(new Vector3(0,.94f,-3),new Vector3(0,.94f,.565f)); break;
                case View.Prep: Overhead(-.56f); break;
                case View.Finish: Overhead(.56f); break;
                case View.Grip: Overhead(0); break;
                case View.Approach:
                    lens.fieldOfView=42;
                    Orbit(new Vector3(0,1.09f,0),34,3.2f);
                    break;
                default:
                    lens.fieldOfView=29;
                    Aim(new Vector3(-.48f,2.04f,-2.88f),new Vector3(0,1.23f,0));
                    break;
            }
        }
        void Aim(Vector3 from,Vector3 target)
        {
            lens.transform.localPosition=from;
            lens.transform.localRotation=Quaternion.LookRotation(target-from);
        }
        void Overhead(float x) => Orbit(new Vector3(x, .94f,.068f),50,1.14f);
        void Orbit(Vector3 target,float pitch,float distance)
            => Aim(target+Quaternion.Euler(pitch,0,0)*Vector3.back*distance,target);

        // Two links with a fixed bend plane keep the wrist on the socket.
        void Arm(Transform pan,int side,bool open)
        {
            var shoulder=cook.Find(side<0?"A":"B");
            var hand=shoulder.Find("Hand");
            var socket=pan.Find("Grip");
            hand.position=socket.position+transform.TransformVector(open?new Vector3(.105f*side,.117f,.04f):Vector3.zero);
            hand.rotation=socket.rotation;
            foreach(Transform finger in hand)
                finger.localRotation=Quaternion.Euler(0,0,open?side*69:0);
            var wrist=hand.TransformPoint(new Vector3(0,.038f,.038f));
            Vector3 span=wrist-shoulder.position;
            float length=span.magnitude;
            const float upper=.305f, lower=.262f;
            float along=(length*length+upper*upper-lower*lower)/(2*length);
            Vector3 outwards=Vector3.ProjectOnPlane(transform.right*side+transform.forward*.52f,span).normalized;
            var joint=shoulder.position+span.normalized*along+outwards*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            shoulder.Find("Sleeve").rotation=Quaternion.FromToRotation(Vector3.up,joint-shoulder.position);
            var forearm=shoulder.Find("Forearm");
            forearm.position=joint;
            forearm.rotation=Quaternion.FromToRotation(Vector3.up,wrist-joint);
        }
    }
}
