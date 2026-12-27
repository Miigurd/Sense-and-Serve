using UnityEngine;
using static PaintedMesh;

// One physical fixture per recipe. Nothing here changes orders or sends a signal.
internal sealed class DinerLamps
{
    readonly SignalReceiver receiver;
    readonly string[] dishes = { "Beef Tapa", "Lumpia", "Tocino" };
    readonly Light[] lights = new Light[3];
    readonly MeshRenderer[] lenses = new MeshRenderer[3];
    readonly MaterialPropertyBlock glow = new();
    static readonly int Emission = Shader.PropertyToID("_Emission");

    public DinerLamps(DinerReference set, SignalReceiver source)
    {
        receiver=source;
        if (!receiver) return;
        receiver.DedicatedLamps=true;
        var rack=set.Part("Pass lamp rail",set.transform,new Vector3(0,2.44f,4.06f),m=>{
            m.Box(Pine,0,.24f,-.32f,3.42f,.095f,.12f);
            for(int j=-1;j<=1;j+=2)
            {
                m.Tin(Teal,j*1.64f,-.675f,.03f,.076f,1.88f);
                m.Tin(Gold,j*1.64f,-1.55f,.03f,.16f,.12f);
                m.Box(Gold,j*1.64f,.24f,-.145f,.115f,.11f,.46f);
            }
        });
        for(int i=0;i<3;i++)
        {
            string dish=dishes[i];
            var shade=set.Part("Pendant",rack,new Vector3((1-i)*1.1f,0,0),m=>{
                m.Box(Pine,0,.14f,-.31f,.09f,.21f,.09f);
                m.Tin(Pine,0,-.04f,0,.79f,.25f,.82f,24);
                m.Tin(Gold,0,-.154f,0,.8f,.052f,1,24);
                m.Tin(Ink,0,.085f,0,.69f,.06f,1,24);
                m.Tin(Gold,0,.119f,0,.62f,.035f,1,24);
            });
            var color=ManagerMonitorUI.RecipeColors[dish];
            Color32 tint=color*.66f;
            int glass=(tint.r<<16)|(tint.g<<8)|tint.b;
            var lens=set.Part(dish+" glass",shade,Vector3.zero,m=>{
                m.Tin(glass,0,.15f,0,.56f,.045f,1,24);
                m.Tin(glass,0,-.19f,0,.71f,.061f,.99f,24);
                m.Tin(glass,0,-.093f,0,.78f,.06f,1,24);
            });
            lenses[i]=lens.GetComponent<MeshRenderer>();
            set.Part(dish+" insignia",shade,Vector3.zero,m=>{
                if(dish=="Lumpia")
                {
                    for(int j=-1;j<=1;j+=2)
                        m.Box(Ink,0,.18f,j*.071f,.32f,.023f,.089f,.01f,-18);
                }
                else if(dish=="Beef Tapa")
                {
                    for(int j=-2;j<=2;j++)
                        m.Box(Ink,0,.18f,j*.071f,.27f,.023f,.043f,.006f,9*j);
                }
                else for(int j=-1;j<=1;j++)
                    m.Box(Ink,j*.117f,.18f,0,.08f,.023f,.265f,.01f,-17);
            });
            var bulb=new GameObject(dish+" spotlight").transform;
            bulb.SetParent(shade,false);
            bulb.localPosition=new Vector3(0,-.235f,0);
            bulb.localRotation=Quaternion.LookRotation(new Vector3(0,-1,.46f));
            var light=lights[i]=bulb.gameObject.AddComponent<Light>();
            light.type=LightType.Spot;
            light.color=color;
            light.spotAngle=83;
            light.innerSpotAngle=32;
            light.range=3.8f;
            light.shadows=LightShadows.None;
            light.intensity=0;
            light.enabled=false;
        }
    }

    public void Update()
    {
        if(!receiver)return;
        for(int i=0;i<lights.Length;i++)
        {
            var light=lights[i];
            float pulse=receiver.LastDish==dishes[i]?receiver.Pulse:0;
            if(!light.enabled && pulse==0)continue;
            light.enabled=pulse>0;
            light.intensity=4.8f*pulse;
            var c=light.color.linear;
            glow.SetVector(Emission,new Vector4(c.r+.32f,c.g+.32f,c.b+.32f,0)*pulse*1.25f);
            lenses[i].SetPropertyBlock(glow);
        }
    }
}
