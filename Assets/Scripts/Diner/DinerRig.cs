using UnityEngine;
using static PaintedMesh;

// Rigid articulated doll. Only these presentation joints move, never the network root.
internal sealed class DinerRig
{
    public readonly Transform Root;
    readonly Transform torso, head, notebook;
    readonly Transform[] arms=new Transform[2], elbows=new Transform[2], legs=new Transform[2], knees=new Transform[2];
    readonly bool guest, chef, manager;
    float step, stride, carry, sit, attention;
    Vector3 previous;

    public DinerRig(DinerReference set,PlayerRole? role)
    {
        guest=!role.HasValue;
        chef=role==PlayerRole.Deaf;
        manager=role==PlayerRole.Mute;
        string tag=guest?"Regular":chef?"Chef":manager?"Manager":"Waiter";
        Root=new GameObject(tag).transform;
        Root.SetParent(set.transform,false);
        int cloth=guest?0xE6A735:chef?Milk:manager?Pine:0x52A692;
        int apron=chef?Red:manager?0x215057:Paper;
        int skin=chef?0xB46743:manager?0xD89060:guest?0xC47950:0xE29A69;
        int hair=guest?0x634144:Hair;
        Transform Part(string name,Transform parent,Vector3 pivot,System.Action<PaintedMesh> shape)
            => set.Part(tag+" "+name,parent,pivot,shape);
        torso=Part("jacket",Root,new(0,.72f,0),m=>{
            m.Round(Ink,0,.022f,0,.57f,.32f,.41f);
            m.Box(cloth,0,.319f,0,chef?.67f:.59f,.56f,.43f,.155f);
            m.Tin(skin,0,.625f,0,.235f,.22f);
            m.Round(Paper,0,.554f,.086f,.425f,.089f,.37f);
            m.Box(guest?Red:Gold,0,.515f,.209f,.095f,.142f,.051f);
            if(guest)
            {
                for(int j=-1;j<=1;j++)
                    m.Box(Paper,0,.27f+.09f*j,.215f,.39f,.025f,.022f,.009f);
                m.Box(Red,.16f,.39f,.212f,.13f,.14f,.036f,.015f);
                return;
            }
            m.Box(apron,0,.027f,.22f,.531f,manager?.69f:.403f,.064f,.027f);
            m.Box(chef?Pine:Red,0,.17f,0,chef?.60f:.535f,.064f,.446f);
            if(chef)
            {
                m.Box(Red,0,.334f,.218f,.435f,.342f,.051f);
                for(int j=-1;j<=1;j+=2)m.Bar(Red,new(.18f*j,.46f,.226f),new(.153f*j,.618f,0),.056f);
                m.Box(Gold,0,.365f,.252f,.146f,.054f,.016f);
            }
            else if(manager)
            {
                m.Tin(Red,0,.586f,0,.455f,.12f);
                m.Round(Gold,-.12f,.55f,.229f,.105f,.098f,.085f);
                m.Bar(Red,new(-.11f,.551f,.242f),new(-.21f,.35f,.277f),.097f,.54f);
                m.Bar(Red,new(-.14f,.545f,.237f),new(-.036f,.405f,.276f),.082f,.56f);
                m.Bar(Wood,new(-.22f,.578f,.191f),new(.26f,.047f,.271f),.063f);
                m.Box(Wood,.265f,.045f,.191f,.275f,.266f,.215f);
                m.Box(Paper,.278f,.184f,.183f,.177f,.121f,.054f);
                m.Box(Gold,.262f,.091f,.308f,.06f,.058f,.017f);
            }
            else
            {
                m.Box(Milk,-.26f,.001f,.094f,.156f,.393f,.284f);
                m.Box(Teal,-.26f,-.125f,.094f,.161f,.035f,.29f);
            }
        });
        head=Part("head",torso,new(0,.75f,0),m=>{
            m.Round(skin,0,.088f,0,.795f,.695f,.721f,0,20);
            m.Round(hair,0,.222f,-.078f,.862f,manager||guest?.65f:.469f,.736f,0,20);
            for(int j=-1;j<=1;j+=2)
            {
                m.Round(skin,.382f*j,.041f,0,.149f,.195f,.135f);
                m.Round(Hair,.148f*j,.085f,.343f,.057f,.093f,.036f);
                m.Round(Milk,.145f*j,.105f,.362f,.017f,.02f,.01f);
                m.Round(Hair,.154f*j,.183f,.329f,.115f,.028f,.045f);
                m.Round(0xBA543E,.249f*j,.005f,.265f,.078f,.036f,.056f);
                if(manager||guest)m.Tin(Gold,.404f*j,-.05f,.012f,.047f,.08f);
            }
            m.Round(0xAF593D,0,.03f,.358f,.089f,.066f,.059f);
            m.Round(Dark,0,-.06f,.327f,.105f,.025f,.033f);
            if(manager||guest)
            {
                m.Round(hair,-.182f,.309f,.211f,.462f,.22f,.282f,-18);
                m.Round(hair,.194f,.317f,.19f,.46f,.242f,.274f,21);
            }
            if(chef)
            {
                m.Tin(Red,0,.343f,-.043f,.93f,.163f,.98f);
                m.Tin(Milk,0,.524f,-.05f,.79f,.274f,1.09f);
                for(int j=0;j<6;j++)
                    m.Round(Paper,.269f*Mathf.Cos(j*Mathf.PI/3),.635f,-.053f+.267f*Mathf.Sin(j*Mathf.PI/3),.501f,.32f,.492f);
                m.Round(Milk,0,.67f,-.05f,.798f,.352f,.792f);
                for(int j=-1;j<=1;j+=2)
                {
                    // Behind-the-ear case, curved hook, and ear mould.
                    m.Round(Pine,j*.445f,.07f,-.067f,.12f,.225f,.145f);
                    m.Round(Gold,j*.489f,.098f,-.054f,.049f,.078f,.064f);
                    m.Bar(Teal,new(j*.45f,.15f,-.061f),new(j*.45f,.161f,.038f),.045f);
                    m.Bar(Teal,new(j*.45f,.161f,.038f),new(j*.455f,.07f,.061f),.039f);
                    m.Round(Mint,j*.455f,.056f,.057f,.059f,.072f,.06f);
                }
                m.Round(Red,.426f,.374f,-.271f,.237f,.218f,.224f);
                m.Bar(Red,new(.416f,.378f,-.3f),new(.627f,.24f,-.511f),.135f,.63f);
                m.Bar(Red,new(.428f,.38f,-.3f),new(.451f,.131f,-.58f),.115f,.69f);
            }
            else if(manager)
            {
                m.Round(Hair,0,.506f,-.335f,.493f,.494f,.509f);
                m.Bar(Gold,new(-.316f,.507f,-.374f),new(.302f,.589f,-.362f),.053f);
                m.Round(Red,.299f,.59f,-.36f,.11f,.113f,.113f);
            }
            else if(guest)
            {
                for(int j=0;j<9;j++)m.Round(hair,.324f*Mathf.Cos(.698f*j),.296f,.315f*Mathf.Sin(.698f*j)-.033f,.314f,.341f,.301f);
                m.Round(Paper,.315f,.335f,.247f,.214f,.075f,.08f,-30);
                m.Round(Paper,.315f,.335f,.247f,.08f,.213f,.08f);
                m.Round(Gold,.315f,.335f,.28f,.084f,.086f,.081f);
            }
            else
            {
                m.Bar(Gold,new(-.08f,.093f,.391f),new(.08f,.093f,.391f),.042f);
                for(int j=-1;j<=1;j+=2)
                {
                    m.Round(0x151D27,j*.161f,.092f,.361f,.298f,.24f,.079f);
                    m.Round(0x263B50,j*.161f,.094f,.391f,.244f,.193f,.048f);
                    m.Round(Steel,j*.161f-.044f,.142f,.413f,.057f,.028f,.012f);
                    m.Bar(Ink,new(j*.286f,.121f,.357f),new(j*.403f,.135f,.009f),.042f);
                }
                m.Tin(Teal,0,.372f,-.047f,.934f,.175f,.90f);
                m.Round(Mint,0,.461f,-.037f,.839f,.21f,.826f);
                m.Round(Pine,0,.339f,.335f,.699f,.061f,.41f);
                m.Tin(Gold,0,.558f,-.024f,.106f,.047f);
            }
        });
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            arms[i]=Part("sleeve",torso,new(side*.329f,.442f,0),m=>{
                m.Round(cloth,0,-.082f,0,.24f,.385f,.277f);
                m.Tin(Paper,0,-.209f,0,.243f,.094f);
                m.Tin(skin,0,-.285f,0,.175f,.11f);
            });
            elbows[i]=Part("hand",arms[i],new(0,-.31f,0),m=>{
                m.Bar(skin,Vector3.zero,new(0,-.325f,0),.164f,.84f);
                m.Round(skin,0,-.351f,.01f,.185f,.221f,.19f);
                m.Round(skin,-side*.08f,-.319f,.073f,.078f,.133f,.09f);
            });
            if(manager && i==0)
            {
                notebook=Part("message pad",elbows[i],new(-.045f,-.384f,.057f),m=>{
                    m.Box(Red,0,.069f,0,.27f,.348f,.052f,.016f);
                    m.Box(Paper,0,.069f,.032f,.226f,.302f,.021f);
                    for(int j=0;j<3;j++){
                        m.Box(Teal,0,.158f-.056f*j,.046f,.159f,.018f,.008f);
                        m.Tin(Gold,.069f*(j-1),.232f,0,.032f,.061f);
                    }
                    m.Bar(Ink,new(.14f,-.03f,.053f),new(.14f,.218f,.053f),.032f);
                    m.Bar(Gold,new(.14f,.218f,.053f),new(.14f,.26f,.053f),.031f,.15f);
                });
                notebook.localRotation=Quaternion.Euler(92,0,-10);
            }
            legs[i]=Part("trousers",Root,new(.145f*side,.736f,0),m=>m.Bar(Ink,Vector3.zero,new(0,-.327f,0),.24f,.9f));
            knees[i]=Part("shoe",legs[i],new(0,-.313f,0),m=>{
                m.Tin(Ink,0,-.133f,0,.204f,.341f);
                m.Tin(Paper,0,-.281f,0,.192f,.08f);
                m.Box(Dark,0,-.328f,.043f,.249f,.177f,.374f,.039f);
                m.Box(Wood,0,-.39f,.043f,.243f,.056f,.371f);
            });
        }
    }

    public void Pose(Vector3 feet,Quaternion facing,bool holding,bool seated,float dt,float clock)
    {
        float travel=Vector3.ProjectOnPlane(feet-previous,Vector3.up).magnitude;
        previous=feet;
        stride=Mathf.MoveTowards(stride,travel>.001f && travel<.5f && !seated ? 1:0,dt*8);
        bool waiter=!guest&&!manager&&!chef;
        step+=Mathf.Min(.14f,travel)*(waiter?5.6f:manager?4.3f:4.7f);
        sit=Mathf.MoveTowards(sit,seated?1:0,dt*5);
        carry=Mathf.MoveTowards(carry,holding?1:0,dt*10);
        float wave=Mathf.Sin(step)*stride;
        Root.SetPositionAndRotation(feet+Vector3.up*(.036f*Mathf.Abs(wave)+sit*.126f),facing);
        torso.localRotation=Quaternion.Euler(5*stride*(1-carry)+7*sit,3*wave,0);
        if(notebook)notebook.gameObject.SetActive(carry<.1f);
        bool cue=chef && SignalReceiver.Instance && SignalReceiver.Instance.Lit;
        attention=Mathf.MoveTowards(attention,cue?1:0,dt*6);
        float look=Mathf.Sin(clock*(waiter?1.1f:1.85f))*(chef?13:waiter?10:6);
        float gesture=manager?Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Sin(clock*2.1f)-.45f)*2))*(1-stride):0;
        head.localRotation=Quaternion.Euler(chef?8+5*carry-18*attention:manager?5-7*gesture:guest?3:0,
            look*(1-attention),waiter?4*Mathf.Sin(clock*1.4f):2*wave);
        for(int i=0;i<2;i++)
        {
            int sign=i*2-1;
            float swing=sign*wave;
            legs[i].localRotation=Quaternion.Euler(31*swing-88*sit,0,0);
            knees[i].localRotation=Quaternion.Euler(24*Mathf.Max(0,swing)+90*sit,0,0);
            float arm=guest?-36*sit:manager&&i==1?-29:chef?-14:-6;
            float bend=guest?-19:chef?-31:-18;
            float arc=chef?16:25;
            if(waiter && i==1){arm=-27-12*stride; bend=-29; arc=6;}
            if(manager && i==0){arm=-20; bend=-72; arc=5;}
            if(manager && i==1){arm=-18-36*gesture; bend=-28-10*gesture;}
            arms[i].localRotation=Quaternion.Euler(Mathf.Lerp(arm-arc*swing,-49,carry),0,sign*Mathf.Lerp(5+gesture*9,-19,carry));
            elbows[i].localRotation=Quaternion.Euler(Mathf.Lerp(bend,-42,carry),0,0);
        }
    }
}
