using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class ToonBaseAlphaCutout
{
    private const string MenuPath = "Assets/Toon/Use Base Map Alpha as Opaque Cutout";
    //private const string ShaderName = "Toon/Unity Toon Fragment Assembly";
    private const string ShaderName = "Toon/Toon";
    [MenuItem(MenuPath, true)]
    private static bool CanApply()
    {
        foreach (var material in Selection.GetFiltered<Material>(SelectionMode.Assets))
        {
            if (SupportsCutout(material))
                return true;
        }

        return false;
    }

    [MenuItem(MenuPath)]
    private static void Apply()
    {
        foreach (var material in Selection.GetFiltered<Material>(SelectionMode.Assets))
        {
            if (!SupportsCutout(material))
                continue;

            Undo.RecordObject(material, "Use Toon Base Map Alpha");
            bool shadingGradeMap = material.GetFloat("_utsTechnique") == 1.0f;
            SetKeyword(material, "_SHADINGGRADEMAP", shadingGradeMap);
            material.SetFloat("_ClippingMode", shadingGradeMap ? 1.0f : 2.0f);
            material.SetFloat("_IsBaseMapAlphaAsClippingMask", 1.0f);
            material.SetFloat("_Inverse_Clipping", 0.0f);
            material.SetFloat("_Clipping_Level", 0.0f);
            material.SetFloat("_Tweak_transparency", 1.0f);
            material.SetFloat("_TransparentEnabled", 0.0f);
            material.SetFloat("_ZWriteMode", 1.0f);
            material.SetFloat("_ZOverDrawMode", 0.0f);

            material.DisableKeyword("_IS_CLIPPING_OFF");
            material.DisableKeyword("_IS_CLIPPING_MODE");
            material.DisableKeyword("_IS_TRANSCLIPPING_OFF");
            SetKeyword(material, "_IS_CLIPPING_TRANSMODE", !shadingGradeMap);
            SetKeyword(material, "_IS_TRANSCLIPPING_ON", shadingGradeMap);
            material.DisableKeyword("_IS_OUTLINE_CLIPPING_NO");
            material.EnableKeyword("_IS_OUTLINE_CLIPPING_YES");

            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetOverrideTag("IgnoreProjector", "False");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }
    }

    private static bool SupportsCutout(Material material)
    {
        return material.shader != null
            && material.shader.name == ShaderName
            && material.HasProperty("_ClippingMode")
            && material.GetFloat("_StencilMode") == 0.0f
            && material.GetTexture("_MainTex") != null;
    }

    private static void SetKeyword(Material material, string keyword, bool enabled)
    {
        if (enabled)
            material.EnableKeyword(keyword);
        else
            material.DisableKeyword(keyword);
    }
}
