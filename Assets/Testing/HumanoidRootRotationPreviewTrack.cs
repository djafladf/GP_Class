using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class HumanoidRootRotationPreviewTrack : TrackAsset
{
    [SerializeField] AnimationPlayableAsset source;

    public override bool CanCreateTrackMixer() => source != null;

    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && TryGetSource(owner.GetComponent<PlayableDirector>(), out var clip, out var animator))
        {
            var mixer = ScriptPlayable<RotationPreview>.Create(graph, inputCount);
            mixer.GetBehaviour().Initialize(clip, animator.transform);
            return mixer;
        }
#endif
        return Playable.Create(graph, inputCount);
    }

#if UNITY_EDITOR
    public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
    {
        if (TryGetSource(director, out _, out var animator))
        {
            foreach (var axis in "xyzw")
                driver.AddFromName<Transform>(animator.gameObject, "m_LocalRotation." + axis);
        }
        base.GatherProperties(director, driver);
    }

    bool TryGetSource(PlayableDirector director, out TimelineClip clip, out Animator animator)
    {
        clip = null;
        animator = null;
        if (source == null || source.clip == null || !(director?.playableAsset is TimelineAsset timeline))
            return false;

        foreach (var track in timeline.GetOutputTracks().OfType<AnimationTrack>())
        {
            clip = track.GetClips().FirstOrDefault(candidate => candidate.asset == source);
            if (clip == null) continue;
            if (track.mutedInHierarchy) return false;
            animator = director.GetGenericBinding(track) as Animator;
            return animator != null;
        }
        return false;
    }

    sealed class RotationPreview : PlayableBehaviour
    {
        TimelineClip clip;
        Transform target;
        AnimationCurve[] curves;
        Quaternion initialLocalRotation;
        float firstYaw;
        bool appliedRotation;

        public void Initialize(TimelineClip sourceClip, Transform transform)
        {
            clip = sourceClip;
            target = transform;
            initialLocalRotation = transform.localRotation;
            var animation = ((AnimationPlayableAsset)clip.asset).clip;
            curves = "xyzw".Select(axis => AnimationUtility.GetEditorCurve(animation,
                EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ." + axis))).ToArray();
            if (curves.All(curve => curve != null))
                firstYaw = SampleYaw((float)clip.clipIn);
            else
                curves = null;
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (curves == null || target == null || !AnimationMode.InAnimationMode()) return;
            var time = playable.GetTime();
            if (time < clip.start)
            {
                RestoreRotation();
                return;
            }

            var elapsed = Mathf.Clamp((float)clip.ToLocalTimeUnbound(time), (float)clip.clipIn,
                (float)(clip.clipIn + clip.duration * clip.timeScale));
            var yaw = Mathf.DeltaAngle(firstYaw, SampleYaw(elapsed));
            target.localRotation = initialLocalRotation * Quaternion.AngleAxis(yaw, Vector3.up);
            appliedRotation = true;
        }

        public override void OnPlayableDestroy(Playable playable) => RestoreRotation();

        void RestoreRotation()
        {
            if (!appliedRotation || target == null) return;
            target.localRotation = initialLocalRotation;
            appliedRotation = false;
        }

        float SampleYaw(float time)
        {
            var rotation = new Quaternion(curves[0].Evaluate(time), curves[1].Evaluate(time),
                curves[2].Evaluate(time), curves[3].Evaluate(time));
            return rotation.normalized.eulerAngles.y;
        }
    }
#endif
}
