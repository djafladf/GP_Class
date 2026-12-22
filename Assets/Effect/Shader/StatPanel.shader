Shader "UI/StatPanel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [Toggle(_STAT_BUTTON)] _Button ("Level button", Float) = 0
        _Base ("Charcoal", Color) = (0.052,0.055,0.067,1)
        _Panel ("Surface", Color) = (0.128,0.124,0.135,1)
        _Rule ("Frame", Color) = (0.55,0.51,0.49,1)
        _Symbol ("Symbols", Color) = (0.88,0.84,0.78,1)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma shader_feature_local _STAT_BUTTON
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            half4 _Base, _Panel, _Rule, _Symbol, _TextureSampleAdd;
            float4 _ClipRect;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPos : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.localPos = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            // Positions in the original 1672 x 941 panel artwork, measured from the top left.
            float symbolMask(float2 p)
            {
                float left = step(abs(p.x-126),18) * step(abs(p.y-466),285);
                float stats = step(abs(p.x-1176),18) * step(abs(p.y-220),108);
                float swords = step(min(abs(p.x-1174),abs(p.x-1414)),18) * step(abs(p.y-463),57);
                float defense = step(abs(p.x-1170),20) * step(abs(p.y-716),78);
                return saturate(left + stats + swords + defense);
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 src = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                #ifdef UNITY_COLORSPACE_GAMMA
                src.rgb = GammaToLinearSpace(src.rgb);
                #endif
                half luma = dot(src.rgb, half3(0.2126,0.7152,0.0722));
                #ifdef _STAT_BUTTON
                // BT2 uses a blue glow. Map it to a warm highlight while keeping the frame crisp.
                half glow = saturate((src.b - src.r - 0.012) * 3.6);
                half3 surface = lerp(_Base.rgb, _Panel.rgb, glow);
                half3 frame = lerp(_Rule.rgb, _Symbol.rgb, saturate(glow + luma * 0.36));
                half4 col = half4(lerp(surface, frame, saturate(luma * 1.15 + glow * 0.16)), src.a) * i.color;
                #else
                half3 baseColor = lerp(_Base.rgb, _Panel.rgb, smoothstep(0.001,0.009,luma));
                float2 p = float2(i.uv.x,1-i.uv.y) * float2(1672,941);
                half3 ink = lerp(_Rule.rgb, _Symbol.rgb, symbolMask(p));
                half4 col = half4(lerp(baseColor,ink,saturate((luma-0.01)*1.04)),src.a) * i.color;
                #endif
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.localPos, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
