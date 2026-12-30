using System.Collections.Generic;
using UnityEngine;
using UnityEditor.AssetImporters;

namespace Kitchen.Editor
{
    // Local coordinates in metres. Front faces the hatch (-Z). Paint individual
    // planes with the Morning Service swatches, keeping shared vertices hard.
    internal sealed partial class StationMaker
    {
        const int Ink=0x172535, Navy=0x293f60, Blue=0x365e87, Steel=0x84999d, Mist=0xc0d0c6,
            Cream=0xfff5d9, Pine=0x164947, Teal=0x19756e, Jade=0x54a58c, Mint=0xa5ceaa,
            Rice=0xe7d098, Paper=0xf4e8c8, Dark=0x402732, Sear=0x733d32, Beef=0xa56641,
            Crust=0xcf8d4d, Gold=0xf4b83f, Sun=0xffdd80, Wine=0x7e303a, Red=0xb33d32,
            Coral=0xe46146, Peach=0xff9970, Flame=0x67cde2, White=0xfffef1;
        static Vector3 V(float x,float y,float z=0) => new Vector3(x,y,z);
        static Transform Node(Transform parent,string name,Vector3 position=default)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            return t;
        }

        readonly AssetImportContext context;
        readonly Material paint;
        readonly List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        Transform part;
        int serial;

        void Begin(Transform parent,string name,Vector3 position=default)
        {
            part=Node(parent,name,position);
        }

        Transform End()
        {
            var mesh=new Mesh {name=part.name};
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();
            context.AddObjectToAsset("surface"+serial++,mesh);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint;
            vertices.Clear(); normals.Clear(); colors.Clear(); indices.Clear();
            return part;
        }

        // Alpha encodes surface type for the shared shader.
        void Face(int color,Vector3 outward,params Vector3[] points)
        {
            int n=vertices.Count;
            Vector3 normal=Vector3.Cross(points[1]-points[0],points[2]-points[0]).normalized;
            if(Vector3.Dot(normal,outward)<0) { System.Array.Reverse(points); normal=-normal; }
            byte finish=color==Steel || color==Mist ? (byte)170 :
                color==Gold || color==Red || color==Blue ? (byte)90 : color==Flame ? (byte)255 : (byte)0;
            foreach(var p in points)
            {
                vertices.Add(p); normals.Add(normal);
                colors.Add(new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,finish));
            }
            for(int i=2;i<points.Length;i++) { indices.Add(n); indices.Add(n+i-1); indices.Add(n+i); }
        }
        void Block(int c,float x,float y,float z,float w,float h,float depth,float tilt=0,float yaw=0,float roll=0)
        {
            var center=V(x,y,z);
            var rot=Quaternion.Euler(tilt,yaw,roll);
            var a=rot*V(w/2,0); var b=rot*V(0,h/2); var d=rot*V(0,0,depth/2);
            foreach(int k in new[]{-1,1})
            {
                var p=center+k*a; Face(c,k*a,p-b-d,p+b-d,p+b+d,p-b+d);
                p=center+k*b; Face(c,k*b,p-a-d,p+a-d,p+a+d,p-a+d);
                p=center+k*d; Face(c,k*d,p-a-b,p+a-b,p+a+b,p-a+b);
            }
        }
        // Tapered elliptical sections, with optional offset between section centres.
        void Band(int c,Vector3 bottom,Vector3 top,float w,float depth,float w2,float d2,int sides=8,bool caps=true,bool inside=false)
        {
            var a=new Vector3[sides]; var b=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float angle=(i+.5f)*Mathf.PI*2/sides;
                float x=Mathf.Cos(angle)*.5f,z=Mathf.Sin(angle)*.5f;
                a[i]=bottom+V(w*x,0,depth*z); b[i]=top+V(w2*x,0,d2*z);
            }
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                var dir=(a[i]-bottom)+(b[j]-top);
                if(Mathf.Abs(top.y-bottom.y)<.000001f) dir=Vector3.up;
                Face(c,inside?-dir:dir,a[i],a[j],b[j],b[i]);
            }
            if(caps) { Face(c,Vector3.down,a); Face(c,Vector3.up,b); }
        }
        void Disk(int c,float x,float y,float z,float diameter,float h,int sides=12,float taper=1)
            => Band(c,V(x,y,z),V(x,y+h,z),diameter,diameter,diameter*taper,diameter*taper,sides);
        void Oval(int c,float x,float y,float z,float w,float depth,float h,int sides=8,float taper=1)
            => Band(c,V(x,y,z),V(x,y+h,z),w,depth,w*taper,depth*taper,sides);
        void Panel(int c,float z,params Vector2[] outline)
        {
            Face(c,Vector3.back,System.Array.ConvertAll(outline,p=>V(p.x,p.y,z)));
        }
        static Vector2 P(float x,float y)=>new Vector2(x,y);
    }
}
