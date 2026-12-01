
Shader "UI/HexRadarOutline"
{
    Properties
    {
        _FillColor ("Fill Color", Color) = (0.43, 0.53, 0.61, 0.3)
        _OutlineColor ("Outline Color", Color) = (0.88, 0.78, 0.56, 1)
        _Thickness ("Outline Thickness", Range(0, 20)) = 3
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _FillColor;
            fixed4 _OutlineColor;
            float _Thickness;

            // 육각형 외곽 정점 6개 (UI 로컬 좌표)
            float4 _Points[6];

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float edge : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.edge = v.uv.x;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float u = i.edge;
                float gradient = length(float2(ddx(u), ddy(u)));
                float dist = u / max(gradient, 1e-6);

                float aa = max(fwidth(dist),0.001);

                float outline = 1 - smoothstep(
                    _Thickness - aa,
                    _Thickness + aa,
                    dist
                );

                return lerp(
                    _FillColor,
                    _OutlineColor,
                    outline
                );
            }
            ENDCG
        }
    }
}