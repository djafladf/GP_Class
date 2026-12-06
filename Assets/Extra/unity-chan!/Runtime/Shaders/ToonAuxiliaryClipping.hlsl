#ifndef PROJECT_TOON_AUXILIARY_CLIPPING_INCLUDED
#define PROJECT_TOON_AUXILIARY_CLIPPING_INCLUDED

#if defined(_IS_CLIPPING_MODE) || defined(_IS_CLIPPING_TRANSMODE) || defined(_IS_TRANSCLIPPING_ON)
    #define TOON_AUXILIARY_CLIPPING

    #if !defined(_IS_CLIPPING_TRANSMODE) && !defined(_IS_TRANSCLIPPING_ON)
        SAMPLER(sampler_ClippingMask);
    #endif

    void ApplyToonAuxiliaryClipping(float2 uv)
    {
        #if defined(_IS_CLIPPING_TRANSMODE) || defined(_IS_TRANSCLIPPING_ON)
            float mask = SAMPLE_TEXTURE2D(_ClippingMask, sampler_MainTex, uv).r;
            float baseAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            mask = lerp(mask, baseAlpha, _IsBaseMapAlphaAsClippingMask);
        #else
            float mask = SAMPLE_TEXTURE2D(_ClippingMask, sampler_ClippingMask, uv).r;
        #endif
        mask = lerp(mask, 1.0 - mask, _Inverse_Clipping);
        clip(saturate(mask + _Clipping_Level) - 0.5);
    }

    // URP 17.3 includes the UV varying and alpha-test call for this keyword.
    // Use the same UV transform and mask as Unity Toon Shader's color pass.
    #define _ALPHATEST_ON 1
    #define _BaseMap_ST _MainTex_ST
    #define Alpha(albedoAlpha, color, cutoff) ApplyToonAuxiliaryClipping(input.uv)
#endif

#endif
