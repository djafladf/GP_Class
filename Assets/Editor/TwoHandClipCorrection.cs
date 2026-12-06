using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DoubleL
{
    public sealed class TwoHandClipCorrection : EditorWindow
    {
        internal static readonly string[] MuscleNames =
        {
            "Left Arm Down-Up", "Left Arm Front-Back", "Left Arm Twist In-Out",
            "Left Forearm Stretch", "Left Forearm Twist In-Out",
            "Left Hand Down-Up", "Left Hand In-Out"
        };

        [Serializable]
        internal sealed class Profile
        {
            public int version = 1;
            public string referenceClip;
            public float referenceTime;
            public float[] offsets;
        }

        [SerializeField] Animator character;
        [SerializeField] AnimationClip source;
        [SerializeField] Transform weapon;
        [SerializeField] Transform palm;
        [SerializeField] Transform target;
        [SerializeField] TextAsset profile;
        [SerializeField] float[] extra = new float[7];
        [SerializeField] float time;
        [SerializeField] bool matchRotation;
        [SerializeField] bool showOriginal;
        Vector2 scroll;
        Vector2 orbit = new Vector2(160, 10);
        float zoom = 0.9f;
        PreviewRenderUtility preview;
        GameObject previewRoot;
        Vector3 focus;
        string result;
        string error;
        bool refresh = true;

        [MenuItem("Tools/DoubleL/Two-Hand Clip Correction")]
        public static void Open() => GetWindow<TwoHandClipCorrection>("Two-Hand Correction");

        void OnDisable() => ClearPreview();

        void OnGUI()
        {
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                EditorGUILayout.HelpBox("Select a Humanoid Animator with its equipped sword under RightHand.", MessageType.Info);
                using (var changed = new EditorGUI.ChangeCheckScope())
                {
                    character = (Animator)EditorGUILayout.ObjectField("Character Animator", character, typeof(Animator), true);
                    source = (AnimationClip)EditorGUILayout.ObjectField("Clip", source, typeof(AnimationClip), false);
                    weapon = (Transform)EditorGUILayout.ObjectField("Equipped sword", weapon, typeof(Transform), true);
                    palm = (Transform)EditorGUILayout.ObjectField("Left palm marker (optional)", palm, typeof(Transform), true);
                    target = (Transform)EditorGUILayout.ObjectField("Sword grip marker (optional)", target, typeof(Transform), true);
                    profile = (TextAsset)EditorGUILayout.ObjectField("Saved baseline", profile, typeof(TextAsset), false);
                    if (source)
                        time = EditorGUILayout.Slider("Preview time (s)", Mathf.Clamp(time, 0, source.length), 0, source.length);
                    showOriginal = EditorGUILayout.Toggle("Preview original", showOriginal);
                    if (changed.changed) Invalidate();
                }

                try
                {
                    var baseline = ReadProfile(profile);
                    using (var changed = new EditorGUI.ChangeCheckScope())
                    {
                        for (int i = 0; i < MuscleNames.Length; i++)
                            extra[i] = EditorGUILayout.Slider(MuscleNames[i], extra[i], -2, 2);
                        if (changed.changed) Invalidate();
                    }

                    if (profile)
                        EditorGUILayout.LabelField("Sliders adjust the loaded baseline.", EditorStyles.miniLabel);
                    matchRotation = EditorGUILayout.Toggle("Fit grip rotation too", matchRotation);
                    using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || !character || !source || !weapon))
                    {
                        using (new EditorGUI.DisabledScope(!target))
                            if (GUILayout.Button("Fit grip at preview time")) Run(() => Fit(baseline));
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button("Reset sliders"))
                            {
                                Array.Clear(extra, 0, extra.Length);
                                Invalidate();
                            }
                            if (GUILayout.Button("Save baseline")) Run(() => SaveProfile(Combine(baseline)));
                            if (GUILayout.Button("Bake new .anim")) Run(() => Bake(Combine(baseline)));
                        }
                        if (GUILayout.Button("Update preview")) Invalidate();
                    }

                    Rect area = GUILayoutUtility.GetRect(100, 310, GUILayout.ExpandWidth(true));
                    DrawPreview(area, baseline);
                }
                catch (Exception exception)
                {
                    if (profile && GUILayout.Button("Clear baseline"))
                    {
                        profile = null;
                        Invalidate();
                    }
                    EditorGUILayout.HelpBox(exception.Message, MessageType.Error);
                }

                if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
                if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
            }
        }

        void Run(Action action)
        {
            error = result = null;
            try { action(); }
            catch (Exception exception) { error = exception.Message; }
        }

        void Invalidate()
        {
            refresh = true;
            error = result = null;
            Repaint();
        }

        internal static float[] ReadProfile(TextAsset asset)
        {
            if (!asset) return new float[MuscleNames.Length];
            var data = JsonUtility.FromJson<Profile>(asset.text);
            if (data == null || data.version != 1 || data.offsets == null ||
                data.offsets.Length != MuscleNames.Length ||
                data.offsets.Any(value => float.IsNaN(value) || float.IsInfinity(value)))
                throw new InvalidOperationException("Choose a version 1 baseline JSON saved by this tool.");
            return data.offsets;
        }

        float[] Combine(float[] baseline)
        {
            var combined = new float[MuscleNames.Length];
            for (int i = 0; i < combined.Length; i++)
                combined[i] = baseline[i] + extra[i];
            return combined;
        }

        void SaveProfile(float[] offsets)
        {
            ValidateRig();
            using (var probe = new TemporaryClip(BuildClip(source, offsets)))
            {
                if (!offsets.Any(value => Mathf.Abs(value) > 0.00001f))
                    throw new InvalidOperationException("Adjust the reference pose before saving a baseline.");
                string path = EditorUtility.SaveFilePanelInProject("Save baseline", source.name + "_TwoHandBaseline",
                    "json", "Choose a project folder for the reusable baseline.");
                if (string.IsNullOrEmpty(path)) return;
                path = AssetDatabase.GenerateUniqueAssetPath(path);
                var data = new Profile { referenceClip = source.name, referenceTime = time, offsets = offsets };
                File.WriteAllText(path, JsonUtility.ToJson(data, true) + Environment.NewLine);
                AssetDatabase.ImportAsset(path);
                result = "Baseline saved to " + path;
            }
        }

        void Bake(float[] offsets)
        {
            ValidateRig();
            if (!offsets.Any(value => Mathf.Abs(value) > 0.00001f))
                throw new InvalidOperationException("Adjust the pose or load a baseline before baking.");
            string path = EditorUtility.SaveFilePanelInProject("Bake a copy", source.name + "_TwoHand",
                "anim", "Choose a project folder for the corrected copy.");
            if (string.IsNullOrEmpty(path)) return;
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var clip = BuildClip(source, offsets);
            try
            {
                clip.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(clip, path);
                AssetDatabase.SaveAssets();
                EditorGUIUtility.PingObject(clip);
                result = "Baked " + path + ". Scrub the full clip to check both hands.";
            }
            finally
            {
                if (!AssetDatabase.Contains(clip)) DestroyImmediate(clip);
            }
        }

        internal static AnimationClip BuildClip(AnimationClip clip, float[] offsets)
        {
            if (!clip || !clip.humanMotion || clip.legacy)
                throw new InvalidOperationException("Choose a Humanoid animation clip with muscle curves.");

            var bindings = GetArmBindings(clip);
            var copy = Instantiate(clip);
            try
            {
                var changedBindings = new List<EditorCurveBinding>();
                var changedCurves = new List<AnimationCurve>();
                for (int i = 0; i < offsets.Length; i++)
                {
                    float offset = offsets[i];
                    if (Mathf.Abs(offset) < 0.00001f) continue;
                    if (!bindings.TryGetValue(MuscleNames[i], out var binding))
                        throw new InvalidOperationException(clip.name + " has no editable curve for " + MuscleNames[i] + ".");
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    var keys = curve.keys;
                    for (int key = 0; key < keys.Length; key++)
                        keys[key].value += offset;
                    curve.keys = keys;
                    changedBindings.Add(binding);
                    changedCurves.Add(curve);
                }
                if (changedBindings.Count > 0)
                    AnimationUtility.SetEditorCurves(copy, changedBindings.ToArray(), changedCurves.ToArray());
                if (!copy.humanMotion)
                    throw new InvalidOperationException("Unity did not retain the Humanoid curves in the copy.");
                return copy;
            }
            catch
            {
                DestroyImmediate(copy);
                throw;
            }
        }

        static Dictionary<string, EditorCurveBinding> GetArmBindings(AnimationClip clip) =>
            AnimationUtility.GetCurveBindings(clip)
                .Where(binding => binding.type == typeof(Animator) && binding.path == "" && MuscleNames.Contains(binding.propertyName))
                .ToDictionary(binding => binding.propertyName);

        void ValidateRig()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode to use this editor tool.");
            if (!character || !character.avatar || !character.avatar.isValid || !character.isHuman)
                throw new InvalidOperationException("Choose an Animator with a valid Humanoid Avatar.");
            if (!source || !source.humanMotion || source.legacy)
                throw new InvalidOperationException("Choose a Humanoid animation clip with muscle curves.");

            var right = character.GetBoneTransform(HumanBodyBones.RightHand);
            var left = character.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!right || !left || !weapon || weapon == right || !weapon.IsChildOf(right))
                throw new InvalidOperationException("Place the equipped sword below this Animator's RightHand and assign it.");
            if (palm && !palm.IsChildOf(left))
                throw new InvalidOperationException("The palm marker needs to be on LeftHand or a child of LeftHand.");
            if (target && !target.IsChildOf(weapon))
                throw new InvalidOperationException("The grip marker needs to be on the sword or a child of the sword.");

            var attachments = new HashSet<string>();
            for (var bone = weapon; bone != right; bone = bone.parent)
                attachments.Add(AnimationUtility.CalculateTransformPath(bone, character.transform));
            if (target)
                attachments.Add(AnimationUtility.CalculateTransformPath(target, character.transform));
            if (AnimationUtility.GetCurveBindings(source).Any(binding =>
                    attachments.Contains(binding.path) &&
                    (binding.type == typeof(Transform) || binding.propertyName == "m_IsActive")))
                throw new InvalidOperationException("The clip drives the sword, socket or grip marker. Use an unanimated right-hand attachment.");
        }

        void Fit(float[] baseline)
        {
            ValidateRig();
            EnsurePreviewRoot();
            var animator = previewRoot.GetComponent<Animator>();
            Sample(animator, source, time);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var clonePalm = palm ? CloneOf(palm) : left;
            var cloneTarget = CloneOf(target);
            var available = GetArmBindings(source);
            bool[] editable = MuscleNames.Select(available.ContainsKey).ToArray();
            var offsets = FitOffsets(animator, clonePalm, cloneTarget, Combine(baseline), editable, matchRotation);
            offsets = RefineOffsets(animator, source, time, clonePalm, cloneTarget, offsets, editable, matchRotation);
            for (int i = 0; i < extra.Length; i++)
                extra[i] = offsets[i] - baseline[i];
            showOriginal = false;
            Invalidate();
            result = "Fit computed at the selected frame. Compare the baked preview at other times.";
        }

        internal static float[] FitOffsets(Animator animator, Transform palmMarker, Transform gripMarker,
            float[] start, bool[] editable, bool rotate)
        {
            using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
            {
                var pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                var indices = MuscleNames.Select(name => Array.IndexOf(HumanTrait.MuscleName, name)).ToArray();
                var original = indices.Select(index => pose.muscles[index]).ToArray();
                
                
                float scale = Mathf.Max(animator.humanScale, 0.0001f);
                var values = (float[])original.Clone();
                for (int i = 0; i < values.Length; i++)
                    if (editable[i]) values[i] = Mathf.Clamp(values[i] + start[i], -1, 1);

                float Score()
                {
                    float change = 0;
                    for (int i = 0; i < indices.Length; i++)
                    {
                        pose.muscles[indices[i]] = values[i];
                        float delta = values[i] - original[i];
                        change += delta * delta;
                    }
                    handler.SetHumanPose(ref pose);
                    float distance = (palmMarker.position - gripMarker.position).sqrMagnitude / (scale * scale);
                    float angle = rotate ? Quaternion.Angle(palmMarker.rotation, gripMarker.rotation) / 180f : 0;
                    return distance + 0.06f * angle * angle + 0.00012f * change;
                }

                float best = Score();
                for (float step = 0.25f; step >= 0.001f; step *= 0.5f)
                {
                    for (int pass = 0; pass < 18; pass++)
                    {
                        bool improved = false;
                        for (int i = 0; i < values.Length; i++)
                        {
                            if (!editable[i]) continue;
                            float initial = values[i];
                            float winner = initial;
                            for (int sign = -1; sign <= 1; sign += 2)
                            {
                                values[i] = Mathf.Clamp(initial + sign * step, -1, 1);
                                float score = Score();
                                if (score >= best) continue;
                                best = score;
                                winner = values[i];
                                improved = true;
                            }
                            values[i] = winner;
                        }
                        if (!improved) break;
                    }
                }

                return values.Select((value, index) => value - original[index]).ToArray();
            }
        }

        internal static float[] RefineOffsets(Animator animator, AnimationClip source, float time,
            Transform palm, Transform grip, float[] seed, bool[] editable, bool rotate)
        {
            var offsets = (float[])seed.Clone();
            float scale = Mathf.Max(animator.humanScale, 0.0001f);

            float Score()
            {
                using (var probe = new TemporaryClip(BuildClip(source, offsets)))
                    Sample(animator, probe.Value, time);
                float distance = (palm.position - grip.position).sqrMagnitude / (scale * scale);
                float angle = rotate ? Quaternion.Angle(palm.rotation, grip.rotation) / 180f : 0;
                return distance + 0.1f * angle * angle + 0.00005f * offsets.Sum(offset => offset * offset);
            }

            float best = Score();
            for (float step = 0.125f; step >= 0.0039f; step *= 0.5f)
            {
                for (int pass = 0; pass < 8; pass++)
                {
                    bool improved = false;
                    for (int i = 0; i < offsets.Length; i++)
                    {
                        if (!editable[i]) continue;
                        float initial = offsets[i];
                        float winner = initial;
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            offsets[i] = Mathf.Clamp(initial + step * sign, -2, 2);
                            float score = Score();
                            if (score >= best) continue;
                            best = score;
                            winner = offsets[i];
                            improved = true;
                        }
                        offsets[i] = winner;
                    }
                    if (!improved) break;
                }
            }
            return offsets;
        }

        internal static void Sample(Animator animator, AnimationClip clip, float seconds)
        {
            animator.fireEvents = false;
            animator.Rebind();
            var graph = PlayableGraph.Create("TwoHand editor sample");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                playable.SetApplyPlayableIK(false);
                playable.SetTime(Math.Min(seconds, Math.Max(0, clip.length - 0.000001f)));
                var output = AnimationPlayableOutput.Create(graph, "Pose", animator);
                output.SetSourcePlayable(playable);
                graph.Play();
                graph.Evaluate(0);
            }
            finally { graph.Destroy(); }
        }

        void EnsurePreviewRoot()
        {
            if (previewRoot) return;
            if (preview == null)
                preview = new PreviewRenderUtility();
            var container = new GameObject("Two-Hand Preview");
            container.SetActive(false);
            preview.AddSingleGO(container);
            previewRoot = Instantiate(character.gameObject, container.transform, false);
            foreach (var behaviour in previewRoot.GetComponentsInChildren<Behaviour>(true))
                if (behaviour != previewRoot.GetComponent<Animator>()) behaviour.enabled = false;
            foreach (var renderer in previewRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.updateWhenOffscreen = true;
            var animator = previewRoot.GetComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = true;
            previewRoot.SetActive(true);
            container.SetActive(true);
        }

        Transform CloneOf(Transform original) =>
            original == character.transform ? previewRoot.transform :
                previewRoot.transform.Find(AnimationUtility.CalculateTransformPath(original, character.transform));

        void DrawPreview(Rect area, float[] baseline)
        {
            if (!character || !source || !weapon || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ClearPreview();
                return;
            }

            var input = global::UnityEngine.Event.current;
            if (area.Contains(input.mousePosition) && input.type == EventType.MouseDrag && input.button == 0)
            {
                orbit += input.delta * 0.6f;
                orbit.y = Mathf.Clamp(orbit.y, -80, 80);
                input.Use();
                Repaint();
            }
            else if (area.Contains(input.mousePosition) && input.type == EventType.ScrollWheel)
            {
                zoom = Mathf.Clamp(zoom * Mathf.Pow(1.08f, input.delta.y), 0.2f, 4f);
                input.Use();
                Repaint();
            }

            if (input.type != EventType.Repaint) return;
            if (refresh)
            {
                ClearPreview();
                refresh = false;
                try
                {
                    ValidateRig();
                    EnsurePreviewRoot();
                    var animator = previewRoot.GetComponent<Animator>();
                    using (var clip = new TemporaryClip(showOriginal ? null : BuildClip(source, Combine(baseline))))
                        Sample(animator, clip.Value ? clip.Value : source, time);
                    var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    focus = (right.position + left.position) * 0.5f;
                }
                catch (Exception exception)
                {
                    ClearPreview();
                    error = exception.Message;
                    Repaint();
                }
            }

            if (!previewRoot) return;
            var camera = preview.camera;
            var rotation = Quaternion.Euler(orbit.y, orbit.x, 0);
            float scale = Mathf.Max(previewRoot.GetComponent<Animator>().humanScale, 0.1f);
            camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * zoom * scale, rotation);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100;
            preview.ambientColor = Color.gray;
            preview.BeginPreview(area, GUIStyle.none);
            preview.Render(true);
            Texture frame = preview.EndPreview();
            GUI.DrawTexture(area, frame, ScaleMode.StretchToFill, false);
            if (target)
            {
                var left = previewRoot.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
                var palmPosition = palm ? CloneOf(palm).position : left.position;
                var gripPosition = CloneOf(target).position;
                DrawMarker(palmPosition, "Palm", area, Color.cyan);
                DrawMarker(gripPosition, "Grip", area, Color.yellow);
                GUI.Label(new Rect(area.x + 5, area.y + 4, area.width - 10, 20),
                    $"Palm to grip: {Vector3.Distance(palmPosition, gripPosition) * 100:F1} cm", EditorStyles.whiteMiniLabel);
            }
        }

        void DrawMarker(Vector3 point, string label, Rect area, Color color)
        {
            var screen = preview.camera.WorldToViewportPoint(point);
            if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) return;
            var position = new Vector2(area.x + area.width * screen.x, area.y + area.height * (1 - screen.y));
            EditorGUI.DrawRect(new Rect(position.x - 3, position.y - 3, 6, 6), color);
            GUI.Label(new Rect(position.x + 5, position.y - 8, 60, 16), label, EditorStyles.whiteMiniLabel);
        }

        void ClearPreview()
        {
            if (preview != null) preview.Cleanup();
            preview = null;
            previewRoot = null;
        }

        sealed class TemporaryClip : IDisposable
        {
            public AnimationClip Value { get; }
            public TemporaryClip(AnimationClip clip) => Value = clip;
            public void Dispose()
            {
                if (Value) DestroyImmediate(Value);
            }
        }
    }
}
