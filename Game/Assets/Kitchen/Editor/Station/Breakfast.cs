using UnityEngine;

namespace Kitchen.Editor
{
    internal sealed partial class StationMaker
    {
        void Worktop(Transform room)
        {
            foreach(int side in new[]{-1,1})
            {
                Begin(room,side<0?"Left":"Right",V(.26f*side,.928f));
                Band(Ink,V(0,0),V(0,.046f),.231f,.231f,.30f,.30f,12,false);
                Disk(Ink,0,0,0,.231f,.006f);
                Disk(Navy,0,.006f,0,.22f,.004f);
                Band(Ink,V(0,.01f),V(0,.046f),.22f,.22f,.282f,.282f,12,false,true);
                Band(Steel,V(0,.046f),V(0,.046f),.282f,.282f,.30f,.30f,12,false);
                Block(Steel,0,.04f,.169f,.039f,.021f,.067f);
                Block(Ink,0,.046f,.266f,.035f,.035f,.148f);
                Block(Beef,0,.046f,.202f,.038f,.038f,.018f);
                var pan=End();
                Node(pan,"Grip",V(0,.046f,.273f));
                Meat(pan,side>0,V(0,.011f),1.41f);
                Node(room,side<0?"Left place":"Right place",pan.localPosition);
            }
            Begin(room,"Tray",V(-.809f,.88f,0));
            Block(Steel,0,.009f,0,.38f,.018f,.28f);
            foreach(int k in new[]{-1,1})
            {
                Block(Mist,k*.184f,.025f,0,.012f,.03f,.28f);
                Block(Mist,0,.025f,k*.134f,.36f,.03f,.012f);
            }
            var tray=End();
            Node(tray,"Receive",V(0,.018f));
            Node(tray,"Grip",V(0,.032f,.134f));
            Meat(tray,false,V(-.079f,.018f),1.13f,true);
            Meat(tray,true,V(.079f,.018f),1.13f,true);
            Begin(room,"Bell",V(.549f,.88f,.176f));
            Disk(Ink,0,0,0,.11f,.013f);
            Disk(Gold,0,.013f,0,.104f,.028f,12,.83f);
            Disk(Sun,0,.041f,0,.086f,.013f,12,.51f);
            var bell=End();
            Begin(bell,"Button",V(0,.054f));
            Disk(Sear,0,-.009f,0,.012f,.022f,8);
            Disk(Red,0,.013f,0,.035f,.009f,8);
            End();
            Begin(room,"Plate",V(.777f,.88f,0));
            Disk(Steel,0,0,0,.215f,.007f,16);
            Disk(Paper,0,.007f,0,.22f,.006f,16);
            Band(Cream,V(0,.007f),V(0,.03f),.215f,.215f,.28f,.28f,16,false);
            Band(Paper,V(0,.013f),V(0,.028f),.218f,.218f,.274f,.274f,16,false,true);
            Band(Blue,V(0,.03f),V(0,.03f),.264f,.264f,.28f,.28f,16,false);
            Band(Blue,V(0,.022f),V(0,.024f),.246f,.246f,.252f,.252f,16,false,true);
            var plate=End();
            for(int k=0;k<2;k++)
            {
                Begin(plate,k==0?"First scoop":"Second scoop");
                float x=-.046f+k*.092f;
                Disk(Rice,x,.013f,.052f,.085f,.034f,10,.84f);
                Disk(Paper,x,.047f,.052f,.0714f,.012f,10,.61f);
                for(int i=0;i<6;i++)
                {
                    float a=i*1.0472f+k;
                    Block(i%3==0?Rice:White,x+.023f*Mathf.Cos(a),.058f,.052f+.023f*Mathf.Sin(a),.007f,.005f,.011f,0,37*i);
                }
                for(int j=-1;j<=1;j++) Block(j==0?Beef:Crust,x+j*.008f,.06f,.052f+j*j*.008f,.005f,.002f,.009f,0,j*34);
                End();
            }
            Begin(plate,"Egg");
            Oval(Crust,-.053f,.013f,-.038f,.116f,.106f,.006f,10);
            Oval(White,-.054f,.019f,-.038f,.114f,.103f,.006f,10,.9f);
            Disk(Gold,-.056f,.025f,-.035f,.056f,.018f,10,.62f);
            Oval(Sun,-.063f,.0432f,-.04f,.015f,.009f,.001f,6);
            End();
            Node(plate,"Place",V(.054f,.014f,-.039f));
            Meat(plate,true,V(.054f,.014f,-.039f),.91f);
            Meat(plate,false,V(.054f,.014f,-.039f),.91f).gameObject.SetActive(false);
            Begin(room,"Board");
            for(int j=-2;j<=2;j++)
                Block(j%2==0?Crust:Beef,-1.215f+j*.069f,.913f,0,.069f,.01f,.486f);
            Block(Sear,-1.215f,.898f,.246f,.122f,.017f,.006f);
            Block(Crust,-1.215f,.894f,0,.349f,.028f,.49f);
            for(int i=0;i<3;i++) Block(Beef,-1.28f+i*.063f,.919f,.13f,.006f,.002f,.082f);
            End();
            Begin(room,"Paddle");
            Oval(Cream,1.045f,.88f,-.108f,.091f,.127f,.014f);
            Block(Cream,1.045f,.889f,.055f,.029f,.018f,.218f);
            End();
            Begin(room,"Rice cooker");
            Disk(Navy,1.26f,.88f,0,.26f,.051f);
            Disk(Paper,1.26f,.931f,0,.307f,.185f);
            Disk(Steel,1.26f,1.116f,0,.323f,.031f,12,.78f);
            Block(Ink,1.26f,1.16f,0,.108f,.027f,.036f);
            foreach(int k in new[]{-1,1})
            {
                Block(Navy,1.26f+.163f*k,1.077f,0,.06f,.034f,.107f);
                Disk(Blue,1.26f,1.058f+k*.011f,0,.311f,k==1?.012f:.005f);
            }
            Disk(Ink,1.313f,1.147f,-.069f,.027f,.004f);
            Block(Blue,1.26f,.989f,-.15f,.09f,.079f,.018f);
            Block(Navy,1.26f,.997f,.15f,.091f,.081f,.02f);
            Block(Gold,1.26f,1.018f,.163f,.021f,.012f,.01f);
            Block(Mist,1.26f,.986f,.171f,.06f,.018f,.027f);
            Block(Coral,1.26f,.989f,-.165f,.055f,.021f,.015f);
            End();
        }

