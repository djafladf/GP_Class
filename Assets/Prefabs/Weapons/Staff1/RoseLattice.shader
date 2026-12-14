Shader "Staff/Rose Lattice"
{
 Properties {
  _Dial ("Dial", 2D) = "black" {}
  _Flare ("Flare", 2D) = "black" {}
  _Glow ("Glow", 2D) = "black" {}
 }
 SubShader {
  Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
  Pass {
   Blend One One
   ColorMask RGB
   Cull Off
   ZWrite Off
   ZTest LEqual
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _Dial, _Glow, _Flare;
   struct V { float4 vertex:POSITION; float3 uv:TEXCOORD0; float4 color:COLOR; };
   struct F { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float4 color:COLOR; };
   F vert(V v) {
    F o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o;
   }
   half4 frag(F i):SV_Target {
    float2 p=2*i.uv.xy-1;
    float k=i.uv.z;
    float m;
    if(k<0.5) m=tex2D(_Glow,i.uv.xy).a;
    else if(k<1.5) m=tex2D(_Dial,i.uv.xy).a;
    else if(k<2.5) m=tex2D(_Flare,i.uv.xy).a;
    else if(k<3.5) {
     float d=abs(max(abs(p.x),abs(p.y))-.88);
     m=1-smoothstep(.005,.012+fwidth(d),d)+.32*exp(-d*25);
    } else if(k<4.5) {
     float d=abs(length(p)-.86);
     m=1-smoothstep(.005,.022+fwidth(d),d)+.4*exp(-d*20);
    } else if(k<5.5) {
     m=saturate(1-abs(p.y))*(.32+1.8*exp(-abs(p.y)*13));
    } else m=1-smoothstep(.5,1,max(abs(p.x),abs(p.y)));
    return half4(i.color.rgb*(m*i.color.a),0);
   }
   ENDCG
  }
 }
}
