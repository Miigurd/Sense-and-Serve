using UnityEngine;

namespace Kitchen.Cooking
{
    // Build the camera overlay in display pixels, also during offscreen art reviews.
    [ExecuteAlways]
    public sealed partial class TicketInk : MonoBehaviour
    {
        const int Ink=0x172535, Navy=0x293f60, Blue=0x365e87, Mist=0xc0d0c6,
            Pine=0x164947, Mint=0xa5ceaa, Cream=0xfff5d9, Paper=0xf4e8c8,
            Coral=0xe46146, Gold=0xf4b83f, Sun=0xffdd80;
        const string Glyphs="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /:+-.,?!#";
        Font font;
        Material ink;
        float scale,ox,oy;
        int body,label,title;

        void OnDisable()
        {
            if(!ink) return;
            if(Application.isPlaying) Destroy(ink);
            else DestroyImmediate(ink);
        }

        void OnPostRender()
        {
            if(!isActiveAndEnabled || !Visible) return;
            var lens=GetComponent<Camera>();
            int w=lens.pixelWidth,h=lens.pixelHeight;
            scale=Mathf.Min(w/1080f,h/640f);
            ox=(w-1080*scale)*.5f;
            oy=(h-640*scale)*.5f;
            if(!font) font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(!ink) ink=new Material(Resources.Load<Shader>("TicketInk")) {hideFlags=HideFlags.HideAndDontSave};
            body=Mathf.RoundToInt(scale*18);
            label=Mathf.RoundToInt(scale*22);
            title=Mathf.RoundToInt(scale*40);
            font.RequestCharactersInTexture(Glyphs,body,FontStyle.Normal);
            font.RequestCharactersInTexture(Glyphs,label,FontStyle.Bold);
            font.RequestCharactersInTexture(Glyphs,title,FontStyle.Bold);
            ink.mainTexture=font.material.mainTexture;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,w,h,0);
            ink.SetPass(0);
            GL.Begin(GL.QUADS);
            try { Layout(); }
            finally { GL.End(); GL.PopMatrix(); }
        }

        static void Tint(int c) => GL.Color(new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
        static void Vertex(float x,float y,Vector2 uv)
        {
            GL.TexCoord2(uv.x,uv.y);
            GL.Vertex3(x,y,0);
        }
        void Box(float x,float y,float width,float height,int color)
        {
            Tint(color);
            GL.TexCoord2(-1,0);
            float l=Mathf.Round(ox+x*scale),t=Mathf.Round(oy+y*scale);
            float r=Mathf.Round(ox+(x+width)*scale),b=Mathf.Round(oy+(y+height)*scale);
            GL.Vertex3(l,t,0); GL.Vertex3(r,t,0); GL.Vertex3(r,b,0); GL.Vertex3(l,b,0);
        }
        void Text(float x,float center,string value,int color,int size=0,bool centered=false)
        {
            if(size==0) size=body;
            var style=size==body?FontStyle.Normal:FontStyle.Bold;
            float width=0;
            foreach(char c in value)
                if(font.GetCharacterInfo(c,out var g,size,style)) width+=g.advance;
            float origin=Mathf.Round(ox+x*scale-(centered?width/2:0));
            float baseline=Mathf.Round(oy+center*scale+size*.345f);
            Tint(color);
            foreach(char c in value)
            {
                if(!font.GetCharacterInfo(c,out var glyph,size,style)) continue;
                float l=origin+glyph.minX,r=origin+glyph.maxX;
                float t=baseline-glyph.maxY,b=baseline-glyph.minY;
                Vertex(l,t,glyph.uvTopLeft); Vertex(r,t,glyph.uvTopRight);
                Vertex(r,b,glyph.uvBottomRight); Vertex(l,b,glyph.uvBottomLeft);
                origin+=glyph.advance;
            }
        }
    }
}
