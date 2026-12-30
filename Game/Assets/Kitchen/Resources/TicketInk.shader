Shader "Kitchen/Ticket ink"
{
    Properties { _MainTex ("Glyphs", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 ink:COLOR; };
            sampler2D _MainTex;
            Out vert(appdata_full v)
            {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.ink=v.color;
                return o;
            }
            fixed4 frag(Out i):SV_Target
            {
                fixed4 c=i.ink;
                if(i.uv.x>=0) c.a*=tex2D(_MainTex,i.uv).a;
                return c;
            }
            ENDCG
        }
    }
}
