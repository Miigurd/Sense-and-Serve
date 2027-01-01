using UnityEngine;

namespace Kitchen.Editor
{
    internal sealed partial class StationMaker
    {
        const int Skin=0xc8784d, Warm=0xe59a62;
        Transform Crew(Transform root,int role)
        {
            bool cook=role==1,prep=role==0;
            float h=prep?1.56f:cook?1.76f:1.66f;
            int shirt=cook?Gold:prep?Coral:Teal, apron=cook?Navy:Paper;
            var person=Node(root,prep?"Prep":cook?"Cook":"Finish",V(0,0,.565f));
            foreach(int k in new[]{-1,1})
            {
                float hip=h-.86f;
                Begin(person,k<0?"Left leg":"Right leg",V(k*.11f,hip));
                Band(Ink,V(k*.036f,.085f-hip),V(0,0),.165f,.184f,.213f,.266f);
                Oval(Navy,k*.036f,.096f-hip,0,.179f,.195f,.049f);
                Oval(Sear,k*.036f,.001f-hip,-.036f,.182f,.323f,.024f);
                Oval(Dark,k*.036f,.002f-hip,-.036f,.178f,.319f,.102f,8,.82f);
                End();
            }
            Begin(person,"Uniform");
            Oval(shirt,0,h-.85f,0,.429f,.313f,.414f,8,1.096f);
            Band(shirt,V(0,h-.436f),V(0,h-.384f),.47f,.342f,.247f,.211f);
            Disk(Skin,0,h-.411f,0,.158f,.159f,8);
            Band(apron,V(0,h-1.142f,-.024f),V(0,h-.765f,-.017f),.55f,.388f,.467f,.336f);
            Block(apron,0,h-.634f,-.171f,.306f,.292f,.017f);
            Block(cook?Blue:Navy,0,h-.838f,-.205f,.236f,.123f,.016f);
            Block(prep?Red:cook?Steel:Pine,0,h-.783f,-.216f,.238f,.014f,.012f);
            foreach(int k in new[]{-1,1}) Block(apron,k*.119f,h-.464f,-.146f,.048f,.16f,.048f,22,0,k*7);
            foreach(int k in new[]{-1,1})
            {
                Block(apron,k*.073f,h-.589f,.164f,.045f,.412f,.026f,-3,0,k*-23);
                Block(apron,k*.045f,h-.805f,.191f,.048f,.155f,.034f,9,0,k*29);
                Block(cook?Steel:Teal,k*.078f,h-.762f,.181f,.164f,.044f,.02f);
            }
            Block(apron,0,h-.765f,.201f,.07f,.052f,.05f);
            if(cook)
            {
                End();
                Begin(person,"Towel",V(-.174f,h-.399f,-.044f));
                Block(Cream,.009f,-.122f,-.131f,.086f,.238f,.045f,13,0,-6);
                Block(Paper,0,0,0,.091f,.049f,.217f,9);
                for(int i=0;i<2;i++) Block(Red,.016f,-.215f+i*.022f,-.178f+i*.005f,.087f,.012f,.011f,13,0,-6);
            }
            if(role==2) Block(White,.076f,h-.755f,-.222f,.014f,.122f,.014f,0,0,-9);
            End();
            Begin(person,"Head",V(0,h-.352f,-.055f));
            Band(Skin,V(0,0,-.043f),V(0,.102f),.148f,.186f,.309f,.314f);
            Band(Warm,V(0,.102f),V(0,.279f),.309f,.314f,.323f,.33f);
            Oval(Skin,0,.279f,0,.323f,.33f,.073f,8,.56f);
            Block(Skin,0,.117f,-.153f,.049f,.046f,.045f,27);
            Block(Dark,0,.065f,-.143f,.059f,.009f,.011f,0,0,4);
            Oval(Dark,0,.222f,.025f,.372f,.375f,.108f,8,.95f);
            Oval(Dark,0,.322f,.026f,.356f,.359f,.052f,8,.66f);
            Block(Dark,0,.187f,.118f,.278f,.169f,.126f);
            foreach(int k in new[]{-1,1})
            {
                Block(Dark,k*.136f,.215f,-.077f,.04f,.112f,.064f);
                Oval(Warm,k*.151f,.105f,0,.059f,.054f,.084f);
                if(cook)
                {
                    Block(Ink,k*.076f,.167f,-.16f,.141f,.079f,.037f,0,-k*11,k*4);
                    Block(Blue,k*.086f,.18f,-.182f,.058f,.011f,.009f,0,-k*11,15);
                    Block(Ink,k*.189f,.253f,0,.035f,.223f,.083f);
                    Oval(Ink,k*.193f,.077f,0,.091f,.169f,.155f);
                    Block(Blue,k*.236f,.157f,0,.019f,.096f,.104f);
                    Block(Gold,k*.247f,.16f,0,.007f,.04f,.056f);
                }
                else
                {
                    Block(Dark,k*.064f,.154f,-.15f,.024f,.042f,.017f);
                    Block(Dark,k*.064f,.192f,-.15f,.055f,.013f,.018f,0,0,k*8);
                }
            }
            if(cook)
            {
                Block(Ink,0,.167f,-.174f,.041f,.021f,.018f);
                Block(Navy,0,.371f,0,.399f,.036f,.078f);
                Block(Dark,-.026f,.306f,-.115f,.343f,.118f,.149f,0,5,16);
                Block(Dark,.046f,.34f,-.095f,.227f,.097f,.154f,0,0,31);
                Block(Sear,.039f,.363f,-.178f,.148f,.016f,.014f,0,0,31);
            }
            else if(prep)
            {
                Oval(Dark,0,.342f,.092f,.206f,.202f,.151f,8,.73f);
                Oval(Coral,0,.238f,0,.394f,.404f,.075f,8,.97f);
                Block(Paper,-.025f,.258f,-.201f,.118f,.011f,.01f);
                Block(Coral,-.198f,.203f,.122f,.071f,.152f,.051f,-18,0,-28);
                Block(Red,-.18f,.26f,.073f,.143f,.072f,.087f,0,0,-35);
            }
            else
            {
                Oval(Teal,0,.236f,0,.387f,.407f,.139f,8,.8f);
                Disk(Pine,0,.374f,0,.055f,.016f);
                Block(Pine,0,.266f,-.203f,.166f,.041f,.015f);
                for(int i=-1;i<=1;i++) Block(Mint,i*.032f,.267f,-.212f,.012f,.012f,.007f);
                Oval(Pine,0,.232f,.21f,.36f,.227f,.031f);
            }
            End();
            foreach(int k in new[]{-1,1}) Arm(person,k,h,shirt);
            return person;
        }

