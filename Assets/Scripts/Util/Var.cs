using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

[System.Serializable]
public class Event : UnityEvent<BaseEventData> { }

[System.Serializable]
public class PlayerState
{
    public int wri = 0, wli = 0;
    public int mi = 0, ci = 0;
    public float HP, ST, FP;
    public bool OnCrounch, OnAir, OnDodge, TwoHanded, Running, OnCasting,OnSwap;
    public CurveState cCurve, nCurve;

    public bool OnCurve => cCurve != CurveState.none && !AllowCurve.Contains(cCurve);

    public HashSet<CurveState> AllowCurve = new HashSet<CurveState>(new CurveState[]{ CurveState.cast, CurveState.charge});

    public void Reset()
    {
        HP = GameManager.PStat.RealStat[0]; FP = GameManager.PStat.RealStat[1]; ST = GameManager.PStat.RealStat[2];
        OnCrounch = false; OnAir = false; OnDodge = false; Running = false; OnCasting = false;
        cCurve = nCurve = CurveState.none; 
    }
    public void ResetLoco()
    {
        OnCrounch = false; OnAir = false; OnDodge = false; Running = false;
    }

    public HashSet<CurveState> SlowCurve = new HashSet<CurveState>(new CurveState[] { CurveState.cast, CurveState.charge });
    public float SpeedSet()
    {
        float sp = 1;
        if (Running) sp *= 2.5f;
        if (OnCrounch || SlowCurve.Contains(cCurve)) sp *= 0.75f;
        return sp;
    }
    public bool OnRun => cCurve == CurveState.none && Running;
}

[System.Serializable]
public class PlayerStatus
{
    public int lv = 1;
    public int LConst;
    public int Money = 0;
    // 생, 지, 인, 민, 적, 근
    public int[] Stats;
    public float[] RealStat;
    [JsonIgnore] public List<List<int>> Affect;
    

    public PlayerStatus()
    {
        lv = 1; Money = 0;
        Stats = new int[6] { 10, 99, 10, 10, 10, 10 };
        RealStat = new float[11]; UpdateStat();
        Affect = new List<List<int>>()
        {
            new() { 0, 2, 3 },              // 0 생명력
            new() { 2, 3 },                 // 1 지구력
            new() { 4, 6, 8 },             // 2 인내성
            new() { 5 },                    // 3 민첩성
            new() { 1, 7, 10 },              // 4 적응성
            new() { 9 }                     // 5 근력
        };
    }

    public void Copy(ref PlayerStatus from)
    {
        int i = 0;
        for (i = 0; i < 6; i++) Stats[i] = from.Stats[i];
        for (i = 0; i < 11; i++) RealStat[i] = from.RealStat[i];
        lv = from.lv; Money = from.Money; LConst = from.LConst;
    }

    public void UpdateStat()
    {
        RealStat[0] = HP(); RealStat[1] = FP(); RealStat[2] = Stamina();
        RealStat[3] = Weight(); RealStat[4] = Poise(); RealStat[5] = Speed();
        RealStat[6] = Defense(); RealStat[7] = Defense(false); RealStat[8] = Tolerlance();
        RealStat[9] = Attack(); RealStat[10] = Attack(false);
        LConst = LevelConst(lv + 1);
    }
    public void UpdateStat(int id)
    {
        foreach (var j in Affect[id]) UpdateSpecStat(j);
    }
    /// <summary>
    /// HP,FP,Sta,Wei,Poi,Spee,Def12,Attack12,Tol
    /// </summary>
    public void UpdateSpecStat(int id)
    {
        switch (id)
        {
            case 0: RealStat[id] = HP(); break;
            case 1: RealStat[id] = FP(); break;
            case 2: RealStat[id] = Stamina(); break;
            case 3: RealStat[id] = Weight(); break;
            case 4: RealStat[id] = Poise(); break;
            case 5: RealStat[id] = Speed(); break;
            case 6: RealStat[id] = Defense(); break;
            case 7: RealStat[id] = Defense(false); break;
            case 8: RealStat[id] = Tolerlance(); break;
            case 9: RealStat[id] = Attack(); break;
            case 10: RealStat[id] = Attack(false); break;
        }
        LConst = LevelConst(lv + 1);
    }