        Transform Meat(Transform parent,bool pork,Vector3 pos,float scale,bool raw=false)
        {
            Begin(parent,pork?"Tocino":"Tapa",pos);
            for(int i=-1;i<=1;i++)
            {
                float z=i*.032f,x=i==0?.006f:-.005f,y=.011f-.003f*i;
                if(pork)
                {
                    Oval(raw?Paper:Gold,x+.006f,y+.002f,z+.014f,.055f,.009f,.005f,6);
                    Oval(raw?Coral:Wine,x,0,z,.091f,.039f,y,7);
                    Oval(raw?Peach:Red,x,y,z,.088f,.036f,.006f,7,.79f);
                    Block(raw?Rice:Coral,x-.009f,y+.006f,z,.027f,.002f,.006f,0,i*12);
                    if(!raw) Block(Sear,x+.026f,y+.006f,z-.003f,.009f,.002f,.008f);
                }
                else
                {
                    Block(raw?Wine:Sear,x,.008f,z,.056f,.016f,.022f,0,i*6);
                    Block(raw?Red:Beef,x-.038f,.012f,z+.005f,.035f,.012f,.022f,0,24,raw?0:-23);
                    Block(raw?Red:Crust,x+.034f,.012f,z+.004f,.023f,.012f,.02f,0,-20,raw?0:29);
                    Block(raw?Peach:Beef,x,.016f,z,.039f,.002f,.008f,0,i*6);
                }
            }
            var t=End();
            t.localScale=Vector3.one*scale;
            return t;
        }
    }
}
