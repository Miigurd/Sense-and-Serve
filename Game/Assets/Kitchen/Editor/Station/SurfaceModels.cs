using UnityEngine;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    internal sealed partial class StationMaker
    {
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
                        Block(pork?Red:Wine,x,.011f,z,i<cuts?.062f:.0725f,.022f,.144f);
                        Block(pork?Peach:Coral,x,.024f,z,i<cuts?.061f:.0725f,.005f,.136f);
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
                    if(j>=4) skin=pork?Wine:Dark;
                    if(j>=6) skin=Ink;
                    for(int i=-1;i<=1;i++)
                    {
                        float z=i*.031f,x=i==0?.005f:-.004f;
                        float y=.013f+i*.002f;
                        if(pork)
                        {
                            Oval(j>=5?Ink:Wine,x,0,z,.094f,.037f,y,8);
                            Oval(skin,x,y,z,.09f,.034f,.006f,8,.85f);
                        }
                        else
                        {
                            Block(skin,x,y*.5f,z,.064f,y,.024f,0,5*i);
                            Block(j<5?skin:Ink,x-.038f,y*.86f,z+.003f,.024f,.012f,.023f,0,22,-28);
                            Block(skin,x+.036f,y*.84f,z+.004f,.018f,.013f,.02f,0,-18,24);
                        }
                        Block(j>=5?Dark:j<2?Peach:pork?Coral:Crust,x-.009f,y+(pork?.007f:.001f),z,.026f,.003f,.006f,0,i*9);
                        for(int k=0;k<j-1;k++)
                            Block(j>=4?Ink:Dark,x+.024f-.012f*k,y+(pork?.008f:.003f),z-.005f,.005f,.002f,.012f,0,24);
                    }
                    End();
                    if(m!=0) continue;
                    Begin(tools,"Egg"+stage);
                    Oval(j>=5?Dark:Crust,0,0,0,.108f,.10f,.005f,10);
                    Oval(j==0?Mist:j<4?White:j==4?Cream:j==5?Crust:Sear,0,.005f,0,.104f,.096f,.006f,10,.88f);
                    float dome=j<4?.018f:.009f;
                    Disk(j>=5?Beef:j==4?Sun:Gold,0,.011f,0,.05f,dome,10,j<4?.62f:.88f);
                    if(j<4) Block(Cream,.006f,.012f+dome,0,.009f,.002f,.013f);
                    End();
                }
            }
            Begin(tools,"Knife");
            Block(Steel,0,.023f,0,.005f,.046f,.165f);
            Block(White,0,.045f,0,.007f,.005f,.165f);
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
