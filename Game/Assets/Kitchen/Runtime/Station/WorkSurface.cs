using UnityEngine;

namespace Kitchen.Cooking
{
    // Station coordinates are in metres. Both seated views face -Z.
    public readonly struct WorkSurface
    {
        public const float Board=-2.76f, Width=.29f, Plate=2.69f, PlateScale=1.32f;
        public static float TrayDepth(int slot) => slot==0?-.154f:.154f;
        public static float CutX(float fraction) => Board+(.5f-fraction)*Width;
        public static float ZoneX(int zone) => (1-zone)*.078f;
        public static int Portion(float seconds) => Mathf.Clamp(Mathf.RoundToInt(seconds*48),1,160);
        readonly Ray ray;
        readonly float depth;
        public WorkSurface(Camera camera,Vector3 viewport,int slot)
        {
            ray=camera.ViewportPointToRay(viewport);
            depth=TrayDepth(slot);
        }
        Vector3 At(float y) => ray.direction.y<-.001f ? ray.GetPoint((y-ray.origin.y)/ray.direction.y) : Vector3.positiveInfinity;
        bool Over(float x,float y,float z,float w,float d)
        {
            var p=At(y);
            return Mathf.Abs(p.x-x)<=w && Mathf.Abs(p.z-z)<=d;
        }
        public bool OnBoard => Over(Board,.949f,0,.174f,.216f);
        public float Cut => Over(Board,.95f,0,Width/2,.092f)? .5f+(Board-At(.95f).x)/Width : -1;
        public Transfer Bin => Over(-3.465f,1.032f,0,.167f,.17f)?Transfer.Beef:
                               Over(-3.105f,1.032f,0,.167f,.17f)?Transfer.Pork:Transfer.None;
        public bool Cup => Over(-2.23f,.961f,depth,.077f,.085f) || Over(-2.23f,.925f,depth,.069f,.078f);
        public bool TrayTop => Over(-2.31f,.927f,depth,.193f,.14f);
        public bool Cooker => new Bounds(new Vector3(3.38f,1.02f,0),new Vector3(.30f,.29f,.30f)).IntersectRay(ray);
        public bool Paddle => Over(2.97f,.897f,0,.053f,.17f);
        public bool Bell => Over(2.31f,.94f,0,.056f,.061f);
        public int Ingredient => !Over(2.05f,.925f,depth,.19f,.14f)?-1:
            At(.925f).x>2.06f?(int)Food.Egg:(int)Food.Main;
        public int Zone
        {
            get
            {
                var p=At(.88f+.026f*PlateScale);
                float x=(Plate-p.x)/PlateScale;
                p.z/=PlateScale;
                return x*x+p.z*p.z>.14f*.14f?-1:x<-.039f?0:x>.039f?2:1;
            }
        }
    }
}
