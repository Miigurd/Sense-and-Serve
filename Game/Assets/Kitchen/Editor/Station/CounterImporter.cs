using UnityEngine;
using UnityEditor.AssetImporters;
using Kitchen.Cooking;

namespace Kitchen.Editor
{
    [ScriptedImporter(9,"counter")]
    public sealed class CounterImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            const string shader="Assets/Kitchen/Station/Breakfast.shader";
            context.DependsOnSourceAsset(shader);
            var mat=new Material(UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(shader)){name="Morning Service"};
            context.AddObjectToAsset("paint",mat);
            var root=new StationMaker(context,mat).Build();
            context.AddObjectToAsset("station",root);
            context.SetMainObject(root);
        }
    }

    internal sealed partial class StationMaker
    {
        public StationMaker(AssetImportContext ctx,Material material) { context=ctx; paint=material; }

        public GameObject Build()
        {
            var root=Node(null,"Morning");
            var room=Node(root,"Silogan");
            Room(room);
            Worktop(room);
            var preview=root.gameObject.AddComponent<StationPreview>();
            preview.lens=Node(root,"Reference camera").gameObject.AddComponent<Camera>();
            preview.lens.depth=10;
            preview.lens.clearFlags=CameraClearFlags.SolidColor;
            preview.lens.nearClipPlane=.025f;
            preview.lens.farClipPlane=12;
            preview.lens.fieldOfView=29;
            preview.lens.transform.localPosition=V(-.48f,2.04f,-2.88f);
            preview.lens.transform.LookAt(V(0,1.23f));
            preview.cook=Crew(root,1);
            preview.prep=Crew(root,0);
            preview.finish=Crew(root,2);
            preview.prep.gameObject.SetActive(false);
            preview.finish.gameObject.SetActive(false);
            preview.room=room;
            preview.paint=paint;
            preview.Pose(StationPreview.View.Counter);
            ServiceRoom(root);
            return root.gameObject;
        }

        void Room(Transform r)
        {
            Begin(r,"Green tile");
            Block(Pine,0,.424f,0,2.88f,.848f,.64f);
            for(int i=0;i<18;i++) for(int j=0;j<5;j++)
                Block(j==4?Jade:Teal,-1.36f+i*.16f,.124f+j*.16f,-.324f,.157f,.157f,.008f);
            Block(Steel,0,.862f,0,2.91f,.036f,.65f);
            Block(Paper,0,.814f,-.33f,2.91f,.072f,.014f);
            Block(Blue,0,.84f,-.34f,2.91f,.022f,.01f);
            Block(Blue,0,.81f,-.34f,2.91f,.006f,.01f);
            End();
            Begin(r,"Griddle");
            Block(Navy,0,.889f,0,.98f,.018f,.48f);
            foreach(int side in new[]{-1,1})
            {
                float x=.26f*side;
                Disk(Ink,x,.898f,0,.36f,.002f);
                Disk(Blue,x,.9f,0,.194f,.012f);
                for(int i=0;i<3;i++) Block(Ink,x,.914f,0,.339f,.028f,.016f,0,60*i);
                for(int i=0;i<(side>0?2:1);i++) Block(Sun,x+.026f*i,.901f,.215f,.011f,.006f,.039f);
            }
            End();
            Begin(r,"Study flames");
            foreach(int side in new[]{-1,1})
                for(int i=0;i<12;i++)
                {
                    float a=Mathf.PI*i/6;
                    Disk(Flame,.26f*side+.095f*Mathf.Cos(a),.908f,.095f*Mathf.Sin(a),.023f,.019f,5,.27f);
                }
            End();
            Begin(r,"Walls");
            Block(Mint,0,1.6f,1.64f,8,3.2f,.08f);
            Block(Pine,0,-.04f,0,8,.08f,8);
            for(int i=-6;i<=6;i++) for(int j=-3;j<=3;j++)
                Block((i+j)%2==0?Steel:Mist,i*.4f,0,j*.4f,.396f,.001f,.396f);
            Block(Jade,0,.56f,1.57f,7,1.12f,.08f);
            Block(Teal,0,1.11f,1.51f,7,.035f,.1f);
            for(int i=-3;i<3;i++) for(int j=0;j<4;j++)
                Block(Paper,(i+.5f)*.24f,1.25f+j*.24f,1.55f,.236f,.236f,.08f);
            Block(Steel,0,2.16f,1.28f,1.49f,.23f,.62f,18);
            Block(Navy,0,2.045f,.97f,1.52f,.085f,.08f);
            Block(Mist,0,2.07f,.922f,1.52f,.02f,.02f);
            End();
            Begin(r,"Window");
            Block(Pine,-1.42f,1.65f,1.46f,1.34f,1.11f,.1f);
            Block(White,-1.42f,1.65f,1.399f,1.24f,1.01f,.03f);
            for(int i=0;i<8;i++)
                {
                    float x=-1.89f+i*.136f;
                    float tip=1.57f+.19f*Mathf.Sin(i*2.91f);
                    Panel(i%3==0?Jade:Mint,1.37f-i*.002f,P(x-.11f,1.15f),P(x+.08f,1.15f),P(x+.12f,tip-.16f),P(x+.17f,tip),P(x-.06f,tip-.17f));
                }
            for(int j=0;j<6;j++) Block(Teal,-1.42f,1.18f+j*.18f,1.335f,1.27f,.032f,.145f,-14);
            Block(Pine,-1.41f,1.63f,1.31f,.055f,1.07f,.12f);
            End();
            Begin(r,"Hatch");
            Block(Pine,1.55f,1.55f,1.445f,1.56f,1.08f,.21f);
            Block(Teal,1.55f,1.66f,1.32f,1.47f,.89f,.04f);
            Block(Beef,1.55f,1.19f,1.26f,1.7f,.074f,.43f);
            for(int i=0;i<8;i++)
            {
                float x=.83f+.202f*i;
                Block(i%2==0?Coral:Red,x,2.01f,1.12f,.202f,.28f,.055f);
                Panel(i%2==0?Coral:Red,1.092f,P(x-.101f,1.87f),P(x+.101f,1.87f),P(x+.063f,1.814f),P(x-.055f,1.814f));
            }
            End();
            Begin(r,"Sawsawan");
            for(int j=0;j<2;j++)
            {
                float x=1.24f+j*.136f;
                Disk(j==0?Wine:Rice,x,1.227f,1.184f,.105f,.176f,8);
                Disk(Paper,x,1.27f,1.184f,.108f,.066f,8);
                Disk(j==0?Red:Gold,x,1.403f,1.184f,.087f,.072f,8,.34f);
            }
            End();
            Begin(r,"Stack");
            for(int i=0;i<3;i++)
            {
                Disk(Paper,.952f,1.227f+i*.035f,1.18f,.115f,.043f,8,1.62f);
                Disk(Blue,.952f,1.27f+i*.035f,1.18f,.187f,.009f,8);
            }
            End();
        }
    }
}