        void Arm(Transform person,int k,float h,int shirt)
        {
            var arm=Node(person,k<0?"A":"B",V(k*.217f,h-.495f));
            Begin(arm,"Sleeve");
            Oval(shirt,0,-.055f,0,.175f,.206f,.251f,8,.87f);
            Oval(Paper,0,.179f,0,.166f,.184f,.031f);
            Oval(Skin,0,.209f,0,.136f,.138f,.124f,8,.88f);
            End().localRotation=Quaternion.Euler(180,0,0);
            Begin(arm,"Forearm",V(0,-.305f));
            Oval(Warm,0,-.028f,0,.119f,.123f,.29f,8,.66f);
            End().localRotation=Quaternion.Euler(180,0,0);
            Begin(arm,"Hand",V(0,-.568f));
            Block(Warm,0,.03f,0,.084f,.045f,.101f);
            Block(Skin,-k*.039f,.012f,-.025f,.038f,.043f,.071f,0,0,k*29);
            var hand=End();
            for(int i=0;i<3;i++)
            {
                Begin(hand,i==0?"Index":i==1?"Middle":"Pair",V(k*.032f,.024f,-.038f+i*.029f));
                Block(Warm,0,-.022f,0,.024f,.053f,i==2?.042f:.024f);
                Block(Skin,-k*.014f,-.046f,0,.043f,.016f,i==2?.042f:.024f);
                End();
            }
        }
    }
}
