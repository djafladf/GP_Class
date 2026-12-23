using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GhosMaker : MonoBehaviour
{
    public struct Ghost
    {
        public GameObject ghost;
        public Transform[] trans;
        public Mesh[] mesh;
        public Material shared;
        public float Baked;
        public Ghost(GameObject g,Transform[] t, Mesh[] m, Material s)
        {
            ghost = g; trans = t;
            mesh = m; Baked = 0; shared = s;
        }
    }


    [SerializeField] Transform mTrans;
    [SerializeField] SkinnedMeshRenderer[] skins;
    [SerializeField] Material GhostMat;
    Queue<Ghost> unused = new();
    Queue<Ghost> onused = new();

    private void Awake()
    {
        for (int i = 0; i < 15; i++)
        {
            GameObject root = new GameObject("Ghost");

            Transform[] trans = new Transform[skins.Length];
            Mesh[] meshes = new Mesh[skins.Length];
            Material mt = new Material(GhostMat);
            for (int j = 0; j < skins.Length; j++)
            {
                GameObject obj = new GameObject("GhostPart");
                obj.transform.SetParent(root.transform, false);

                meshes[j] = new Mesh();
                obj.AddComponent<MeshFilter>().sharedMesh = meshes[j];
                MeshRenderer mr = obj.AddComponent<MeshRenderer>();

                int count = Mathf.Max(1, skins[j].sharedMesh.subMeshCount);
                Material[] mats = new Material[count];
                
                for (int k = 0; k < count; k++)
                    mats[k] = mt;
                mr.sharedMaterials = mats;


                trans[j] = obj.transform;
            }

            root.SetActive(false);
            unused.Enqueue(new Ghost(root, trans, meshes,mt));
        }
        rb = 1f / bakeTime;
    }


    void CreateGhost()
    {
        if (!unused.TryDequeue(out var res)) return;

        for (int i = 0; i < skins.Length; i++)
        {
            var skin = skins[i];
            bool visible = skin.enabled && skin.gameObject.activeInHierarchy;

            res.trans[i].gameObject.SetActive(visible);
            if (!visible) continue;

            skin.BakeMesh(res.mesh[i]);

            res.trans[i].SetPositionAndRotation(
                skin.transform.position,
                skin.transform.rotation
            );

            //res.trans[i].localScale = skin.transform.lossyScale;
        }

        res.shared.SetFloat(Rim, 1);
        res.Baked = Time.time;
        res.ghost.SetActive(true);
        onused.Enqueue(res);

        if (GhostClearing == null)
            GhostClearing = StartCoroutine(ClearGhost());
    }


    public void On()
    {
        if (MakingCor == null) MakingCor = StartCoroutine(GhostCall());
    }
    public void Off()
    {
        if (MakingCor != null) { StopCoroutine(MakingCor); MakingCor = null; }
    }
    private void Start()
    {
        On();
    }
    Coroutine MakingCor = null;
    IEnumerator GhostCall()
    {
        while (true)
        {
            CreateGhost();
            yield return GameManager.DotTwo;
        }
    }

    [SerializeField] float bakeTime = 0.1f;
    float rb;
    Coroutine GhostClearing = null;
    int Rim = Shader.PropertyToID("_Fade");
    IEnumerator ClearGhost()
    {
        while (onused.Count > 0)
        {
            int l = 0;
            yield return null; // 0.05f;
            foreach (var j in onused) { if (Time.time - j.Baked > bakeTime) l++; else { j.shared.SetFloat(Rim, 1f - (Time.time - j.Baked) * rb); } }
            for(;l > 0; l--) { var t = onused.Peek(); t.ghost.SetActive(false); unused.Enqueue(t); onused.Dequeue(); } 
        }
        GhostClearing = null;
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
        foreach (var j in onused) { Destroy(j.shared); foreach (var s in j.mesh) Destroy(s); Destroy(j.ghost); }
        foreach (var j in unused) { Destroy(j.shared); foreach (var s in j.mesh) Destroy(s); Destroy(j.ghost); }
    }
}
