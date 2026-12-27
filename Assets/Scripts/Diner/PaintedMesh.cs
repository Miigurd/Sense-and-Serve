using System.Collections.Generic;
using UnityEngine;

// A single indexed mesh per rigid part. Profiles run bottom to top in metres.
internal sealed class PaintedMesh
{
    readonly List<Vector3> positions = new();
    readonly List<Color32> colors = new();
    readonly List<int> triangles = new();

    public const int Ink=0x283340, Pine=0x185456, Teal=0x26746C, Mint=0x85BCA7,
        Paper=0xFFF1D2, Red=0xB94F37, Gold=0xDEA340, Wood=0xA65A37, Oak=0xDE965C,
        Dark=0x532F2B, Hair=0x39232A, Steel=0xA6BFC0, Milk=0xFFFCED;

    public void Box(int c, float x,float y,float z,float w,float h,float d,float bevel=.025f,float yaw=0)
    {
        float b=Mathf.Min(bevel, Mathf.Min(w,Mathf.Min(h,d))*.38f);
        Shape(c,new(x,y,z),Quaternion.Euler(0,yaw,0),w,d,8,b,
            (-h/2,1-2*b/w,1-2*b/d),(-h/2+b,1,1),(h/2-b,1,1),(h/2,1-2*b/w,1-2*b/d));
    }

    public void Round(int c,float x,float y,float z,float w,float h,float d,float yaw=0,int sides=12)
    {
        Shape(c,new(x,y,z),Quaternion.Euler(0,yaw,0),w,d,sides,0,
            (-.5f*h,.2f,.2f),(-.38f*h,.72f,.72f),(-.16f*h,.97f,.97f),
            (.13f*h,1,1),(.38f*h,.72f,.72f),(.5f*h,.2f,.2f));
    }

    public void Tin(int c,float x,float y,float z,float diameter,float h,float top=1,int sides=16)
    {
        Shape(c,new(x,y,z),Quaternion.identity,diameter,diameter,sides,0,
            (-.5f*h,.92f,.92f),(-.4f*h,1,1),(.4f*h,top,top),(.5f*h,top*.94f,top*.94f));
    }

    public void Bar(int c,Vector3 a,Vector3 b,float w,float end=1)
    {
        var v=b-a;
        Shape(c,a,Quaternion.FromToRotation(Vector3.up,v),w,w,10,0,
            (0,.85f,.85f),(.08f*v.magnitude,1,1),(.93f*v.magnitude,end,end),
            (v.magnitude,end*.85f,end*.85f));
    }

    void Shape(int c,Vector3 center,Quaternion rot,float w,float d,int n,float corner,
        params (float height,float width,float depth)[] rings)
    {
        int start=positions.Count;
        var color=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        for(int j=0;j<rings.Length;j++)
        {
            var ring=rings[j];
            float rx=w*.5f*ring.width,rz=d*.5f*ring.depth;
            for(int i=0;i<n;i++)
            {
                float angle=2*Mathf.PI*i/n;
                float x=rx*Mathf.Cos(angle),z=rz*Mathf.Sin(angle);
                if(corner>0)
                {
                    float inset=Mathf.Min(corner,Mathf.Min(rx,rz)*.75f);
                    x=(i==0||i==3||i==4||i==7?rx:rx-inset)*(i>=2&&i<6?-1:1);
                    z=(i==0||i==3||i==4||i==7?rz-inset:rz)*(i>=4?-1:1);
                }
                positions.Add(center+rot*new Vector3(x,ring.height,z));
                colors.Add(color);
                if(j==0)continue;
                int a=start+(j-1)*n+i,b=start+(j-1)*n+(i+1)%n;
                Face(a,a+n,b);Face(b,a+n,b+n);
            }
        }
        int last=start+(rings.Length-1)*n;
        for(int i=1;i<n-1;i++){Face(start,start+i,start+i+1);Face(last,last+i+1,last+i);}
    }

    void Face(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
    public Mesh Bake(string label)
    {
        var mesh=new Mesh{name=label};
        if(positions.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(positions);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
