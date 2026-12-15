using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [SerializeField] Transform[] WeaponHolder; // R, H, Back
    [SerializeField] AudioClip[] audioclips;

    [SerializeField] Rigidbody rigid;
    [SerializeField] Animator ani;
    [SerializeField] Anima anim;
    [SerializeField] InputActionAsset Input;

    Transform mTrans;
    // Player, UI
    InputActionMap IMap,UMap;

    void OnAnimatorMove()
    {
        if (!OnCurve) return;
        Vector3 delta = ani.deltaPosition;
        delta.y = 0;

        rigid.MovePosition(rigid.position + delta);
    }

    private void Awake()
    {
        anim = GetComponent<Anima>(); mTrans = transform.parent;GameManager.instance.Player = mTrans; GameManager.instance.PlayerScript = this;
        MoveAble = true;OnCurve = false;

        IMap = Input.FindActionMap("Player");UMap = Input.FindActionMap("UI"); UMap.Enable();
        data = GameManager.instance.Data;cam = GameManager.instance.Camera; ui = GameManager.instance.UI;
        mf = new TOne<Vector3>(0.05f, SmoothMove, Vector3.zero,Vector3.one).SetEase(Ease.OutQuad).SetType(true);
        cf = new TOne<float>(0.1f, SmothCrouch, 0, 1).SetEase(Ease.OutQuad).SetType(true);
    }
    private void Start()
    {
        UpdateState();
    }

    DataManager data;
    CameraManager cam;
    UIManager ui;
    public void UpdateState()
    {
        MoveSpeed = GameManager.PStat.RealStat[5] * 2;
        anim.SetFloat("ActionSpeed", GameManager.PStat.RealStat[5]);
        CurHP = GameManager.PStat.RealStat[0]; CurST = GameManager.PStat.RealStat[2];
    }

    #region Transform
    float MoveSpeed = 2f;
    [SerializeField] bool OnCurve = true, Grounded = false, MoveAble = false;
    [SerializeField] LayerMask MoveObstacleMask;
    Vector3 NextDir = Vector3.zero, camF = default, camR = default,Dir;
    int mKey = -1; TOne<Vector3> mf;
    Vector3 DirSub;

    void SmoothMove(Vector3 pos)
    {
        Dir = pos;
        if (!OnCurve) { anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y); }
    }
    void OnMove(InputValue value)
    {
        DirSub = value.Get<Vector2>();
        anim.SetBool("OnMove", !DirSub.Equals(Vector2.zero) && Grounded);
        if (Dir == DirSub) return;
        GameManager.instance.tick.Cancle<Vector3>(mKey); mKey = -1;
        mf = mf.SetAB(Dir,DirSub);
        mKey = GameManager.instance.tick.Regist(mf);
    }
    void SmothCrouch(float t)
    {
        onCrouch = t;
        anim.SetFloat("Crouch", onCrouch);
    }
    bool oc = false;
    int cKey = -1; float onCrouch = 0; TOne<float> cf;
    void OnCrouch(InputValue value)
    {
        oc = oc == false;
        GameManager.instance.tick.Cancle<float>(cKey); cKey = -1;
        cf = cf.SetAB(onCrouch,oc?1:0);
        cKey = GameManager.instance.tick.Regist(cf);
    }

    private void FixedUpdate()
    {
        UpdateGrounded();
        if (!MoveAble || (OnCurve)) return;
        if (!Dir.Equals(Vector2.zero))
        {
            camF = Camera.main.transform.forward; camF.y = 0; camR = Camera.main.transform.right; camR.y = 0;
            NextDir = (camF * Dir.y + camR * Dir.x); NextDir.Normalize();
            if (cam.LockCheck && (!OnRunning)) LockRot();
            else MoveRot();

            if(OnRunning) 
            {
                if (CurST <= 0) { CurST = 0;  OnRunning = false; anim.SetBool("OnRun", false); IsDodge = false; }
                else { var stuse = Time.fixedDeltaTime * 20f; ui.CharPoint(2, stuse); CurST -= stuse; }
            }
            float moveDist = Time.fixedDeltaTime * MoveSpeed  * (OnRunning ? 2.5f : 1); //* BuffAmount[2]
            var ray = Physics.Raycast(origin: mTrans.position + Vector3.up, direction: NextDir, maxDistance: moveDist + 0.3f, layerMask: MoveObstacleMask, queryTriggerInteraction: QueryTriggerInteraction.Ignore);
            if (!ray) rigid.MovePosition(rigid.position + NextDir * moveDist);
        }
    }
    Quaternion rot;
    void LockRot()
    {
        cam.LookRot(rigid);
    }
    void MoveRot()
    {
        if (NextDir.sqrMagnitude < 0.01f) return;
        rot = Quaternion.LookRotation(NextDir);
        rigid.MoveRotation(Quaternion.RotateTowards(rigid.rotation,rot, 540f * Time.fixedDeltaTime));
    }
    void OnLock(InputValue val)
    {
        if (!MoveAble) return;
        cam.OnLock();
        anim.SetFloat("OnLock", cam.LockCheck ? 1 : 0);
    }
    #endregion
    #region InputSystems
    #region Curve
    // Attack, Dodge
    [SerializeField] CurveState curCurv = CurveState.none;
    [SerializeField] CurveState PInp = CurveState.none;
    AnimCurve curStateInfo = null;
    /// <summary>
    /// 0 : Fail, 1 : Success, 2 : Reserve
    /// </summary>
    int SetAnimCurve(CurveState state)
    {
        if (!MoveAble || state == CurveState.none|| _OnChangeWeapon) return 0;
        if (OnCurve) return ui.ComboAdd(ref curCurv,state);
        
        return StartCurve(state);
    }

    int[] AttackLevel = { 0,0 };
    int StateL = 1;

    int StartCurve(CurveState state,bool IsCombo = false)
    {
        if (!IsCombo)
        {
            if (state == CurveState.none) return 0;
            if (!CanPayCurve(state)) return 0;
        }
        OnCurve = true; curCurv = state; int aci = 0;
        if (curCurv == CurveState.rattack) { RWeapon[wri].script?.EffectOn(AttackLevel[0]); aci = wri; } else if (curCurv == CurveState.lattack) { LWeapon[wli].script?.EffectOn(AttackLevel[1]); aci = wli; }
        if (state == CurveState.jump) { JumpForce();Jumping = true; LeftGround = false; }
        ui.CharPoint(2, curStateInfo.StUsement[aci]);
        CurST -= curStateInfo.StUsement[aci];

        Vector3 _nd = default;
        if (cam.LockCheck)
        {
            if (Dir == Vector3.zero) _nd = mTrans.forward;
            else cam.CamFront(ref Dir, ref _nd);
            Vector3 face = Camera.main.transform.forward; face.y = 0f;
            if (face.sqrMagnitude > 0.0001f) rigid.rotation = Quaternion.LookRotation(face);
        }
        else
        {
            if (Dir != Vector3.zero)
            {
                cam.CamFront(ref Dir, ref _nd);
                if (_nd.sqrMagnitude > 0.0001f) rigid.rotation = Quaternion.LookRotation(_nd);
            }
        }

        AnimatorStateInfo before = ani.GetCurrentAnimatorStateInfo(0);

        string nextTrigger;
        if (state == CurveState.lattack || state == CurveState.rattack) nextTrigger = IsCombo ? "Combo" : curStateInfo.trigger;
        else nextTrigger = curStateInfo.trigger;
        anim.SetTrigger(nextTrigger);
        if (CheckCurState == null && state != CurveState.jump) CheckCurState = StartCoroutine(CheckEndCurve(before.fullPathHash,before.normalizedTime));
        return 1;
    }

    bool CanPayCurve(CurveState n)
    {
        if (n == CurveState.rattack || n == CurveState.lattack)
        {
            var rol = n == CurveState.rattack ? 0 : 1;
            var CurWeapon = n == CurveState.rattack ? RWeapon[wri] : LWeapon[wli];
            CAI = CurWeapon.script.GetNextInfo(curCurv, ref AttackLevel[rol], onDouble, curCurv == CurveState.none && OnRunning);
            if (CurST >= CAI.StUsement)
            {
                if (curCurv == CurveState.rattack ||curCurv == CurveState.lattack)StateL ^= 1;
                else StateL = 0;
                anim.ChangeClip(CAI.Clip, $"Attack{StateL + 1}");
                curStateInfo = data.GetCurve(n); curStateInfo.StUsement[(n==CurveState.rattack ? wri : wli)] = CAI.StUsement;
                return true;
            }
            else return false;
        }
        else
        {
            var nState = data.GetCurve(n);
            if (CurST >= nState.StUsement[0]) { curStateInfo = nState; return true; }
            else return false;
        }
    }

    AttackClip CAI;
    public void SetComboStartTime(Vector3 var) { ComboStartTime = var.x; GameManager.GStat.CurveTime = var.x; }
    float ComboStartTime = 0.6f;
    Coroutine CheckCurState = null;
    IEnumerator CheckEndCurve(int oldH, float oldT)
    {
        const int layer = 0;
        AnimatorStateInfo stt = default;
        // 새 실행 확인
        while (true)
        {
            yield return null;
            if (ani.IsInTransition(layer)) continue;
            stt = ani.GetCurrentAnimatorStateInfo(layer);

            if (!stt.IsTag("Curve")) continue;

            // 이전 State와 다르거나, 같은 State를 처음부터 재생한 경우
            if (stt.fullPathHash != oldH ||stt.normalizedTime + 0.05f < oldT) break;
        }

        int aci = 0;
        float st,ed;
        bool cc;
        if(curCurv == CurveState.rattack || curCurv == CurveState.lattack)
        {
            st = CAI.PlayTime[0]; ed = st + (CAI.PlayTime[1] - st) * ComboStartTime; aci = curCurv == CurveState.rattack ? wri : wli;
        }
        else { st = 0.6f; ed = 0.6f + (1 - ComboStartTime) * 0.3f; }
        // 추후 구조 고려해봄
        // else if (curStateInfo.UseInternalTime) { st = curStateInfo.ComboTime.List[0]; ed = curStateInfo.ComboTime.List[1]; }

        // 선딜 구간
        while (stt.normalizedTime < st) { yield return null; stt = ani.GetCurrentAnimatorStateInfo(layer); }
        // 콤보 가능 구간
        do
        {
            yield return null;
            stt = ani.GetCurrentAnimatorStateInfo(layer);
            PInp = ui.GetNextCombo();
            if (PInp == CurveState.none) continue;
            if (!curStateInfo.Combo.Contains(curCurv))continue;
            cc = data.GetCurve(PInp).Combo.Contains(curCurv);
            if (!cc) break;
            if (CanPayCurve(PInp))
            {
                var nt = PInp;
                PInp = ui.ComboConsume();
                CheckCurState = null;
                EndCurve(false);
                StartCurve(nt, true);
                yield break;
            }
        } while (stt.normalizedTime < ed);

        int curveHash = stt.fullPathHash;
        // 후딜 구간(사실상 다음 Curve로 이동이 됬으면 위에서 이미 break됬기 때문에 굳이 추가 검사가 필요없음)
        while (!ani.IsInTransition(layer) &&
       ani.GetCurrentAnimatorStateInfo(layer).fullPathHash == curveHash)
        {
            yield return null;
        }

        // Combo없이 초기로 Inst
        AttackLevel[0] = AttackLevel[1] = 0; StateL = 1;
        PInp = CurveState.none;ui.ClearCombo();
        CheckCurState = null; EndCurve();
    }

    void EndCurve(bool startPending = true)
    {
        if (curCurv == CurveState.none) return;
        if (curCurv == CurveState.rattack) RWeapon[wri].script?.EffectOff(AttackLevel[0]); else if (curCurv == CurveState.lattack) LWeapon[wli].script?.EffectOff(AttackLevel[1]);
        FinishCurve(curCurv, startPending);
    }


    void FinishCurve(CurveState state, bool startPending = true)
    {
        anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y);
        OnCurve = false; curCurv = CurveState.none; 
        if (startPending && PInp != CurveState.none)
        {
            PInp = ui.ComboConsume();
            SetAnimCurve(PInp);
        }
    }
    #endregion
    #region Dodge A Run
    WaitForSecondsRealtime DodgeGap = new WaitForSecondsRealtime(0.3f);
    public void SetDodgeGap(Vector3 g) { DodgeGap = new WaitForSecondsRealtime(g.x); GameManager.GStat.RunTime = g.x; }
    bool ToggleRun = false;
    public void ToggleRunType(int type) { ToggleRun = type == 1; GameManager.GStat.RunToggle = ToggleRun; }
    bool IsDodge = false;
    bool OnRunning = false;

    Coroutine DodgeCor = null;
    bool DodgeHolded = true;
    IEnumerator DodgeCheck()
    {
        DodgeHolded = true;
        yield return DodgeGap;
        if(IsDodge && MoveAble)
        {
            DodgeHolded = false;
            if (ToggleRun) OnRunning = OnRunning == false;
            else OnRunning = true;
            anim.SetBool("OnRun", OnRunning);
        }
        DodgeCor = null;
    }

    // Dodge + Run
    void OnDodge(InputValue value)
    {
        if (value.isPressed)
        {
            if (!MoveAble || IsDodge || CurST < Time.deltaTime) return;
            IsDodge = true;
            DodgeCor = StartCoroutine(DodgeCheck());
        }
        else
        {
            if (!IsDodge) return;
            IsDodge = false;
            if(DodgeCor != null) { StopCoroutine(DodgeCor); DodgeCor = null; DodgeGap.Reset(); }
            if (DodgeHolded) SetAnimCurve(CurveState.roll);
            if (!ToggleRun) OnRunning = false; anim.SetBool("OnRun", OnRunning);
        }
    }
    #endregion
    #region Jump
    [SerializeField] bool Jumping = false, LeftGround = false;
    float GroundRadius = 0.1f;
    [SerializeField] LayerMask GroundMask;
    [SerializeField] Transform GroundCheck;
    void UpdateGrounded()
    {
        Vector3 pos = GroundCheck != null ? GroundCheck.position : mTrans.position;
        bool touchingGround = Physics.CheckSphere(pos, GroundRadius, GroundMask, QueryTriggerInteraction.Ignore);
        if (Jumping)
        {
            if (!touchingGround) LeftGround = true;
            if (LeftGround && touchingGround &&rigid.linearVelocity.y <= 0.05f)
            {
                Jumping = false;LeftGround = false;
                anim.SetBool("OnMove",Dir.sqrMagnitude > 0.0001f);
                if (curCurv == CurveState.jump) FinishCurve(CurveState.jump);
            }
        }

        Grounded = touchingGround;
        anim.SetBool("Grounded", Grounded);
    }
    void OnJump(InputValue value)
    {
        if (!value.isPressed ||!MoveAble ||!Grounded ||OnCurve ||Jumping) return;
        Vector3 leftRayOrigin  = mTrans.position + new Vector3(-0.05f, 0.05f, 0),
                rightRayOrigin = mTrans.position + new Vector3(0.05f, 0.05f, 0);

        if (Physics.Raycast(rightRayOrigin, Vector3.down, 0.15f, GroundMask) ||Physics.Raycast(leftRayOrigin, Vector3.down, 0.1f, GroundMask))
        {
            Jumping = true;
            SetAnimCurve(CurveState.jump);
        }
    }
    void JumpForce()
    {
        rigid.AddForce(Vector2.up * 5,ForceMode.Impulse);
    }
    #endregion
    #region Interact
    void OnInteract(InputValue value)
    {
        if (OnCurve || !MoveAble) return;
        ui.InteractFunc();
    }
    public void OnCancel(InputValue value)
    {
        if (value.isPressed) GameManager.instance.OnCancleEvent();
    }
    public void OnSelect(InputValue value)
    {
        if (value.isPressed) GameManager.instance.OnAcceptEvent();
    }
    #endregion
    #region Rest
    int RestKey = -1;
    public void OnRest(Transform trans,FireLit f = null)
    {
        RestKey = GameManager.instance.CERegist(null);
        if (cFire == null) cFire = f;
        cam.CamSetting(AllowFollow: false);
        //anim.SetLayerWeight(1, 0); anim.SetLayerWeight(2, 0);
        MoveAble = false;
        ui.FadeInOut(t:3);
        anim.SetTrigger("Rest");
        RHolder.gameObject.SetActive(false); LHolder.gameObject.SetActive(false);
    }
    public void RestEndStart()
    {
        CurHP = GameManager.PStat.RealStat[0]; CurFP = GameManager.PStat.RealStat[1];  CurST = GameManager.PStat.RealStat[2];
        data.Theresia.DisApeear();
        ui.FadeInOut(t:3);
        ui.ToggleRest(false);
        anim.SetTrigger("Combo");
    }

    public void RestEnd()
    {
        cFire = null;
        RHolder.gameObject.SetActive(true); LHolder.gameObject.SetActive(true);
        GameManager.instance.CECancle(RestKey);
        GameManager.instance.OnCutScene();
        ui.FadeInOut(1,1);
        cam.ResetSetting();
        ui.ToggleInUI(true);
        //anim.SetLayerWeight(1, onDouble ? 0 : 1); anim.SetLayerWeight(2, onDouble ? 1 : 0);
        MoveAble = true;
    }
    public void RestFader() { cFire.RestSetting(); }

    public void Greating(bool t = true) { anim.SetTrigger("Great"); if (t) cFire.LevelCamSetting(); else cFire.NormalCamSetting(); }
    #endregion
    #region Lit
    FireLit cFire = null;
    public void LitStart(FireLit f)
    {
        cFire = f;

        ToggleAction();
        anim.SetTrigger("OnLit");
    }

    public void MidLit()
    {
        cFire.LitEnd();
    }

    void StopCut()
    {
        ToggleAction(false);
    }

    #endregion
    #region Weapon
    bool _OnChangeWeapon = false;
    [HideInInspector] public int wri = 0, wli = 0;
    List<ItemInfo<Weapon>> RWeapon = new () { null,null,null}, LWeapon = new () { null, null, null };
    public TrailContainer trail;
    [SerializeField] Transform RHolder, LHolder, BHolder;
    public void AddWeapon(int id, ItemInfo<Weapon> wt,bool R)
    {
        var cw = R ? RWeapon : LWeapon; var ch = R ? RHolder : LHolder;
        cw[id] = wt; wt.obj.transform.parent = ch; wt.obj.transform.localPosition = Vector3.zero; wt.obj.transform.localEulerAngles = wt.Asset.InitRot;
        wt.obj.SetActive(id == (R ? wri : wli));
        
        if (R)
        {
            anim.ChangeClip(id * 2, wt.Asset.loco[0]); if (wt.Asset.AllowTH) anim.ChangeClip(id * 2 + 1, wt.Asset.loco[1]);
            if (id == wri) { cwri = wri; anim.ChangeWeapon(wri); data.GetCurve(CurveState.rattack).ResetCombo(wt.Asset.CanFrom); }
        }
    }
    // 이거는 Slider나 Palet의 범용성을 위해서 구분해놔야됨.
    // 효과용(무기 교체하는 효과만)
    int cwri = 0;
    public void JustChangeRWeapon(int dr)
    {
        if (cwri == dr) return;
        RWeapon[cwri].obj.SetActive(false); cwri = dr; RWeapon[cwri].obj.SetActive(true);
        anim.SetWeight(2,1); anim.SetTrigger("RSwap");
    }
    public void JustChangeLWeapon(int dr)
    {
        if (wli == dr) return;
        LWeapon[wli].obj.SetActive(false); wli = dr; LWeapon[wli].obj.SetActive(true);
    }
    // 진짜 변경용
    public void RealChangeRWeapon(bool ccc = true)
    {
        if (wri == cwri && ccc) return; wri = cwri;
        onDouble = false; anim.SetWeight(1, 0); anim.SetWeight(2, 0);
        RWeapon[wri].obj.SetActive(true);
        data.GetCurve(CurveState.rattack).ResetCombo(RWeapon[wri].Asset.CanFrom);
        anim.ChangeWeapon(wri); _OnChangeWeapon = false;
    }
    public void RealChangeLWeapon()
    {
    }
    float CatchScroll = -1f;

    bool opv = false;
    public void OnPalet(InputValue value)
    {
        if (!MoveAble || OnCurve) return;
        if (opv & value.isPressed) return;
        if(ui.DynSwap) _OnChangeWeapon = true;
        opv = value.isPressed;
        ui.TogglePalet(opv);
    }
    void OnScroll(InputValue value)
    {
        if (Time.time - CatchScroll < 0.1f || OnCurve) return;
        var scrollV = value.Get<float>(); if (scrollV == 0) return;
        if (ui.Slide(scrollV > 0)) { CatchScroll = Time.time; _OnChangeWeapon = true; }
    }
    bool onDouble = false;
    void OnDouble(InputValue value)
    {
        if (!value.isPressed || !MoveAble || OnCurve || Jumping || !RWeapon[wri].Asset.AllowTH) return;
        AttackLevel[0] = AttackLevel[1] = 0;
        onDouble = onDouble == false;
        anim.ChangeWeapon(wri,onDouble?1:0);
        //anim.SetLayerWeight(1, onDouble ? 1 : 0); anim.SetLayerWeight(2, onDouble ? 0 : 1);
    }
    void OnRHand(InputValue value)
    {
        if (value.isPressed)  SetAnimCurve(CurveState.rattack);
    }
    void OnLHand(InputValue value)
    {
        //if (value.isPressed) SetAnimCurve(CurveState.lattack);
    }
    #endregion
    #endregion
    int OffCount = 0;
    public void ToggleAction(bool off = true)
    {
        if (off) { IMap.Disable(); OffCount++; }
        else
        {
            OffCount--; if (OffCount < 0) OffCount = 0;
            if(OffCount == 0) IMap.Enable();
        }
    }

    #region stat
    public float CurHP = 10, CurST = 1, CurFP = 1, LastHit = -100f, HitAble = -100f;
    public void HealSta(float amount)
    {
        CurST = Mathf.Min(GameManager.PStat.RealStat[2], CurST + amount);
    }
#endregion
}
