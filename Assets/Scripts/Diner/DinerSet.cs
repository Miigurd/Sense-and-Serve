using UnityEngine;
using static PaintedMesh;

// Positions are surveyed Level 1 contacts. The simulation owns every collider and anchor.
internal static class DinerSet
{
    public static void Room(PaintedMesh m)
    {
        m.Box(Dark,0,-.075f,0,14.14f,.12f,18.1f);
        for(int i=0;i<14;i++)for(int j=0;j<18;j++)
        {
            bool kitchen=j>=13;
            int tile=(i+j)%2==0 ? (kitchen?0xA9C9B7:0xC77E65) : (kitchen?0xDBE4CE:0xF6D8B0);
            m.Box(tile,i-6.5f,-.012f,j-8.5f,.992f,.035f,.992f,.006f);
        }
        m.Box(0x233D43,0,-.24f,0,80,.12f,80);
        m.Box(Wood,0,.28f,9.15f,14.3f,.56f,.3f);
        m.Box(Teal,0,.53f,9.12f,14.25f,.12f,.33f);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*7.15f;
            m.Box(Paper,x,1.75f,0,.3f,3.5f,18);
            m.Box(Teal,side*6.98f,.7f,0,.07f,1.4f,18);
            m.Box(Oak,side*6.94f,1.42f,0,.13f,.095f,18);
            m.Box(Dark,side*7.1f,3.5f,0,.41f,.12f,18.32f);
            m.Box(Pine,side*4.25f,1.75f,-9.15f,5.5f,3.5f,.3f);
            for(int i=-3;i<=3;i++)
            {
                m.Box(Wood,side*6.92f,2.41f,i*2.5f,.14f,2.04f,.105f);
                m.Box(Wood,side*6.92f,.67f,i*2.5f,.14f,1.3f,.105f);
            }
            for(int i=-2;i<=2;i++)
            {
                float z=i*2.5f-1.25f;
                m.Box(Dark,side*6.957f,2.36f,z,.13f,1.46f,1.97f);
                for(int k=-1;k<=1;k++)
                    m.Box(0xBCDCD4,side*6.88f,2.36f,z+k*.59f,.055f,1.29f,.53f);
            }
        }
        for(int i=0;i<3;i++)Dining(m,-2.903f+i*3.804f,-2.71f,i+1);
        // Cold cabinet, prep stand and lidded bin retain the original footprints.
        m.Box(Teal,-6,1.28f,8.22f,1.97f,2.56f,1.52f,.115f);
        for(int i=0;i<2;i++)
        {
            m.Box(Paper,-6,i==0?.85f:2.1f,7.45f,1.91f,i==0?1.55f:.87f,.19f,.08f);
            m.Box(Pine,-5.32f,1.31f+i*.65f,7.31f,.09f,.41f,.105f,.035f);
        }
        m.Box(Gold,-6,1.635f,7.38f,1.83f,.035f,.08f);
        m.Tin(Teal,-6.42f,2.596f,8,.45f,.08f);
        m.Box(Pine,5.8f,.41f,6.2f,1.09f,.82f,.61f);
        m.Box(Oak,5.8f,.82f,6.2f,1.14f,.08f,.67f);
        m.Tin(Pine,6.48f,.67f,8.45f,.8f,1.34f,1.12f);
        m.Tin(Steel,6.48f,1.38f,8.45f,.94f,.12f);
        m.Box(Pine,6.48f,1.48f,8.45f,.29f,.09f,.1f);
        // Runner at the entrance and brass edging on the open side of the kitchen.
        m.Box(Pine,0,.013f,-8,2.67f,.012f,1.69f);
        for(int j=-1;j<=1;j+=2)m.Box(Gold,0,.021f,-8+j*.73f,2.47f,.01f,.04f);
        m.Box(Gold,0,.618f,9.12f,14.2f,.052f,.33f);
        Plant(m,-6.11f,-2.8f);Plant(m,6.04f,7.46f);
        for(int i=0;i<4;i++)Supply(m,-3.6f+i*2.4f,i);
        Counter(m,-1.71f,2,9,.77f);
        m.Box(Teal,0,.8f,2,1.37f,.05f,.94f);
        Bell(m,.43f,.825f,2);
        m.Box(Paper,-.39f,.845f,2,.33f,.04f,.45f,.02f,11);
        for(int i=-1;i<=1;i++)m.Box(Ink,-.39f,.87f,2+i*.08f,.215f,.012f,.022f,.003f,11);
        Counter(m,0,4.5f,4.78f,.85f);
        m.Box(Wood,-1.6f,.862f,4.5f,1.06f,.035f,.67f);
        m.Box(Gold,0,.884f,4.5f,1.47f,.07f,.83f);
        m.Box(Pine,0,.94f,4.5f,1.38f,.05f,.77f);
        Bell(m,.54f,.97f,4.5f);
        m.Box(Teal,6,.48f,3,1.18f,.91f,.56f);
        m.Box(Gold,6,.885f,3,1.23f,.041f,.61f);
        m.Tin(Ink,1.6f,.91f,4.5f,.73f,.12f);
        m.Tin(Steel,1.6f,.992f,4.5f,.64f,.07f);
        m.Tin(Pine,1.6f,1.03f,4.5f,.55f,.02f);
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*4.2f;
            Counter(m,x,4.5f,1.8f,.8f);
            m.Box(Ink,x,.805f,4.5f,1.82f,.06f,.86f);
            for(int i=-1;i<=1;i+=2)
            {
                float a=x+i*.45f;
                m.Tin(Steel,a,.84f,4.5f,.78f,.02f);
                m.Tin(Ink,a,.86f,4.5f,.65f,.02f);
                m.Tin(Wood,a,.871f,4.5f,.48f,.01f);
                m.Tin(Dark,a,.879f,4.5f,.4f,.01f);
                for(int j=-1;j<=1;j+=2)
                    m.Bar(Gold,new(a+.16f*j,.53f,4.04f),new(a+.16f*j,.53f,3.96f),.106f);
            }
        }
    }

    public static void BackWall(PaintedMesh m)
    {
        m.Box(Paper,0,1.75f,9.15f,14.3f,3.5f,.3f);
        m.Box(Pine,0,.66f,8.98f,14.1f,1.32f,.06f);
        m.Box(Oak,5.42f,2.06f,8.66f,2.84f,.12f,.66f);
        for(int i=0;i<5;i++)
        {
            float x=4.35f+i*.52f;
            m.Tin(Paper,x,2.33f,8.61f,.39f,.42f);
            m.Tin(i%2==0?Teal:Red,x,2.57f,8.61f,.41f,.08f);
        }
        // Striped fabric valance above the enamel splashback.
        for(int i=0;i<28;i++)
        {
            float x=i*.5f-6.75f;
            int c=i%2==0?Red:Paper;
            m.Box(c,x,3.42f,8.61f,.502f,.14f,.88f);
            m.Box(c,x,3.28f,8.21f,.502f,.34f,.12f);
            m.Round(c,x,3.11f,8.21f,.5f,.32f,.118f);
            m.Box(i%2==0?Mint:0x9AC6AC,x,1.75f,8.96f,.49f,.84f,.12f);
        }
        m.Box(Oak,0,2.16f,8.83f,14,.09f,.32f);
        for(int i=-1;i<=1;i++)
        {
            float x=i*3.2f;
            m.Box(Dark,x,2.61f,8.9f,2.34f,.78f,.12f);
            m.Box(Pine,x,2.61f,8.82f,2.22f,.66f,.08f);
            for(int j=-1;j<=1;j++)
            {
                m.Box(Paper,x-.21f,2.6f+j*.16f,8.77f,1.18f-.22f*j,.037f,.02f);
                m.Box(Gold,x+.77f,2.6f+j*.16f,8.77f,.22f,.047f,.02f);
            }
        }
    }

    static void Counter(PaintedMesh m,float x,float z,float width,float h)
    {
        m.Box(Dark,x,.1f,z,width-.11f,.18f,.72f);
        m.Box(Teal,x,h*.5f,z,width-.04f,h-.1f,.8f);
        m.Box(Gold,x,h-.16f,z,width,.045f,.84f);
        m.Box(Paper,x,h-.055f,z,width+.025f,.11f,.94f,.04f);
        int count=Mathf.RoundToInt(width/.78f);
        for(int j=1;j<count;j++)m.Box(Pine,x-width*.5f+width*j/count,h*.48f,z,.025f,h-.34f,.818f);
    }

    static void Bell(PaintedMesh m,float x,float y,float z)
    {
        m.Tin(Dark,x,y+.035f,z,.39f,.07f);
        m.Tin(Gold,x,y+.083f,z,.36f,.043f);
        m.Round(0xF6BF5C,x,y+.112f,z,.31f,.23f,.31f);
        m.Tin(Dark,x,y+.235f,z,.04f,.064f);
        m.Tin(Gold,x,y+.274f,z,.12f,.038f);
    }

    static void Dining(PaintedMesh m,float x,float z,int number)
    {
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            m.Box(Dark,x+a*.74f,.47f,z+b*.36f,.14f,.91f,.14f);
        m.Box(Wood,x,.83f,z,1.77f,.17f,.92f);
        m.Box(Oak,x,.95f,z,1.88f,.116f,1.02f,.05f);
        m.Box(Paper,x,1.009f,z,.88f,.012f,.78f);
        m.Box(Teal,x+.66f,1.153f,z,.38f,.3f,.12f);
        for(int i=0;i<number;i++)m.Box(Paper,x+.66f+.09f*(i-(number-1)*.5f),1.153f,z,.05f,.17f,.134f);
        m.Tin(Red,x-.72f,1.12f,z,.136f,.23f);
        m.Tin(Gold,x-.72f,1.273f,z,.075f,.082f,.45f);
        m.Tin(Dark,x,.09f,z-.95f,.52f,.12f);
        m.Tin(Wood,x,.345f,z-.95f,.18f,.55f);
        m.Tin(Teal,x,.639f,z-.95f,.74f,.11f);
        m.Tin(Mint,x,.702f,z-.95f,.69f,.045f);
    }

    static void Supply(PaintedMesh m,float x,int id)
    {
        m.Box(Wood,x,.35f,7,1.22f,.7f,1);
        m.Box(Dark,x,.73f,7,1.16f,.08f,.93f);
        for(int s=-1;s<=1;s+=2)
        {
            m.Box(Oak,x+s*.6f,.705f,7,.08f,.3f,1.04f);
            m.Box(Oak,x,.705f,7+s*.48f,1.16f,.3f,.08f);
        }
        m.Box(Pine,x,.456f,6.47f,.64f,.23f,.04f);
        for(int j=0;j<=id;j++)m.Box(Paper,x+.1f*(j-.5f*id),.456f,6.44f,.05f,.115f,.02f);
        if(id==3)for(int j=0;j<4;j++)Plate(m,x,.79f+j*.058f,7);
        else for(int j=0;j<6;j++)m.Round(id==0?0x7F3028:id==1?0xD98161:0xD65542,
            x+(j%3-1)*.311f,.873f,7+(j/3-.5f)*.35f,.32f,.21f,.37f,16*j);
    }

    static void Plant(PaintedMesh m,float x,float z)
    {
        m.Tin(Red,x,.34f,z,.56f,.68f,1.4f);
        m.Tin(Wood,x,.65f,z,.85f,.11f);
        for(int i=0;i<9;i++)
        {
            var t=2.4f*i;
            var tip=new Vector3(x+Mathf.Cos(t)*.45f,1.22f+.25f*Mathf.Cos(t*3),z+Mathf.Sin(t)*.45f);
            m.Bar(i%2==0?0x438259:0x74A055,new(x,.65f,z),tip,.21f,.25f);
        }
    }

    public static void Plate(PaintedMesh m,float x,float y,float z)
    {
        m.Tin(Paper,x,y+.02f,z,.62f,.04f,1.12f,32);
        m.Tin(Teal,x,y+.042f,z,.7f,.013f,1,32);
        m.Tin(Gold,x,y+.05f,z,.659f,.01f,1,32);
        m.Tin(Milk,x,y+.055f,z,.634f,.009f,1,32);
    }

    public static void Food(PaintedMesh m,string name)
    {
        if(name=="EmptyPlate"){ Plate(m,0,0,0); return; }
        bool plated=name.StartsWith("Plated");
        bool burnt=name.StartsWith("Ash");
        if(plated) Plate(m,0,0,0);
        float y=plated?.105f:.052f;
        const int charred=0x30252A, crack=0x95817A;

        switch(name)
        {
            case "GroundMeat":
                // A loose mound keeps the filling distinct from rolled wrappers.
                for(int i=0;i<12;i++)
                {
                    float r=i<8?.124f:.059f;
                    m.Round(i%2==0?0xC45548:0xED8D74,r*Mathf.Cos(i*2.4f),i<8?.045f:.105f,
                        r*Mathf.Sin(i*2.4f),.15f,.094f,.102f,37*i,8);
                }
                return;
            case "BeefStrips":
                // Long, uncured ribbons with a fat seam.
                for(int i=-1;i<=1;i++)
                {
                    m.Box(0xAC3541,0,.039f,.116f*i,.42f,.076f,.105f,.022f,i*7);
                    m.Box(0xFFCEC1,0,.078f,.116f*i+.026f,.37f,.012f,.024f,.005f,i*7);
                }
                return;
            case "PorkSlices":
                // Two broad overlapping cuts with a pale rind.
                for(int i=-1;i<=1;i+=2)
                {
                    m.Round(0xF18179,i*.083f,.058f+i*.023f,0,.264f,.071f,.39f,i*19);
                    m.Round(0xFFD9B8,i*.183f,.072f+i*.023f,-.034f,.057f,.048f,.24f,i*19);
                }
                return;
        }

        if(name.Contains("Tapa") || name=="AshStrips")
        {
            if(plated)
            {
                m.Round(Milk,.151f,y,.015f,.236f,.15f,.328f);
                for(int j=0;j<9;j++)m.Round(Paper,.15f+.058f*Mathf.Cos(j*2.4f),y+.067f,.017f+.087f*Mathf.Sin(j*2.4f),.033f,.016f,.057f,j*31,7);
            }
            for(int j=-2;j<=2;j++)
            {
                float x=plated?-.088f+.004f*j*j:j*.014f;
                float z=(plated?.071f:.085f)*j;
                m.Round(burnt?charred:0x753427,x,y+.006f*j,z,plated?.253f:.318f,.078f,.077f,j*10);
                m.Box(burnt?crack:0xD98643,x,y+.006f*j+.031f,z,.124f,.012f,.018f,.004f,j*10);
            }
        }
        else if(name.Contains("Lumpia") || name=="AshRolls")
        {
            for(int j=-1;j<=1;j+=2)
            {
                m.Bar(burnt?charred:Gold,new(-.18f,.068f,.088f*j),new(.18f,.068f,.088f*j),.136f);
                m.Box(burnt?crack:Oak,.05f*j,.134f,.088f*j,.024f,.01f,.059f,.004f,-22);
            }
        }
        else if(name.Contains("Tocino") || name=="AshSlices")
        {
            for(int j=-1;j<=1;j++)
            {
                float x=j*(plated?.11f:.135f);
                float z=plated?.058f:0;
                m.Round(burnt?charred:j==0?0xAD3822:0xCD512F,x,y+.014f*j,z,.192f,.094f,plated?.29f:.353f,-24);
                for(int k=-1;k<=1;k++)
                    m.Box(burnt?crack:0xFFAE50,x-.022f*k,y+.014f*j+.042f,z+.05f*k,.096f,.012f,.021f,.005f,-24);
            }
            if(plated)
                for(int i=-1;i<=1;i++)
                {
                    m.Tin(Pine,.095f*i,.076f,-.162f,.119f,.028f);
                    m.Tin(0xCCDC87,.095f*i,.092f,-.162f,.092f,.009f);
                }
        }
        if(burnt || name=="BurntAsh")
            for(int j=0;j<8;j++)
                m.Round(j%2==0?Ink:crack,.208f*Mathf.Sin(j),.022f,.205f*Mathf.Cos(j),.063f,.045f,.051f,27*j,6);
    }
}
