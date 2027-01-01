using UnityEngine;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    internal sealed partial class StationMaker
    {
        // Glaze, grill marks and garlic sit flush with the top facets.
        void Fleck(int c,float x,float y,float z,float width,float depth,float yaw=0)
        {
            var center=V(x,y,z);
            var rot=Quaternion.Euler(0,yaw,0);
            var u=rot*V(width*.5f,0);
            var v=rot*V(0,0,depth*.5f);
            Face(c,Vector3.up,center-u-v,center+u-v,center+u+v,center-u+v);
        }

        void FriedEdge(int j)
        {
            int crust=j>=5?Dark:j<2?Paper:Crust;
            int surface=j==0?Mist:j<4?White:j==4?Cream:j==5?Crust:Sear;
            Vector3 Edge(int i)
            {
                float a=i*Mathf.PI/9;
                float r=.052f+.004f*Mathf.Cos(7*a)+.002f*Mathf.Sin(3*a);
                return V(r*Mathf.Cos(a),0,r*.93f*Mathf.Sin(a));
            }
            for(int i=0;i<18;i++)
            {
                Vector3 a=Edge(i),b=Edge((i+1)%18);
                var u=a+Vector3.up*.005f;
                var v=b+Vector3.up*.005f;
                var p=a*.89f+Vector3.up*.011f;
                var q=b*.89f+Vector3.up*.011f;
                Face(crust,a+b,a,b,v,u);
                Face(surface,Vector3.up,u,v,q,p);
                Face(surface,Vector3.up,p,q,Vector3.up*.011f);
            }
        }

        void SurfaceModels(Transform service)
        {
            var tools=Node(service,"Tools");
            tools.gameObject.SetActive(false);
            for(int m=0;m<2;m++)
            {
                bool pork=m==1;
                for(int cuts=0;cuts<3;cuts++)
                {
                    Begin(tools,"Board "+m+cuts);
                    for(int i=0;i<4;i++)
                    {
                        float x=(1.5f-i)*.0725f, z=i<cuts?-.015f:0;
                        // Cut edges pull apart. Keep the guide on the scoring plane.
                        float width=i<cuts?.061f:.0725f;
                        Block(pork?Red:Wine,x,.011f,z,width,.022f,.144f);
                        Block(pork?Peach:Coral,x,.024f,z,i<cuts?.061f:.0725f,.005f,.136f);
                        Block(pork?Rice:Wine,x-.005f,.027f,z+.028f,width*.73f,.003f,.008f,0,i*11-18);
                        Block(pork?Paper:Peach,x,.027f,z-.04f,.059f,.002f,.011f,0,i*7-9);
                        if(i>cuts) Block(i==cuts+1?Sun:Mist,x+.03625f,.03f,0,.008f,.004f,.175f);
                    }
                    End();
                }
                for(int j=0;j<=6;j++)
                {
                    var stage=(Stage)j;
                    Begin(tools,((MainDish)m).ToString()+stage);
                    int skin=pork?Peach:Coral;
                    if(j>=1) skin=pork?Coral:Beef;
                    if(j>=2) skin=pork?Red:Sear;
                    if(j>=4) skin=pork?Wine:Beef;
                    if(j==5) skin=Dark;
                    if(j>=6) skin=Ink;
                    for(int i=-1;i<=1;i++)
                    {
                        float z=i*.031f,x=i==0?.005f:-.004f;
                        float y=.012f+i*.002f+.001f*Mathf.Min(j,3);
                        float curl=.002f*Mathf.Min(j,4);
                        z+=.002f*i*i;
                        if(pork)
                        {
                            Oval(j>=5?Ink:Wine,x,0,z,.094f,.037f,y,8);
                            Oval(skin,x,y,z,.09f-.004f*i,.034f,.006f,8,.85f);
                            // A translucent fat edge shrinks into the glaze.
                            Oval(j<2?Rice:j<5?Coral:Sear,x+.008f,y+.003f,z+.012f,.052f,.009f,.004f,6,.71f);
                            if(j<5) Fleck(j<2?Paper:Peach,x-.019f,y+.007f,z-.006f,.015f,.004f,13);
                        }
                        else
                        {
                            Block(skin,x,y*.5f,z,.064f,y,.024f,0,5*i);
                            Block(j<5?skin:Ink,x-.038f,y*.79f+curl,z+.003f,.027f,.013f,.023f,0,22,-6-3500*curl);
                            Block(skin,x+.036f,y*.79f+curl,z+.004f,.023f,.013f,.02f,0,-18,6+3400*curl);
                        }
                        if(!pork && j>=2 && j<5)
                            Block(Gold,x-.026f,y+.006f,z-.003f,.008f,.005f,.006f,0,28);
                        Fleck(j>=5?Dark:j<2?Peach:pork?Coral:Crust,x-.009f,y+(pork?.007f:.001f),z,.026f,.006f,i*9);
                        for(int k=0;k<j-1;k++)
                            Fleck(j>=4?Ink:Dark,x+.024f-.012f*k,y+(pork?.009f:.004f),z-.005f,.005f,.012f,24);
                    }
                    End();
                    if(m!=0) continue;
                    Begin(tools,"Egg"+stage);
                    FriedEdge(j);
                    float dome=j==0?.011f:j<4?.018f:.009f;
                    Disk(j>=5?Beef:j==4?Sun:Gold,0,.011f,0,.05f,dome,10,j<4?.62f:.88f);
                    if(j==3) Oval(Sun,-.006f,.0292f,-.006f,.014f,.009f,.001f,6);
                    if(j<4) Block(Cream,.006f,.012f+dome,0,.009f,.002f,.013f);
                    End();
                }
            }
            Begin(tools,"Knife");
            Block(Steel,0,.023f,0,.005f,.046f,.165f);
            Block(White,0,.045f,0,.007f,.005f,.165f);
            Block(Mist,0,.017f,-.086f,.005f,.027f,.027f,-22);
            for(int j=0;j<2;j++) Block(Steel,0,.049f,.114f+.035f*j,.008f,.003f,.009f);
            Block(Navy,0,.037f,.124f,.021f,.024f,.089f);
            Block(Gold,0,.037f,.09f,.024f,.027f,.009f);
            End();
            Begin(tools,"Scale");
            Block(Pine,0,.012f,0,.317f,.024f,.31f);
            Block(Mist,0,.027f,-.045f,.297f,.009f,.187f);
            Block(Ink,0,.026f,.096f,.30f,.006f,.062f);
            for(int i=0;i<=8;i++) Block(Cream,(4-i)*.035f,.032f,.132f,.004f,.003f,.011f);
            End();
            Begin(tools,"Weight");
            Block(Mint,-.14f,0,0,.28f,.006f,.041f);
            End();
            Begin(tools,"Tick");
            Block(Sun,0,0,0,.008f,.011f,.069f);
            End();
            Begin(tools,"Lid");
            Block(Blue,0,.05f,0,.374f,.014f,.274f);
            Block(Paper,0,.058f,0,.349f,.005f,.249f);
            Block(Red,0,.062f,0,.049f,.003f,.264f);
            End();
            Begin(tools,"Aim");
            Band(Gold,V(0,0),V(0,0),.05f,.05f,.068f,.068f,10,false);
            End();
            Begin(tools,"Rim");
            for(int i=-1;i<=1;i++) Block(Blue,i*.078f,0,.098f-.027f*i*i,.026f,.003f,.012f);
            End();
            Begin(tools,"Fire");
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI/7;
                Disk(Flame,.129f*Mathf.Cos(a),0,.129f*Mathf.Sin(a),.024f,.047f,5,.16f);
            }
            End();
        }
    }
}