    public float HP() => 300f + 20f * F(0);
    public float FP() => 20f + 4 * F(4);
    public float Stamina() => 40 + 2.5f * (0.7f * F(1) + 0.3f * F(0));
    public float Weight() => 50f + F(0) * 0.7f + F(1) * 0.3f;
    public float Poise() => 10f + 0.65f * F(2);
    public float Speed() { var t = F(3); return 1f + 0.25f * Mathf.Clamp01((t-10) / 39.8f); }
    public float Defense(bool IsPhysic = true,float SkinDef = 0) => Mathf.Max(0,2f * F(IsPhysic ? 2 : 4));
    public float Attack(bool IsPhysic = true) => F(IsPhysic ? 5 : 4);
    public float Tolerlance() => F(2);
    public int LevelConst(int lv) 
    {
        if (lv <= 10) return 500 + lv * 10 + lv * lv ;
        else return (int)Math.Floor(0.02 * lv * lv * lv + 3 * lv * lv + 105 * lv - 800);
    }


    float F(int ind)
    {
        float t = Stats[ind];
        if (t <= 30) return t * 1f;
        else if (t <= 60) return 30f + 0.4f * (t - 30);
        else return 42f + 0.2f * (t - 60);
    }
}

[System.Serializable]
public class SettingStatus
{
    // Volume
    public float[] Sounds;

    // Cam (0 : Normal, 1 : Lock
    public float[] FOV;
    public float[] CamDist;
    public float ScrollV;
    public float ScrollH;
    public float[] DampV;
    public float[] DampH;
    public float Shake;

    // GameSetting
    public float LockDist;
    public bool AllowSameLock;
    public float CurveTime;
    public int NextAble;
    public bool SameNext;
    public int CurveChangeType;
    public float RunTime;
    public bool RunToggle;
    public bool AutoLockChange;

    // KeySetting
    public string[] KeyBindings;

    // VideoVar

    public SettingStatus()
    {
        Sounds = new float[6] {100,100,100,100,100,100};
        FOV = new float[2] { 60, 40 };
        CamDist = new float[2] { 4, 4 };
        ScrollV = 1; ScrollH = 1; Shake = 5;
        DampV = new float[2] { 0f,0f};
        DampH = new float[2] { 0f,0f };

        LockDist = 1f; RunTime = 0.2f; CurveTime = 0.9f;
        AllowSameLock = false; SameNext = true;
        RunToggle = false; AutoLockChange = false;
        NextAble = 1; CurveChangeType = 0;

        KeyBindings = new string[19];
    }
}


[System.Serializable]
public class AnimCurve
{
    public CurveState name;
    public CurveType Type => name == CurveState.castFail ? CurveType.Instant : CurveType.Normal;
    public string trigger;
    // Inspec용
    public List<CurveState> ComboAbleInspec;
    public HashSet<CurveState> Combo;
    [FSA(2)] public float[] sted = { 0.6f, 0.9f };
    [FSA(3)] public float[] StUsement;

    public void ResetCombo() {
        Combo = new(); if (ComboAbleInspec == null) ComboAbleInspec = new();
        Combo = new HashSet<CurveState>(ComboAbleInspec); ComboAbleInspec.Clear();
    }
    public void ResetCombo(List<CurveState> cbo) { Combo = new HashSet<CurveState>(cbo); ComboAbleInspec = cbo; }
}

public enum CurveType
{
    Normal,
    Movable,
    Instant
}

public enum CurveState
{
    none,
    dash,
    roll,
    jump,
    rattack,
    lattack,
    rebound,
    urgent,
    overpower,
    charge = 10, // Existing scene and weapon references.
    cast = 11,
    castFail = 12
}

public enum Physic
{
    normal,
    slash,
    strike,
    pierce
}
public enum Elemental
{
    none,
    fire,
    lighting,
    ice,
    corrosion,
    blood,
    originium
}

