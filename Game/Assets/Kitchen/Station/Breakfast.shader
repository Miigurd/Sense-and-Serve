Shader "Kitchen/Morning Service"
{
 Properties { _Morning("Window light",Range(0,1))=1 _Ink("Silhouette",Float)=0 }
 SubShader {
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct vout { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; };
 float _Morning,_Ink,_Service;
 vout vert(appdata_full v) {
    vout o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.c=v.color;
    return o;
 }
 fixed4 frag(vout i):SV_Target {
    float3 L=normalize(float3(-.76,.574,-.305));
    float3 N=normalize(i.n);
    float d=saturate(dot(N,L));
    float3 fill=lerp(.694,float3(.5686,.655,.675),_Morning);
    float3 sun=lerp(.331,float3(1,.878,.686),_Morning);
    float beam=i.world.y+.7*i.world.x-.22*i.world.z;
    float mask=lerp(1,.55+.45*step(-.6,beam)*step(beam,1.86),_Morning*step(.99,i.world.z));
    if(_Service>.5) {
        // Trace back to the west shutters, including the two intermediate mullions.
        float2 pane=i.world.yz+float2(.755,-.401)*(i.world.x+4.23);
        float across=abs(pane.y-.1);
        float rim=min(min(pane.x-1.4,2.48-pane.x),2.37-across);
        rim=min(rim,abs(frac((pane.y-.1)/1.2+.5)-.5)*1.2-.035);
        float light=smoothstep(-.035,.035,rim);
        float slat=smoothstep(.07,.28,abs(frac((pane.x-1.45)/.178+.5)-.5));
        mask=lerp(mask,.53+light*(.18+.63*slat),_Morning);
        fill+=float3(.056,.038,.013)*light*_Morning;
    }
    float3 color=i.c.rgb*(fill+sun*d*.69*mask+N.y*.018);
    float3 H=normalize(L+normalize(_WorldSpaceCameraPos-i.world));
    color+=sun*pow(saturate(dot(N,H)),25)*i.c.a*.44;
    if(i.c.a>.99) color=i.c.rgb;
    return float4(lerp(color,float3(.09,.145,.208),_Ink),1);
 }
 ENDCG
 }
 // Project each movable silhouette onto the enamel work surface.
 Pass {
 CGPROGRAM
 #pragma vertex project
 #pragma fragment shade
 #include "UnityCG.cginc"
 float _Ink, _Morning, _Service;
 struct shadow { float4 pos:SV_POSITION; float3 contactPos:TEXCOORD0; };
 shadow project(appdata_base v) {
    shadow o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    p.xz+=float2(1.324,.531)*(p.y-.88);
    o.contactPos=p;
    p.y=.8806;
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    return o;
 }
 fixed4 shade(shadow s):SV_Target {
    clip(.5-_Ink);
    clip(s.contactPos.y-.882);
    float2 p=abs(s.contactPos.xz);
    if(_Service>.5) {
        clip(2.7-s.contactPos.y);
        float2 offset=p.x>1.5 ? float2(2.75,0) : float2(0,s.contactPos.z>0?1.58:1.56);
        float2 gap=float2(.95,.325)-abs(p-offset);
        clip(min(gap.x,gap.y));
    } else {
        clip(1.455-p.x);
        clip(.325-p.y);
    }
    return float4(lerp(float3(.56,.62,.59),float3(.46,.56,.54),_Morning),1);
 }
 ENDCG
 }
 }
}
