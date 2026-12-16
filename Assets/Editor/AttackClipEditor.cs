#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

// Place in Assets/Editor. No runtime dependencies or Animator Controller changes.
public sealed class AttackClipEditor : EditorWindow
{
    [SerializeField] AnimationClip clip;
    [SerializeField] GameObject model;
    [SerializeField] float time;
    [SerializeField] bool snap = true;
    [SerializeField] float yaw = 150f, pitch = 12f, zoom = 1f;

    readonly List<AnimationEvent> events = new List<AnimationEvent>();
    int selected = -1;
    bool dirty, playing, loopPreview;
    double lastTick;
    Vector2 scroll;
    string status, previewError;
    PreviewRenderUtility preview;
    GameObject instance;
    PlayableGraph graph;
    AnimationClipPlayable playable;
    Renderer[] renderers;
    bool poseDirty = true;

    [MenuItem("Tools/Animation/Attack Clip Editor")]
    static void Open()
    {
        var window = GetWindow<AttackClipEditor>("Attack Clip Editor");
        window.minSize = new Vector2(460, 580);
        if (Selection.activeObject is AnimationClip chosen)
            window.SelectClip(chosen);
    }

    void OnEnable()
    {
        LoadEvents();
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    void OnDisable()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        playing = false;
        ReleasePreview();
    }

    void OnPlayMode(PlayModeStateChange state)
    {
        playing = false;
        ReleasePreview();
        Repaint();
    }

    float Length => clip ? clip.length : 0f;
    float Fps => clip ? Mathf.Max(1f, clip.frameRate) : 30f;
    int FrameCount => Mathf.RoundToInt(Length * Fps);
    bool ValidSelection => selected >= 0 && selected < events.Count;

    void LoadEvents()
    {
        events.Clear();
        if (clip) events.AddRange(AnimationUtility.GetAnimationEvents(clip));
        selected = -1;
        dirty = false;
        status = null;
        time = Mathf.Clamp(time, 0f, Length);
        poseDirty = true;
    }

    bool ConfirmDiscard()
    {
        return !dirty || EditorUtility.DisplayDialog("Unsaved events",
            "Discard the unsaved event changes?", "Discard", "Keep editing");
    }

    void SelectClip(AnimationClip next)
    {
        if (next == clip || !ConfirmDiscard()) return;
        playing = false;
        ReleasePreview();
        clip = next;
        time = 0f;
        LoadEvents();
    }

    void Tick()
    {
        if (!playing || !clip || EditorApplication.isPlayingOrWillChangePlaymode) return;
        double now = EditorApplication.timeSinceStartup;
        float dt = Mathf.Clamp((float)(now - lastTick), 0f, 0.1f);
        lastTick = now;
        time += dt;
        if (time >= Length)
        {
            if (loopPreview && Length > 0f) time = Mathf.Repeat(time, Length);
            else { time = Length; playing = false; }
        }
        poseDirty = true;
        Repaint();
    }

    float ClampTime(float t, bool useSnap)
    {
        t = Mathf.Clamp(t, 0f, Length);
        if (useSnap && snap && t < Length)
            t = Mathf.Round(t * Fps) / Fps;
        return Mathf.Clamp(t, 0f, Length);
    }

    void Seek(float t, bool useSnap = true)
    {
        playing = false;
        time = ClampTime(t, useSnap);
        poseDirty = true;
        Repaint();
    }

    void OnGUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("Exit Play Mode before editing animation assets.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Animation Event Editor", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            var next = (AnimationClip)EditorGUILayout.ObjectField("Clip", clip, typeof(AnimationClip), false);
            if (next != clip) SelectClip(next);
            using (new EditorGUI.DisabledScope(!(Selection.activeObject is AnimationClip)))
                if (GUILayout.Button("Use Selected", GUILayout.Width(105)))
                    SelectClip(Selection.activeObject as AnimationClip);
        }
        var nextModel = (GameObject)EditorGUILayout.ObjectField("Preview Model", model, typeof(GameObject), false);
        if (nextModel != model)
        {
            model = nextModel;
            ReleasePreview();
        }