// 공격 빌드는 다양하게 하되, 방어에서의 다양성은 불필요
// 무기 요구치도 과하게 요구하진 않음
[System.Serializable]
public class DamageType
{
    public Physic[] PType;
    public float[] PRatio;
    public Elemental[] EType;
    public float[] ERatio;
}

[System.Serializable]
public class ItemInfo
{
    // 이거는 Inspec용. 실제 표기랑 상관없음.
    public string Name;
    [HideInInspector] public GameObject obj; // obj를 GameId로 쓸 거임
    [HideInInspector] public int lv;
    [HideInInspector] public Vector2Int InventAt;
}
[System.Serializable]
public class ItemInfo<T> : ItemInfo where T : Item
{
    public T Asset;
    public ItemInfo<T> Clone()  => (ItemInfo<T>)MemberwiseClone();
}


public class Surface
{
    public Renderer renderer;
    public Mesh mesh;
    public Texture2D tex;
    public readonly List<Vector3> vertices = new();
    public int[] triangles;

    Vector3[] bindVertices;
    Vector3[] cachedVertices;
    int[] cachedFrames;
    int[] weightStarts;

    BoneWeight1[] weights;
    Transform[] bones;
    Matrix4x4[] bindposes;
    Matrix4x4[] boneMatrices;

    int frame;
    bool manualSkinning;

    public void Bake()
    {
        if (renderer is SkinnedMeshRenderer sk)
            sk.BakeMesh(mesh, true);

        mesh.GetVertices(vertices);
    }

    public void SetupSkinning()
    {
        if (renderer is not SkinnedMeshRenderer sk)
            return;

        Mesh source = sk.sharedMesh;

        if (!source || source.blendShapeCount > 0 ||
            sk.GetComponent<Cloth>() != null)
            return;

        Transform[] skBones = sk.bones;
        Matrix4x4[] poses = source.bindposes;

        if (skBones.Length == 0 || skBones.Length != poses.Length)
            return;

        foreach (var bone in skBones)
            if (!bone) return;

        var perVertex = source.GetBonesPerVertex();
        var allWeights = source.GetAllBoneWeights();

        if (perVertex.Length != source.vertexCount ||
            allWeights.Length == 0)
            return;

        bindVertices = source.vertices;
        bones = skBones;
        bindposes = poses;
        weights = allWeights.ToArray();

        weightStarts = new int[source.vertexCount + 1];

        for (int i = 0; i < source.vertexCount; i++)
            weightStarts[i + 1] = weightStarts[i] + perVertex[i];

        boneMatrices = new Matrix4x4[bones.Length];
        cachedVertices = new Vector3[source.vertexCount];
        cachedFrames = new int[source.vertexCount];

        manualSkinning = true;
    }

    public void UpdatePose()
    {
        if (!manualSkinning)
        {
            if (renderer is SkinnedMeshRenderer)
                Bake();

            return;
        }

        for (int i = 0; i < bones.Length; i++)
            boneMatrices[i] =
                bones[i].localToWorldMatrix * bindposes[i];

        if (frame == int.MaxValue)
        {
            Array.Clear(cachedFrames, 0, cachedFrames.Length);
            frame = 0;
        }

        frame++;
    }

    public Vector3 GetWorldVertex(int index)
    {
        if (!manualSkinning)
            return renderer.transform.TransformPoint(vertices[index]);

        if (cachedFrames[index] == frame)
            return cachedVertices[index];

        Vector3 p = bindVertices[index];
        Vector3 result = Vector3.zero;

        for (int i = weightStarts[index];
             i < weightStarts[index + 1]; i++)
        {
            BoneWeight1 w = weights[i];

            result += boneMatrices[w.boneIndex]
                .MultiplyPoint3x4(p) * w.weight;
        }

        cachedFrames[index] = frame;
        cachedVertices[index] = result;

        return result;
    }
}

[System.Serializable]
public class DoubleList<T>
{
    public string name;
    public List<T> List;
}
