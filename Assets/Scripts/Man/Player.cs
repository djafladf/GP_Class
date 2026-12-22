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
        if (!OnCurve || curCurv == CurveState.rebound) return;
        Vector3 delta = ani.deltaPosition;
        delta.y = 0;

        rigid.MovePosition(rigid.position + delta);
    }

    private void Awake()
    {
        anim = GetComponent<Anima>(); mTrans = transform.parent;GameManager.instance.Player = mTrans; GameManager.instance.PlayerScript = this;
        MoveAble = true;OnCurve = false;

        IMap = Input.FindActionMap("Player");UMap = Input.FindActionMap("UI"); UMap.Enable();
        data = GameManager.instance.Data;cam = GameManager.instance.Camera; ui = GameManager.instance.UI; tick = GameManager.instance.tick;
        mf = new TOne<Vector3>(0.05f, SmoothMove, Vector3.zero,Vector3.one).SetEase(Ease.OutQuad).SetType(true);
        cf = new TOne<float>(0.2f, SmothCrouch, 0, 1).SetEase(Ease.OutQuad).SetType(true);
        chf = new TOne<float>(0.2f, SmoothCharge, 0, 1).SetEase(Ease.Linear).SetType(true);
    }
    private void Start()
    {
        UpdateState();
    }

    DataManager data;
    CameraManager cam;
    UIManager ui;
    TickManager tick;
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
    TOne<Vector3> mf;

    void SmoothMove(Vector3 pos)
    {
        Dir = pos;
        if (!OnCurve) { anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y); }
    }
    void OnMove(InputValue value)
    {
        Vector3 DirSub = value.Get<Vector2>();
        anim.SetBool("OnMove", !DirSub.Equals(Vector2.zero) && Grounded);
        if (Dir == DirSub) return;
        mf = mf.SetAB(Dir,DirSub);
        tick.Regist(mf);
    }
    void SmothCrouch(float t)
    {
        onCrouch = t;
        anim.SetFloat("Crouch", onCrouch);
    }
    bool oc = false;
    float onCrouch = 0; TOne<float> cf;
    void OnCrouch(InputValue value)
    {
        oc = !oc;
        cf.SetAB(onCrouch, oc ? 1 : 0).SetTo((oc ? 1 - onCrouch : onCrouch) * 0.2f);
        tick.Regist(cf);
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
        //if (state == CurveState.none) return 0;
        if (curCurv != CurveState.none && !data.GetCurve(curCurv).Combo.Contains(state)) return 0;
        if (_OnChangeWeapon) return 0;
        //if (!MoveAble  || _OnChangeWeapon) return 0;
        if (OnCurve) return ui.ComboAdd(ref curCurv,state);
        
        return StartCurve(state);
    }

    int[] AttackLevel = { 0,0 };
    int StateL = 1;

    int StartCurve(CurveState state,bool IsCombo = false)
    {
        if (!IsCombo && !CanPayCurve(state)) return 0;

        if (curCurv == CurveState.charge) ChargeEnd();

        OnCurve = true;
        curCurv = state;
        //if (state == CurveState.jump) { JumpForce(); Jumping = true; LeftGround = false; }

        float cost;
        if (IsAttack(state)) cost = CAI.StUsement;
        else cost = curStateInfo.StUsement[0];
        ui.CharPoint(2, cost);
        CurST -= cost;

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

        anim.SetTrigger(IsAttack(state) && IsCombo ? "Combo" : curStateInfo.trigger);
        if (CheckCurState == null && state != CurveState.jump) CheckCurState = StartCoroutine(CheckEndCurve(before.fullPathHash,before.normalizedTime));
        return 1;
    }

    bool IsAttack(CurveState state) => state == CurveState.rattack || state == CurveState.lattack;

    bool CanPayCurve(CurveState state)
    {
        var curve = data.GetCurve(state);
        if (!IsAttack(state))
        {
            if (CurST < curve.StUsement[0]) return false;
            curStateInfo = curve;
            return true;
        }

        bool right = state == CurveState.rattack;
        var weapon = right ? Right : Left;
        if (!weapon) return false;

        // A failed stamina check must not advance the queued combo.
        int hand = right ? 0 : 1;
        int nextLevel = AttackLevel[hand];
        var attack = weapon.GetNextInfo(curCurv, ref nextLevel, onDouble, curCurv == CurveState.none && OnRunning);
        if (attack == null || !attack.Clip || CurST < attack.StUsement) return false;

        AttackLevel[hand] = nextLevel;
        CAI = attack;
        curStateInfo = curve;
        StateL = IsAttack(curCurv) ? StateL ^ 1 : 0;
        anim.ChangeClip(attack.Clip, $"Attack{StateL + 1}"); anim.ChangeClip(attack.Clip, "Rebound");
        return true;
    }

    // The next combo is selected before EndCurve closes the previous attack.
    AttackClip CAI;
    public void SetComboStartTime(Vector3 var) { ComboStartTime = var.x; GameManager.GStat.CurveTime = var.x; }
    float ComboStartTime = 0.6f;
    Coroutine CheckCurState = null;

    // 역행은 일단은 보편적 사용 가능은 하니까.
    IEnumerator CheckEndCurve(int oldH, float oldT, bool IsReverse = false)
    {
        AnimatorStateInfo stt = default;

        // 새 실행 확인
        while (true)
        {
            yield return null;
            if (ani.IsInTransition(0)) continue;
            stt = ani.GetCurrentAnimatorStateInfo(0);

            if (!stt.IsTag("Curve")) continue;

            // 이전 State와 다르거나, 같은 State를 처음부터 재생한 경우
            if (stt.fullPathHash != oldH ||stt.normalizedTime + 0.05f < oldT) break;
        }
        if (IsReverse) print("Step1");
        float st,ed;
        bool cc;
        if (IsAttack(curCurv))
        {
            st = CAI.PlayTime[0]; ed = st + (CAI.PlayTime[1] - st) * (IsReverse ? 1 : ComboStartTime);
        }
        else 
        {
            st = curStateInfo.sted[0]; ed = st + ((curStateInfo.sted[1] - curStateInfo.sted[0])) * (IsReverse ? 1 : ComboStartTime);
        }
        int rev = IsReverse ? -1 : 1; if (IsReverse) (st, ed) = (-ed, -st);
        // 선딜 구간, Reverse 시 역전
        //if (IsReverse) print($"Step2 : {st}, {ed}");
        //if (IsReverse) print($"{stt.normalizedTime} : {st}");
        while (stt.normalizedTime * rev < st)
        {
            //if (IsReverse) print($"{stt.normalizedTime * rev} : {st}");
            yield return null; stt = ani.GetCurrentAnimatorStateInfo(0); 
        }
        //if (IsReverse) print("Step3");
        // 콤보 가능 구간
        do
        {
            yield return null;
            stt = ani.GetCurrentAnimatorStateInfo(0);
            PInp = ui.GetNextCombo();
            if (PInp == CurveState.none) continue;
            cc = curStateInfo.Combo.Contains(curCurv); if (!cc)continue;
            cc = data.GetCurve(PInp).Combo.Contains(curCurv); if (!cc) continue;
            if (CanPayCurve(PInp))
            {
                var nt = PInp;
                PInp = ui.ComboConsume();
                CheckCurState = null;
                FinishCurve(curCurv,false);
                StartCurve(nt, true);
                yield break;
            }
        } while (stt.normalizedTime < ed);

        //if (IsReverse) print("Step4");

        if (IsReverse) anim.SetTrigger("Reverse");
        int curveHash = stt.fullPathHash;
        // 후딜 구간
        while (!ani.IsInTransition(0) &&
       ani.GetCurrentAnimatorStateInfo(0).fullPathHash == curveHash)
        {
            yield return null;
        }

        // Combo없이 초기로 Inst
        AttackLevel[0] = AttackLevel[1] = 0; StateL = 1; OnRebound = false;
        PInp = CurveState.none;ui.ClearCombo();
        CheckCurState = null; FinishCurve(curCurv);
    }

    // 이거는 아마 예전에 Jumping쪽 System 만들다가 넣어졌던걸로 기억하는대 나중에 지울 생각 해야될듯?
    //void EndCurve(bool startPending = true)
    //{
    //    if (curCurv == CurveState.none) return;
    //    //activeWeapon.EffectOff(activeLevel);
    //    FinishCurve(curCurv, startPending);
    //}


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
    // Jump는 시스템 자체를 좀 많이 개편해야될 듯.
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
        return;
        //if (!value.isPressed ||!MoveAble ||!Grounded ||OnCurve ||Jumping) return;
        //Vector3 leftRayOrigin  = mTrans.position + new Vector3(-0.05f, 0.05f, 0),
        //        rightRayOrigin = mTrans.position + new Vector3(0.05f, 0.05f, 0);

        //if (Physics.Raycast(rightRayOrigin, Vector3.down, 0.15f, GroundMask) ||Physics.Raycast(leftRayOrigin, Vector3.down, 0.1f, GroundMask))
        //{
        //    Jumping = true;
        //    SetAnimCurve(CurveState.jump);
        //}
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
    readonly WeaponScript[] RWeapon = new WeaponScript[3];
    readonly WeaponScript[] LWeapon = new WeaponScript[3];
    WeaponScript Right => RWeapon[wri];
    WeaponScript Left => LWeapon[wli];

    public TrailContainer trail;
    [SerializeField] Transform RHolder, LHolder, BHolder;
    public void AddWeapon(int id, WeaponScript weapon, bool right)
    {
        var slots = right ? RWeapon : LWeapon;
        var info = weapon.Info;
        slots[id] = weapon;
        weapon.transform.SetParent(right ? RHolder : LHolder);weapon.transform.localPosition = Vector3.zero;
        weapon.transform.localEulerAngles = info.InitRot;weapon.gameObject.SetActive(id == (right ? wri : wli));
        if (!right) return;
        anim.ChangeClip(id * 2, info.loco[0]);
        if (info.AllowTH) anim.ChangeClip(id * 2 + 1, info.loco[1]);
        if (id == wri)
        {
            cwri = wri; Right.Activate();
            anim.ChangeWeapon(wri); anim.ChangeClip(Right.Info.ac.Charging[0].Clip, "Charge");
            data.GetCurve(CurveState.rattack).ResetCombo(info.CanFrom);
        }
    }

    // 이거는 Slider나 Palet의 범용성을 위해서 구분해놔야됨.
    // 효과용(무기 교체하는 효과만)
    int cwri = 0;
    public void JustChangeRWeapon(int dr)
    {
        if (cwri == dr) return;
        RWeapon[cwri].gameObject.SetActive(false); cwri = dr; RWeapon[cwri].gameObject.SetActive(true);
        anim.SetWeight(2,1); anim.SetTrigger("RSwap");
    }
    public void JustChangeLWeapon(int dr)
    {
        if (wli == dr) return;
        Left.gameObject.SetActive(false); wli = dr; Left.gameObject.SetActive(true);
    }
    // 진짜 변경용
    public void RealChangeRWeapon(bool ccc = true)
    {
        _OnChangeWeapon = false;
        if (wri == cwri && ccc) return;
        Right.Deactivate(); wri = cwri; Right.Activate();
        onDouble = false; anim.ResetLayer();
        Right.gameObject.SetActive(true); data.GetCurve(CurveState.rattack).ResetCombo(Right.Info.CanFrom);
        anim.ChangeWeapon(wri); anim.ChangeClip(Right.Info.ac.Charging[0].Clip,"Charge");
    }
    public void RealChangeLWeapon()
    {
    }

    // R, L
    public void AttackStart(int aid)
    {
        if(!OnRebound) (aid == 0 ? Right : Left).AttackPrep(AttackLevel[aid]);
    }
    public void AttackEnd(int aid)
    {
        if(!OnRebound) (aid == 0 ? Right : Left).AttackEnd(AttackLevel[aid]);
    }

    bool OnRebound = false;
    float boundTime = 0.1f;
    public void Rebound()
    {
        // 책임은 WeaponScript 및 Attack Clip에만 있기에 무조건 보장됨
        var state = ani.GetCurrentAnimatorStateInfo(0);
        curStateInfo = data.GetCurve(CurveState.rebound);
        // 도당체 왜 Multiple이랑 그냥 speed랑 다른거여;
        curStateInfo.sted[0] = state.normalizedTime;
        curStateInfo.sted[1] = Mathf.Max(0f, state.normalizedTime - boundTime);
        ui.ClearCombo();
        if (CheckCurState != null) StopCoroutine(CheckCurState);
        ani.Play("Base Layer.Attack.Rebound", 0, curStateInfo.sted[0]);
        OnRebound = true;
        curCurv = CurveState.rebound; CheckCurState = StartCoroutine(CheckEndCurve(state.fullPathHash, state.normalizedTime, true));
    }

    float CatchScroll = -1f;
    bool opv = false;
    public void OnPalet(InputValue value)
    {
        if (value.isPressed)
        {
            if (opv || !MoveAble || OnCurve) return;
            opv = ui.TogglePalet(true);
            cam.ConfineCam(false);
        }
        else
        {
            if (!opv) return; opv = false;
            ui.TogglePalet(opv);
            cam.ConfineCam(true);
        }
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
        if (!value.isPressed || !MoveAble || OnCurve || Jumping|| !Right.Info.AllowTH) return;
        AttackLevel[0] = AttackLevel[1] = 0;
        onDouble = onDouble == false;
        anim.ChangeWeapon(wri,onDouble?1:0);
        //anim.SetLayerWeight(1, onDouble ? 1 : 0); anim.SetLayerWeight(2, onDouble ? 0 : 1);
    }
    void OnRHand(InputValue value)
    {
        if (value.isPressed || OnRebound)  SetAnimCurve(CurveState.rattack);
    }
    void OnLHand(InputValue value)
    {
        //if (value.isPressed) SetAnimCurve(CurveState.lattack);
    }
    TOne<float> chf;
    float ct = 0;
    void SmoothCharge(float t)
    {
        ct = t;
        anim.SetLayer(AnimLayer.Root, ct*0.5f);
        anim.SetLayer(AnimLayer.Upper, ct);
        if (ct == 1) Right.ChargeStart();
        else if (ct == 0) Right.ChargeEnd();
    }
    void OnCharge(InputValue value)
    {
        if (!MoveAble || OnCurve || Jumping || !Right.Info.AllowCH) return;
        if (value.isPressed)
        {
            chf.SetAB(ct, 1).SetTo(0.1f * (1 - ct));
            tick.Regist(chf);
            curCurv = CurveState.charge;
        }
        else if (curCurv == CurveState.charge) ChargeEnd();
    }
    void ChargeEnd(bool Instinct = false)
    {
        if (!Instinct)
        {
            chf.SetAB(ct, 0).SetTo(0.1f * ct);
            tick.Regist(chf);
        }
        else
        {
            tick.Cancle(chf);
            SmoothCharge(0);
        }
        Right.ChargeEnd(); curCurv = CurveState.none;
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
