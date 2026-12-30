Shader "GP_Class/Magic/PlateFragment"
{
    Properties
    {
        _Progress ("Assembly (0 Hidden - 1 Complete)", Range(0,1)) = 1
        _Base ("Diamond Color", Color) = (0,0,0,1)
        _H ("Diamond H", Float) = 1
        _W ("Diamond W", Float) = 0.72
        [Toggle(_PLATE_SPRITE)] _UseSprite ("Use Sprite Texture", Float) = 0
        [MainTexture][NoScaleOffset] _MainTex ("Sprite Texture", 2D) = "white" {}
        _UVRect ("UV Rect (Min X, Min Y, Width, Height)", Vector) = (0,0,1,1)
        _Tint ("Sprite Tint", Color) = (1,1,1,1)
        _Cells ("Fragments Per Axis", Range(5,40)) = 20
        _Spread ("Travel Distance", Range(0,0.8)) = 0.42
        _Seed ("Pattern Seed", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "PlateFragment"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _PLATE_SPRITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "PlateShards.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Base, _Tint, _UVRect;
                float _Progress, _H, _W, _UseSprite;
                float _Cells, _Spread, _Seed;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 grid : TEXCOORD0;
                float progress : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float p = saturate(_Progress);
                float margin = 1.0 + 2.0 * _Spread * (1.0 - smoothstep(0.32, 1.0, p));
                o.positionCS = TransformObjectToHClip(v.positionOS * margin);
                o.grid = (v.uv - 0.5) * margin;
                o.progress = p;
                return o;
            }

            float3 HashCell(float2 cell)
            {
                float3 q = frac((cell.xyx + _Seed) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yxx) * q.zyx);
            }

            half4 Source(float2 pos, float px)
            {
                #if defined(_PLATE_SPRITE)
                    float2 uv = (pos + 0.5) * _UVRect.zw + _UVRect.xy;
                    float2 grad = px * _UVRect.zw;
                    half4 col = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv,
                        float2(grad.x, 0), float2(0, grad.y)) * _Tint;
                    col.a *= step(max(abs(pos.x), abs(pos.y)), 0.5);
                    return col;
                #else
                    float2 inv = rcp(max(float2(_H, _W), 0.001));
                    float d = dot(abs(pos), inv);
                    float aa = max(0.0001, 0.5 * px * (inv.x + inv.y));
                    half4 col = _Base;
                    col.a *= smoothstep(0.350 - aa, 0.350 + aa, d)
                           * (1.0 - smoothstep(0.45 - aa, 0.45 + aa, d));
                    return col;
                #endif
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float p = i.progress;
                float2 pos = i.grid;
                float px = max(0.00001, 0.5 * (length(ddx(pos)) + length(ddy(pos))));
                if (p >= 0.9999) return Source(pos, px);
                clip(p - 0.0001);

                // Each interleaved set of tiles translates along a fixed line.
                // Reverse the translation to recover the original texture coordinates.
                float4 result = 0;
                float cells = max(1.0, floor(_Cells + 0.5));
                [loop]
                for (uint k = 0u; k < 16u; ++k)
                {
                    float2 group = float2(k & 3u, k >> 2u);
                    float3 rnd = HashCell(group);
                    float delay = rnd.x * 0.32;
                    float t = smoothstep(delay, 0.80 + 0.20 * rnd.y, p);
                    float phase = ((k * 5u) & 15u) * 0.25;
                    float2 direction = 1.0 - abs(frac((phase + float2(0, 1)) * 0.25) * 4.0 - 2.0);
                    float2 shift = normalize(direction) * (_Spread * (0.70 + 0.30 * rnd.z));
                    float2 src = pos - shift * (1.0 - t);
                    float2 local;
                    #if defined(_PLATE_SPRITE)
                        float2 grid = (src + 0.5) * cells;
                        float2 id = floor(grid);
                        local = frac(grid) - 0.5;
                    #else
                        float2 id = PlateCell(src, cells, _Seed, local);
                    #endif
                    if (any(abs(id - 4.0 * floor(id * 0.25) - group) > 0.1)) continue;
                    float3 variation = HashCell(id);
                    float appear = smoothstep(0.0, 0.15, p - variation.z * 0.17);
                    float2 size = lerp(0.20 + variation.xy * 0.32, 1.0, t);
                    float2 delta = local - (variation.yz - 0.5) * (1.0 - size) * 0.95;
                    float2 mask = saturate((0.5 * size - abs(delta)) / (px * cells) + 0.5);
                    float coverage = lerp(mask.x * mask.y, 1.0, smoothstep(0.62, 0.97, t));
                    float2 original = src + (delta / size - local) / cells;
                    half4 piece = Source(original, px / min(size.x, size.y));
                    piece.a *= coverage * appear;
                    if (piece.a > result.a) result = piece;
                }
                return result;
            }
            ENDHLSL
        }
    }
}
