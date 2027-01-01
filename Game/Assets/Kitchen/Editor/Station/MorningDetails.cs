using UnityEngine;

namespace Kitchen.Editor
{
    internal sealed partial class StationMaker
    {
        // Shallow relief inside the window reveals. Keep the walking volume clear.
        void Street(Transform service,int side)
        {
            Begin(service,side<0?"Banana garden":"Market eaves",V(4.286f*side,1.4f,.1f));
            if(side<0)
            {
                for(int i=-5;i<=5;i++)
                {
                    float x=i*.414f,h=.68f+.24f*Mathf.Sin(i*3.51f),s=i%2==0?.19f:-.22f;
                    int leaf=i%3==0?Teal:Jade;
                    var basePoint=V(x,0);
                    var heart=V(x+s*.6f,h*.67f,-.01f);
                    var tip=V(x+s,h);
                    Face(leaf,Vector3.back,basePoint,V(x-.16f,h*.5f),tip,heart);
                    Face(Mint,Vector3.back,basePoint,heart,tip,V(x+.18f,h*.44f));
                }
                for(int j=0;j<6;j++) Block(Teal,0,.05f+j*.178f,-.061f,4.74f,.034f,.147f,-18);
            }
            else
            {
                for(int i=-2;i<=2;i++)
                {
                    float x=i*.936f,y=.36f+.10f*Mathf.Cos(i*2);
                    Block(i%2==0?Rice:Mint,x,y*.5f,0,.93f,y,.012f);
                    Block(i%2==0?Beef:Blue,x,y,-.016f,.936f,.12f,.016f);
                    Block(Sear,x,y-.071f,-.024f,.936f,.03f,.018f);
                    for(int k=-1;k<=1;k++) Block(Teal,x+k*.24f,y-.188f,-.018f,.153f,.16f,.025f);
                }
                for(int i=-7;i<=7;i++)
                {
                    float x=i*.316f;
                    int cloth=i%2==0?Red:Coral;
                    Block(cloth,x,1.09f,-.155f,.316f,.044f,.36f,-19);
                    Block(cloth,x,.95f,-.32f,.316f,.16f,.031f);
                    Panel(cloth,-.334f,P(x-.158f,.88f),P(x+.158f,.88f),P(x+.102f,.806f),P(x-.102f,.806f));
                    Block(Cream,x,.906f,-.337f,.316f,.012f,.006f);
                }
            }
            Block(Beef,0,-.02f,-.1f,4.88f,.081f,.26f);
            Block(Crust,0,.019f,-.1f,4.9f,.018f,.27f);
            End().localRotation=Quaternion.Euler(0,90*side,0);
        }

        void BackBar(Transform service)
        {
            Begin(service,"Merienda shelf");
            foreach(int k in new[]{-1,1})
            {
                float x=k*2.42f;
                Block(Beef,x,1.48f,-2.997f,1.68f,.076f,.294f);
                Block(Crust,x,1.52f,-2.997f,1.69f,.021f,.298f);
                for(int i=-1;i<=1;i+=2)
                {
                    Block(Pine,x+i*.61f,1.317f,-3.086f,.06f,.272f,.082f);
                    Block(Teal,x+i*.61f,1.339f,-2.986f,.045f,.252f,.048f,45);
                }
                for(int i=0;i<3;i++)
                {
                    float a=x+k*(i*.278f-.41f);
                    if(k<0)
                    {
                        float h=.344f-.05f*i;
                        Disk(Paper,a,1.531f,-2.994f,.238f,h);
                        Disk(Blue,a,1.531f+h,-2.994f,.254f,.031f);
                        Disk(Navy,a,1.562f+h,-2.994f,.066f,.041f);
                        Block(i==0?Wine:i==1?Gold:Teal,a,1.68f,-2.875f,.126f,.059f,.014f);
                    }
                    else for(int j=0;j<3+i;j++)
                    {
                        float y=1.531f+j*.041f;
                        Disk(Cream,a,y,-3,.14f,.082f,10,1.65f);
                        Disk(Blue,a,y+.082f,-3,.234f,.01f,10);
                    }
                }
            }
            End();
            Begin(service,"Exhaust");
            Block(Steel,0,2.862f,1.58f,.74f,.42f,.516f);
            Band(Steel,V(0,2.41f,1.58f),V(0,2.71f,1.58f),1.89f,1.038f,.93f,.66f);
            Block(Navy,0,2.389f,1.58f,1.81f,.092f,.992f);
            for(int i=-5;i<=5;i++) Block(Ink,i*.116f,2.34f,1.58f,.071f,.015f,.674f);
            foreach(int k in new[]{-1,1}) Block(Cream,.761f*k,2.335f,1.58f,.068f,.023f,.64f);
            End();
        }

        void Cabinet(int station)
        {
            for(int i=-1;i<=1;i++)
            {
                float x=i*.606f;
                Block(Teal,x,.434f,.313f,.586f,.632f,.018f);
                Block(Jade,x,.636f,.324f,.584f,.207f,.014f);
                Block(Pine,x,.642f,.349f,.213f,.035f,.055f);
                Block(Mist,x,.652f,.372f,.218f,.024f,.017f);
                Block(Pine,x,.31f,.325f,.513f,.339f,.012f);
                Block(Teal,x,.305f,.331f,.497f,.318f,.008f);
            }
            if(station==1) foreach(int k in new[]{-1,1})
            {
                Block(Ink,k*.26f,.704f,.351f,.12f,.121f,.051f);
                Block(Steel,k*.26f,.704f,.39f,.049f,.088f,.053f);
            }
        }
    }
}
