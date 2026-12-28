using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [SerializeField] List<CinemachineCamera> FC; // Normal, Lock
    List<CinemachineOrbitalFollow> orbs = new();
    List<CinemachineInputAxisController> inps = new();
    [SerializeField] List<Transform> LockOrbs; // Mid, Aim;


    public Camera MainCam;
    private void Awake()
    {
        GameManager.instance.Camera = this;
        MainCam = GetComponent<Camera>();
        aDeg = 0;
        int l = 0;
        foreach (var j in FC)
        {
            orbs.Add(j.GetComponent<CinemachineOrbitalFollow>());
            inps.Add(j.GetComponent<CinemachineInputAxisController>());
            CRots[l++] = j.GetComponent<CinemachineRotationComposer>();
        }
        foreach (var c in inps[0].Controllers)
        {
            if (c.Name == "Look Orbit X") Conts[0] = c;
            else if (c.Name == "Look Orbit Y") Conts[1] = c;
        }
    }
    Vector3 drLock;
    // Lock Update;

    [SerializeField] Transform Nav;
    [SerializeField] List<GameObject> Pins; // E N W S , Boss;
    [SerializeField] List<GameObject> EPins;
    int[] ddp = { 0, 90, 180, 270 };
    [SerializeField] Transform BossObj;
    List<Transform> DetectObjs = new();
    float aDeg;
    private void LateUpdate()
    {
        if (LockCheck)
        {
            drLock = CurLock.position - LockOrbs[0].position; drLock.y = 0;
            if (drLock.sqrMagnitude >= 1f) orbs[1].HorizontalAxis.Value = Mathf.Atan2(drLock.x, drLock.z) * Mathf.Rad2Deg;
            LockOrbs[1].position = Vector3.Lerp(LockOrbs[0].position, CurLock.position, 0.4f);
        }
        else
        {
            aDeg = Mathf.Repeat(90f - MainCam.transform.eulerAngles.y, 360f);
            float delta;
            for (int i = 0; i < 4; i++)
            {
                delta = Mathf.DeltaAngle(ddp[i], aDeg);
                if (Mathf.Abs(delta) <= 100) { if (!Pins[i].activeInHierarchy) Pins[i].SetActive(true); Pins[i].transform.localPosition = new Vector3((delta + 50) * 10, 0, 0); }
                else if (Pins[i].activeInHierarchy) Pins[i].SetActive(false);
            }
            Vector3 pPos = LockOrbs[0].position;
            Vector3 cnt = BossObj.position - pPos;
            float deg = Mathf.Atan2(cnt.z, cnt.x) * Mathf.Rad2Deg;
            delta = Mathf.DeltaAngle(deg, aDeg);
            if (Mathf.Abs(delta) <= 100) { if (Pins[4].activeInHierarchy) Pins[4].SetActive(true); Pins[4].transform.localPosition = new Vector3((delta + 50) * 10, 0, 0); }
            else if (Pins[4].activeInHierarchy) Pins[4].SetActive(false);
        }

        //foreach (var j in DetectObjs)
        //{
        //    cnt = j.position - pPos;
        //    deg = Mathf.Atan2(cnt.z, cnt.x) * Mathf.Rad2Deg;
        //    delta = Mathf.DeltaAngle(deg, aDeg);
        //    if (Mathf.Abs(delta) <= 100) { EPins[l].SetActive(true); EPins[l].transform.localPosition = new Vector3((delta + 50) * 10, 0, 0); }
        //    l++;
        //    // 일단 l이 Pool 개수 넘어가는건 가정하지 않음
        //}
        //for (int i = l; i < EPins.Count; i++) EPins[i].SetActive(false);
    }
    public void CamFront(ref Vector3 Dir, ref Vector3 _nd)
    {
        Vector3 _f, _r;
        _f = MainCam.transform.forward; _f.y = 0; _f.Normalize();
        _r = MainCam.transform.right; _r.y = 0; _r.Normalize();
        _nd = (_f * Dir.y + _r * Dir.x);
    }
    public void CamFront(Vector3 Dir, ref Vector3 _nd)
    {
        Vector3 _f, _r;
        _f = MainCam.transform.forward; _f.y = 0; _f.Normalize();
        _r = MainCam.transform.right; _r.y = 0; _r.Normalize();
        _nd = (_f * Dir.y + _r * Dir.x);
    }
    [HideInInspector] public Transform CurLock;
    public bool LockCheck = false;
    public void ToLock(Transform To = null)
    {
        if (To != null) CurLock = To;
        if (!AllowSameLock) OnUse.Add(CurLock);
        LockCheck = true;
        FC[1].Priority = 20;
        if (Pins[4].activeInHierarchy) Pins[4].SetActive(false);
        Nav.gameObject.SetActive(false);
    }
    public void UnLock()
    {
        if (LockCheck)
        {
            orbs[0].HorizontalAxis.Value = orbs[1].HorizontalAxis.Value;
            orbs[0].VerticalAxis.Value = orbs[1].VerticalAxis.Value;
            orbs[0].RadialAxis.Value = orbs[1].RadialAxis.Value;
        }
        FC[1].Priority = 0;
        CurLock = null; LockCheck = false;
        OnUse.Clear(); LockPQ.Clear();
        Nav.gameObject.SetActive(true);
    }

    public void ConfineCam(bool ot) => Conts[1].Enabled = Conts[0].Enabled = ot;

    public void CamSetting(int cami = 0, Transform Track = null, Transform Look = null)
    {
        FC[cami].Follow = Track;
        FC[cami].LookAt = Look;

    }
    public void CamSetting(int cami = 0, float fov = 60, bool IsDist = false)
    {
        if (IsDist) orbs[cami].Radius = fov;
        else FC[cami].Lens.FieldOfView = fov;
    }

    public void CamSetting(bool AllowFollow)
    {
        inps[0].enabled = AllowFollow;
    }

    public void ResetSetting(int i = 0)
    {
        if (i == 0) { CamSetting(0, LockOrbs[0], LockOrbs[0]); CamSetting(0, GameManager.GStat.FOV[0]); CamSetting(0, GameManager.GStat.CamDist[0], true); CamSetting(true); }
        else { CamSetting(1, LockOrbs[0], LockOrbs[1]); CamSetting(1, GameManager.GStat.FOV[1]); CamSetting(1, GameManager.GStat.CamDist[1], true); }
    }

    public void ForceCameraMove(Vector3 dir, int cami = 0)
    {
        float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
        float pit = Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
        orbs[cami].HorizontalAxis.Value = yaw;
        orbs[cami].VerticalAxis.Value = pit;
    }

    Vector3 fixedDir = default;
    public void LookRot(Rigidbody rig)
    {
        if (!LockCheck || CurLock == null) return;
        fixedDir = CurLock.position - rig.position; fixedDir.y = 0;
        if (fixedDir.sqrMagnitude < 0.001f) return;
        rig.MoveRotation(Quaternion.LookRotation(fixedDir));
    }

    bool AllowSameLock = false;
    PriorityQueue<Transform, float> LockPQ = new((a, b) => a.Item2 < b.Item2);
    HashSet<Transform> OnUse = new();
    Collider[] Target = new Collider[32];
    [SerializeField] LayerMask EMask = 1 << 7, OMask = (1 << 6) | (1 << 12);
    float LockDist = 20f;
    public void OnLock()
    {
        var OriginPos = LockOrbs[0].position;
        int res = Physics.OverlapSphereNonAlloc(OriginPos, LockDist, Target, EMask);

        Transform tcnt;
        Vector3 pcnt;
        float dist;
        float w = 2; // Max Dist

        LockPQ.Clear(); // Lock On을 한 시점 Dist는 달라질 수 있기에 매번 갱신이 필요하지 않나.
        for (int i = 0; i < res; i++)
        {
            tcnt = Target[i].transform;
            pcnt = Camera.main.WorldToViewportPoint(Target[i].bounds.center);
            if (pcnt.z <= 0 || pcnt.x < 0 || pcnt.x > 1 || pcnt.y < 0 || pcnt.y > 1)
            {
                OnUse.Remove(tcnt);
                continue;
            }
            if (Physics.Linecast(OriginPos, Target[i].bounds.center, OMask)) continue;

            pcnt.x -= 0.5f; pcnt.y -= 0.5f; pcnt.z = 0;
            dist = pcnt.sqrMagnitude;
            if (OnUse.Contains(Target[i].transform)) dist += w;

            LockPQ.push((tcnt, dist));
        }
        if (LockPQ.Count == 0) UnLock();
        else
        {
            var to = LockPQ.pop();
            if (to.Item2 >= 2) UnLock();
            else { CurLock = to.Item1; ToLock(); }
        }
    }


    CinemachineInputAxisController.Controller[] Conts = new CinemachineInputAxisController.Controller[2];
    CinemachineRotationComposer[] CRots = new CinemachineRotationComposer[2];

    public void FOV1(Vector3 value) { FC[0].Lens.FieldOfView = value.x; GameManager.GStat.FOV[0] = value.x; }
    public void FOV2(Vector3 value) { FC[1].Lens.FieldOfView = value.x; GameManager.GStat.FOV[1] = value.x; }
    public void SensH(Vector3 value) { Conts[0].Input.Gain = 3 * value.x; GameManager.GStat.ScrollH = value.x; }
    public void SensV(Vector3 value) { Conts[1].Input.Gain = -2 * value.x; GameManager.GStat.ScrollH = value.x; }
    public void Dist1(Vector3 value) { orbs[0].Radius = value.x; GameManager.GStat.CamDist[0] = value.x; }
    public void Dist2(Vector3 value) { orbs[1].Radius = value.x; GameManager.GStat.CamDist[1] = value.x; }
    public void DampV1(Vector3 value) { CRots[0].Damping.y = value.x; GameManager.GStat.DampV[0] = value.x; }
    public void DampV2(Vector3 value) { CRots[1].Damping.y = value.x; GameManager.GStat.DampV[1] = value.x; }
    public void DampH1(Vector3 value) { CRots[0].Damping.x = value.x; GameManager.GStat.DampH[0] = value.x; }
    public void DampH2(Vector3 value) { CRots[1].Damping.y = value.x; GameManager.GStat.DampH[1] = value.x; }
    public void Shakee(Vector3 value) { }
    public void SetLockDist(Vector3 value) { LockDist = 20f * value.x; GameManager.GStat.LockDist = LockDist; }
    public void SetSameLock(int ll) { AllowSameLock = ll == 1; GameManager.GStat.AllowSameLock = AllowSameLock; }
}
