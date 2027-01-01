using UnityEngine;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    internal sealed partial class StationMaker
    {
        void ServiceRoom(Transform root)
        {
            var service=Node(root,"Service");
            service.gameObject.SetActive(false);
            SurfaceModels(service);
            Street(service,-1);
            Street(service,1);
            BackBar(service);
            Begin(service,"Terrazzo");
            Block(Pine,0,-.054f,.1f,8.8f,.1f,6.6f);
            for(int x=-9;x<=9;x++)
                for(int z=-7;z<=7;z++)
                    Block((x+z)%2==0?Mist:Steel,x*.46f,-.025f,.1f+z*.44f,.457f,.05f,.437f);
            End();
            Begin(service,"Silogan walls");
            Block(Paper,0,3.15f,.1f,9,.15f,6.8f);
            Block(Mint,0,1.55f,-3.25f,9,3.1f,.2f);
            Block(Teal,0,.54f,-3.13f,9,1.08f,.06f);
            Block(Paper,0,1.1f,-3.12f,9,.04f,.09f);
            Block(Pine,0,1.16f,-3.07f,1.32f,2.32f,.115f);
            Block(Jade,0,1.11f,-2.999f,1.16f,2.22f,.04f);
            Block(Navy,0,1.61f,-2.97f,.59f,.57f,.04f);
            Block(Mist,0,1.61f,-2.94f,.51f,.49f,.036f);
            Block(Steel,.43f,1,-2.94f,.06f,.31f,.068f);
            Block(Mint,0,1.55f,3.51f,9,3.1f,.18f);
            Block(Jade,0,.55f,3.39f,9,1.1f,.07f);
            Block(Teal,0,1.1f,3.35f,9,.06f,.06f);
            Block(Navy,0,.095f,3.345f,9,.19f,.08f);
            for(int k=-1;k<=1;k+=2)
            {
                Block(Mint,4.44f*k,2.03f,.1f,.16f,2.1f,6.65f);
                Block(Pine,4.337f*k,1.94f,.1f,.06f,1.21f,4.86f);
                Block(Cream,4.30f*k,1.94f,.1f,.025f,1.08f,4.74f);
                if(k<0) for(int j=-1;j<=1;j++) Block(Teal,4.15f*k,1.94f,.1f+j*1.2f,.055f,1.17f,.075f);
                Block(Beef,0,2.994f,1.56f*k,8.8f,.15f,.14f);
                Block(Steel,k*1.5f,3.015f,0,.43f,.12f,1.53f);
                Block(White,k*1.5f,2.947f,0,.39f,.025f,1.49f);
                Block(Pine,4.43f*k,.54f,.1f,.16f,1.08f,6.6f);
                Block(Paper,4.43f*k,1.08f,.1f,.19f,.04f,6.6f);
                Block(Beef,1.57f*k,1.57f,3.32f,.11f,3.14f,.18f);
            }
            for(int x=-5;x<=5;x++) for(int y=0;y<4;y++)
                Block(Paper,x*.26f,1.27f+y*.26f,3.36f,.256f,.256f,.04f);
            End();
            for(int i=0;i<4;i++)
            {
                var p=KitchenFloor.Counters[i];
                Begin(service,"Counter "+i,V(p.x,0,p.y));
                Cabinet(i);
                Block(Pine,0,.43f,0,1.87f,.86f,.62f);
                for(int x=-5;x<=5;x++) for(int y=0;y<4;y++)
                    Block(y==3?Jade:Teal,x*.168f,.16f+y*.176f,-.312f,.164f,.172f,.01f);
                Block(Paper,0,.808f,0,1.90f,.076f,.65f);
                Block(Blue,0,.83f,0,1.902f,.024f,.652f);
                Block(Blue,0,.798f,0,1.902f,.007f,.652f);
                Block(Steel,0,.862f,0,1.9f,.036f,.65f);
                if(i<3)
                {
                    int accent=i==0?Coral:i==1?Gold:Mint;
                    Block(Navy,0,.004f,.83f,1.38f,.008f,.89f);
                    Block(accent,0,.01f,1.19f,1.25f,.008f,.043f);
                    for(int j=0;j<=i;j++) Block(accent,(j-i*.5f)*.133f,.01f,1.052f,.073f,.008f,.14f);
                }
                else
                {
                    for(int j=-1;j<=1;j+=2)
                    {
                        Block(Pine,.48f*j,.883f,0,.78f,.006f,.488f);
                        Block(Mist,.48f*j,.889f,0,.74f,.006f,.448f);
                    }
                }
                End();
            }
            Begin(service,"Store");
            for(int k=0;k<2;k++)
            {
                float x=-.715f+k*.36f;
                for(int j=-1;j<=1;j+=2)
                {
                    Block(Navy,x+j*.14f,.98f,0,.022f,.051f,.354f);
                    Block(Mist,x+j*.14f,1.008f,0,.025f,.012f,.361f);
                }
                Block(Blue,x,.936f,0,.32f,.112f,.36f);
                Block(Paper,x,.998f,0,.331f,.021f,.37f);
                Block(k==0?Beef:Coral,x,.955f,.184f,.165f,.046f,.012f);
            }
            End().localPosition=V(-2.75f,0);
            Begin(service,"Egg cup");
            Disk(Paper,0,0,0,.064f,.049f,10,1.4f);
            Disk(Blue,0,.049f,0,.093f,.007f,10);
            Disk(Cream,0,.056f,0,.082f,.002f,10);
            Disk(Gold,0,.058f,0,.045f,.01f,10,.72f);
            End().gameObject.SetActive(false);
            for(int i=0;i<2;i++)
            {
                Meat(service,i==1,V(-3.465f+i*.36f,1.009f),1.83f,true);
                Begin(service,"Pan docks "+i);
                float x=i==0?-.70f:.70f;
                Block(Blue,x,.885f,1.412f,.407f,.01f,.308f);
                Block(Pine,x,.885f,1.748f,.407f,.01f,.308f);
                for(int j=0;j<=i;j++)
                    Block(Sun,x-.03f+j*.06f,.891f,1.412f,.022f,.002f,.14f);
                Block(Mint,x,.891f,1.748f,.15f,.002f,.024f);
                End();
            }
        }
    }
}
