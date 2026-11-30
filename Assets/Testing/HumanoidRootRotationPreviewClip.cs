using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class HumanoidRootRotationPreviewClip : AnimationPlayableAsset
{
#if UNITY_EDITOR
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var source = clip;
        if (Application.isPlaying || source == null)
            return base.CreatePlayable(graph, owner);

        var settings = AnimationUtility.GetAnimationClipSettings(source);
        if (!settings.loopBlendOrientation)
            return base.CreatePlayable(graph, owner);

        var previewClip = Instantiate(source);
        previewClip.hideFlags = HideFlags.HideAndDontSave;

        // The preview track drives this yaw on the root, so leave it out of the sampled pose.
        settings.loopBlendOrientation = false;
        AnimationUtility.SetAnimationClipSettings(previewClip, settings);
        var lifetime = ScriptPlayable<PreviewClipLifetime>.Create(graph);
        lifetime.GetBehaviour().Clip = previewClip;

        try
        {
            clip = previewClip;
            return base.CreatePlayable(graph, owner);
        }
        finally
        {
            clip = source;
        }
    }

    sealed class PreviewClipLifetime : PlayableBehaviour
    {
        public AnimationClip Clip { get; set; }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (Clip != null)
                DestroyImmediate(Clip);
        }
    }
#endif
}