        if (!clip || Length <= 0f)
        {
            EditorGUILayout.HelpBox("Select an imported FBX clip or a standalone .anim asset. For a preview, use a compatible model FBX or a visual-only character prefab.", MessageType.Info);
            return;
        }
        EditorGUILayout.LabelField($"{Length:F3} sec  |  {Fps:G} FPS  |  {FrameCount} frames", EditorStyles.miniLabel);
        DrawPreview();
        DrawTransport();
        DrawTimeline();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("+ AttackStart")) AddEvent("AttackStart");
            if (GUILayout.Button("+ AttackEnd")) AddEvent("AttackEnd");
            if (GUILayout.Button("+ Custom")) AddEvent("");
        }

        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        DrawEvents();
        EditorGUILayout.EndScrollView();

        if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(dirty ? "Unsaved changes" : "Saved", EditorStyles.miniLabel, GUILayout.Width(110));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Reload", GUILayout.Width(85)) && ConfirmDiscard()) LoadEvents();
            using (new EditorGUI.DisabledScope(!dirty))
                if (GUILayout.Button("Apply to Clip", GUILayout.Width(125))) SaveEvents();
        }
    }

    void DrawTransport()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("|<", GUILayout.Width(32))) Seek(0f);
            if (GUILayout.Button("<", GUILayout.Width(28))) Seek(time - 1f / Fps);
            if (GUILayout.Button(playing ? "Pause" : "Play", GUILayout.Width(65)))
            {
                if (playing) Seek(time, false);
                else
                {
                    if (time >= Length) Seek(0f);
                    lastTick = EditorApplication.timeSinceStartup;
                    playing = true;
                }
            }
            if (GUILayout.Button(">", GUILayout.Width(28))) Seek(time + 1f / Fps);
            if (GUILayout.Button(">|", GUILayout.Width(32))) Seek(Length);
            GUILayout.FlexibleSpace();
            loopPreview = GUILayout.Toggle(loopPreview, "Loop", GUILayout.Width(55));
            snap = GUILayout.Toggle(snap, "Snap", GUILayout.Width(58));
        }
        EditorGUI.BeginChangeCheck();
        float t = EditorGUILayout.Slider("Normalized Time", time / Length, 0f, 1f);
        if (EditorGUI.EndChangeCheck()) Seek(t * Length);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUI.BeginChangeCheck();
            float sec = EditorGUILayout.FloatField("Seconds", time);
            if (EditorGUI.EndChangeCheck()) Seek(sec, false);
            EditorGUI.BeginChangeCheck();
            int frame = EditorGUILayout.IntField("Frame", Mathf.RoundToInt(time * Fps));
            if (EditorGUI.EndChangeCheck()) Seek(frame / Fps);
        }
    }

    void DrawTimeline()
    {
        Rect r = GUILayoutUtility.GetRect(10f, 44f, GUILayout.ExpandWidth(true));
        r.xMin += 8f; r.xMax -= 8f;
        int control = GUIUtility.GetControlID(487316, FocusType.Passive, r);
        UnityEngine.Event e = UnityEngine.Event.current;
        if (e.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(r, new Color(.14f, .16f, .19f));
            for (int i = 0; i <= 10; i++)
            {
                float x = r.x + r.width * i / 10f;
                EditorGUI.DrawRect(new Rect(x, r.y, 1, 10), Color.gray);
                if (i % 2 == 0)
                    GUI.Label(new Rect(Mathf.Clamp(x - 12, r.x, r.xMax - 25), r.y + 1, 26, 18),
                        (i / 10f).ToString("0.0"), EditorStyles.miniLabel);
            }
            for (int i = 0; i < events.Count; i++)
            {
                float x = r.x + Mathf.Clamp01(events[i].time / Length) * r.width;
                var color = i == selected ? Color.white : events[i].functionName == "AttackStart"
                    ? new Color(.30f, .85f, .48f) : events[i].functionName == "AttackEnd"
                    ? new Color(1f, .46f, .38f) : new Color(.95f, .75f, .30f);
                EditorGUI.DrawRect(new Rect(x - 3f, r.y + 21, 7, 18), color);
            }
            float px = r.x + time / Length * r.width;
            EditorGUI.DrawRect(new Rect(px - 1f, r.y, 2, r.height), new Color(.40f, .75f, 1f));
        }
        if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
        {
            GUIUtility.hotControl = control;
            int hit = -1;
            float best = 8f;
            if (e.mousePosition.y >= r.y + 18f)
                for (int i = 0; i < events.Count; i++)
                {
                    float dx = Mathf.Abs(r.x + events[i].time / Length * r.width - e.mousePosition.x);
                    if (dx < best) { best = dx; hit = i; }
                }
            if (hit >= 0) { selected = hit; Seek(events[hit].time, false); }
            else { selected = -1; Seek((e.mousePosition.x - r.x) / r.width * Length); }
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == control)
        {
            Seek((e.mousePosition.x - r.x) / r.width * Length);
            if (ValidSelection) { events[selected].time = time; dirty = true; }
            e.Use();
        }
        else if (e.type == EventType.MouseUp && GUIUtility.hotControl == control)
        {
            GUIUtility.hotControl = 0;
            e.Use();
        }
    }

    void AddEvent(string function)
    {
        events.Add(new AnimationEvent { functionName = function, time = ClampTime(time, true) });
        selected = events.Count - 1;
        playing = false;
        dirty = true;
    }

    void DrawEvents()
    {
        EditorGUILayout.LabelField($"Events ({events.Count})", EditorStyles.boldLabel);
        for (int i = 0; i < events.Count; i++)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var ev = events[i];
                string name = string.IsNullOrWhiteSpace(ev.functionName) ? "(new event)" : ev.functionName;
                if (GUILayout.Toggle(selected == i, $"{ev.time:F3}s  |  {ev.time / Length:F3}  |  {name}", "Button"))
                {
                    if (selected != i) { selected = i; Seek(ev.time, false); }
                }
                if (GUILayout.Button("X", GUILayout.Width(25)))
                {
                    events.RemoveAt(i);
                    selected = -1;
                    dirty = true;
                    GUIUtility.ExitGUI();
                }
            }
        }
        if (!ValidSelection) return;
        var item = events[selected];
        EditorGUILayout.Space(5);
        EditorGUI.BeginChangeCheck();
        item.functionName = EditorGUILayout.TextField("Function", item.functionName);
        float normalized = EditorGUILayout.FloatField("Event Normalized Time", item.time / Length);
        item.intParameter = EditorGUILayout.IntField("Int", item.intParameter);
        item.floatParameter = EditorGUILayout.FloatField("Float", item.floatParameter);
        item.stringParameter = EditorGUILayout.TextField("String", item.stringParameter);
        item.objectReferenceParameter = EditorGUILayout.ObjectField("Object", item.objectReferenceParameter, typeof(Object), false);
        item.messageOptions = (SendMessageOptions)EditorGUILayout.EnumPopup("Message Options", item.messageOptions);
        if (EditorGUI.EndChangeCheck())
        {
            float newTime = Mathf.Clamp01(normalized) * Length;
            if (Mathf.Abs(newTime - item.time) > .000001f)
            {
                item.time = newTime;
                Seek(newTime, false);
            }
            dirty = true;
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Go to Event")) Seek(item.time, false);
            if (GUILayout.Button("Set to Playhead")) { item.time = ClampTime(time, true); dirty = true; }
        }
    }

    // AnimationClip events use seconds; ModelImporter clip events use normalized time.
    static AnimationEvent CopyEvent(AnimationEvent e, float t)
    {
        return new AnimationEvent
        {
            time = t, functionName = e.functionName, intParameter = e.intParameter,
            floatParameter = e.floatParameter, stringParameter = e.stringParameter,
            objectReferenceParameter = e.objectReferenceParameter, messageOptions = e.messageOptions
        };
    }

    void SaveEvents()
    {
        if (!clip) return;
        foreach (var ev in events)
            if (string.IsNullOrWhiteSpace(ev.functionName))
            {
                EditorUtility.DisplayDialog("Missing function", "All events must have a function name.", "OK");
                return;
            }
        string path = AssetDatabase.GetAssetPath(clip);
        if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
        {
            EditorUtility.DisplayDialog("Read-only asset", "Use an editable clip under Assets/.", "OK");
            return;
        }
        var sorted = new List<AnimationEvent>(events);
        // Stable sort for events on the same frame.
        for (int i = 1; i < sorted.Count; i++)
        {
            var ev = sorted[i]; int j = i - 1;
            while (j >= 0 && sorted[j].time > ev.time) { sorted[j + 1] = sorted[j]; j--; }
            sorted[j + 1] = ev;
        }
        playing = false;
        ReleasePreview();
        try
        {
            if (AssetImporter.GetAtPath(path) is ModelImporter importer)
            {
                var clips = importer.clipAnimations;
                if (clips.Length == 0) clips = importer.defaultClipAnimations;
                int found = -1;
                for (int i = 0; i < clips.Length; i++)
                    if (clips[i].name == clip.name)
                    {
                        if (found >= 0) throw new InvalidOperationException("Duplicate clip names in importer; save manually in FBX Inspector.");
                        found = i;
                    }
                if (found < 0) throw new InvalidOperationException("Matching imported clip not found.");
                if (!EditorUtility.DisplayDialog("Apply FBX events",
                    "This updates the selected clip in the model's import settings and reimports the FBX. Existing events in other clips are preserved.", "Apply", "Cancel")) return;
                string clipName = clip.name;
                float length = Length;
                var importedEvents = new AnimationEvent[sorted.Count];
                for (int i = 0; i < importedEvents.Length; i++)
                    importedEvents[i] = CopyEvent(sorted[i], Mathf.Clamp01(sorted[i].time / length));
                clips[found].events = importedEvents;
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                // Reacquire the clip reference after reimport.
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is AnimationClip candidate && candidate.name == clipName)
                    { clip = candidate; break; }
            }
            else if (path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
            {
                var nativeEvents = new AnimationEvent[sorted.Count];
                for (int i = 0; i < nativeEvents.Length; i++)
                    nativeEvents[i] = CopyEvent(sorted[i], Mathf.Clamp(sorted[i].time, 0f, Length));
                Undo.RecordObject(clip, "Edit Animation Events");
                AnimationUtility.SetAnimationEvents(clip, nativeEvents);
                EditorUtility.SetDirty(clip);
                AssetDatabase.SaveAssetIfDirty(clip);
            }
            else throw new InvalidOperationException("Only ModelImporter clips and standalone .anim files are supported.");
            LoadEvents();
            status = "Applied and reloaded events from the asset.";
        }
        catch (Exception ex)
        {
            status = "Save failed: " + ex.Message;
            Debug.LogException(ex);
        }
    }

    void DrawPreview()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            yaw = EditorGUILayout.Slider("Yaw", yaw, -180f, 180f);
            zoom = EditorGUILayout.Slider("Zoom", zoom, .5f, 3f);
        }
        pitch = EditorGUILayout.Slider("Pitch", pitch, -40f, 60f);
        Rect r = GUILayoutUtility.GetRect(10f, 220f, GUILayout.ExpandWidth(true));
        if (UnityEngine.Event.current.type != EventType.Repaint) return;
        EditorGUI.DrawRect(r, new Color(.12f, .13f, .15f));
        if (!model)
        {
            GUI.Label(r, "Assign a compatible Preview Model above.", EditorStyles.centeredGreyMiniLabel);
            return;
        }
        if (preview == null && string.IsNullOrEmpty(previewError)) BuildPreview();
        if (preview == null || !instance)
        {
            GUI.Label(r, previewError ?? "Preview unavailable", EditorStyles.centeredGreyMiniLabel);
            return;
        }
        try
        {
            if (poseDirty)
            {
                // Prevent a looping clip from wrapping to its first pose at exactly 1.0.
                float sample = Mathf.Min(time, Mathf.Max(0f, Length - .00001f));
                if (graph.IsValid()) { playable.SetTime(sample); graph.Evaluate(0f); }
                else clip.SampleAnimation(instance, sample);
                poseDirty = false;
            }
            Bounds b = new Bounds(instance.transform.position, Vector3.one * .01f);
            bool hasBounds = false;
            foreach (Renderer renderer in renderers)
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (!hasBounds) { b = renderer.bounds; hasBounds = true; }
                else b.Encapsulate(renderer.bounds);
            }
            if (!hasBounds) b = new Bounds(instance.transform.position + Vector3.up, Vector3.one * 2f);
            float radius = Mathf.Max(.05f, b.extents.magnitude);
            float aspect = Mathf.Max(.1f, r.width / Mathf.Max(1f, r.height));
            var camera = preview.camera;
            camera.orthographic = true;
            camera.orthographicSize = radius * 1.12f / Mathf.Min(1f, aspect) / zoom;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            camera.transform.SetPositionAndRotation(b.center - rotation * Vector3.forward * (radius * 4f), rotation);
            camera.nearClipPlane = .001f;
            camera.farClipPlane = radius * 10f + 10f;
            preview.BeginPreview(r, GUIStyle.none);
            try { preview.Render(true); }
            finally { preview.EndAndDrawPreview(r); }
        }
        catch (Exception ex)
        {
            ReleasePreview();
            previewError = "Preview failed; check Console or model rig.";
            Debug.LogException(ex);
        }
    }

    void BuildPreview()
    {
        try
        {
            preview = new PreviewRenderUtility();
            preview.camera.clearFlags = CameraClearFlags.Color;
            preview.camera.backgroundColor = new Color(.12f, .13f, .15f);
            preview.ambientColor = new Color(.5f, .5f, .5f);
            preview.lights[0].intensity = 1.2f;
            preview.lights[0].transform.rotation = Quaternion.Euler(35f, 30f, 0f);
            preview.lights[1].intensity = .7f;
            preview.lights[1].transform.rotation = Quaternion.Euler(340f, 210f, 0f);
            instance = preview.InstantiatePrefabInScene(model);
            if (!instance) throw new InvalidOperationException("Select a model FBX or prefab asset.");
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.SetActive(true);
            // A visual-only prefab is recommended; don't run gameplay behaviours in preview.
            foreach (MonoBehaviour behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour) behaviour.enabled = false;
            foreach (Camera c in instance.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (AudioSource a in instance.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
            foreach (Light l in instance.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (Animation a in instance.GetComponentsInChildren<Animation>(true)) a.enabled = false;
            var animator = instance.GetComponentInChildren<Animator>();
            foreach (Animator a in instance.GetComponentsInChildren<Animator>(true))
            { a.fireEvents = false; a.enabled = a == animator; }
            renderers = instance.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
                if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            if (clip.humanMotion && (!animator || !animator.isHuman || !animator.avatar || !animator.avatar.isValid))
                throw new InvalidOperationException("A Humanoid clip requires a valid Humanoid Avatar on the preview model.");
            if (animator && !clip.legacy)
            {
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph = PlayableGraph.Create("Attack Clip Preview");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                playable.SetSpeed(0d);
                var output = AnimationPlayableOutput.Create(graph, "Preview", animator);
                output.SetSourcePlayable(playable);
                graph.Play();
            }
            poseDirty = true;
        }
        catch (Exception ex)
        {
            ReleasePreview();
            previewError = "Preview unavailable: " + ex.Message;
        }
    }

    void ReleasePreview()
    {
        if (graph.IsValid()) graph.Destroy();
        if (preview != null) { preview.Cleanup(); preview = null; }
        instance = null;
        renderers = null;
        previewError = null;
        poseDirty = true;
    }
}
#endif
