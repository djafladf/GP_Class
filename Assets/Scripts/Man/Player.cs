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

    [SerializeField] PlayerState ps;
    public PlayerState GetState() => ps;

    Transform mTrans;
    // Player, UI
    InputActionMap IMap,UMap;

    void OnAnimatorMove()
    {
        if (!ps.OnCurve || ps.cCurve == CurveState.rebound) return;
        Vector3 delta = ani.deltaPosition;
        delta.y = 0;

        rigid.MovePosition(rigid.position + delta);
    }

    private void Awake()
    {
        anim = GetComponent<Anima>(); mTrans = transform.parent;GameManager.instance.Player = mTrans; GameManager.instance.PlayerScript = this;
        ps = new();

        IMap = Input.FindActionMap("Player");UMap = Input.FindActionMap("UI"); UMap.Enable();
        data = GameManager.instance.Data;cam = GameManager.instance.Camera; ui = GameManager.instance.UI; tick = GameManager.instance.tick;
        mf = new TOne<Vector3>(0.05f, SmoothMove, Vector3.zero,Vector3.one).SetEase(Ease.OutQuad).SetType(true);
        cf = new TOne<float>(0.2f, SmothCrouch, 0, 1).SetEase(Ease.OutQuad).SetType(true);
        chf = new TOne<float>(0.2f, SmoothCharge, 0, 1).SetEase(Ease.Linear).SetType(true);
    }
    private void Start()
    {
        ps.Reset();
        UpdateState();
    }

    DataManager data; CameraManager cam; UIManager ui; TickManager tick;
    public void UpdateState()
    {
        MoveSpeed = GameManager.PStat.RealStat[5] * 2;
        anim.SetFloat("ActionSpeed", GameManager.PStat.RealStat[5]);
        ps.HP = GameManager.PStat.RealStat[0]; ps.FP = GameManager.PStat.RealStat[1]; ps.ST = GameManager.PStat.RealStat[2];
    }

    #region Transform
    float MoveSpeed = 2f;
    [SerializeField] LayerMask MoveObstacleMask;
    Vector3 NextDir = Vector3.zero, camF = default, camR = default,Dir;
    TOne<Vector3> mf;

    void SmoothMove(Vector3 pos)
    {
        Dir = pos;
        if (!ps.OnCurve) { anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y); }
    }
    void OnMove(InputValue value)
    {
        if (OffCount > 0) return;
        Vector3 DirSub = value.Get<Vector2>();
        anim.SetBool("OnMove", DirSub != Vector3.zero && !ps.OnAir);
        if (Dir == DirSub) { tick.Cancle(mf); return; }
        mf = mf.SetAB(Dir,DirSub);
        tick.Regist(mf);
    }
    void SmothCrouch(float t)
    {
        onCrouch = t;
        anim.SetFloat("Crouch", onCrouch);
    }
    float onCrouch = 0; TOne<float> cf;
    void OnCrouch(InputValue value)
    {
        if (OffCount > 0) return;
        bool oc = value.isPressed;
        ps.OnCrounch = oc;
        cf.SetAB(onCrouch, oc ? 1 : 0).SetTo((oc ? 1 - onCrouch : onCrouch) * 0.2f);
        tick.Regist(cf);
    }

    private void FixedUpdate()
    {
        UpdateGrounded();
        if (ps.OnCurve || OffCount > 0) return;
        if (Dir != Vector3.zero)
        {
            camF = Camera.main.transform.forward; camF.y = 0; camR = Camera.main.transform.right; camR.y = 0;
            NextDir = (camF * Dir.y + camR * Dir.x); NextDir.Normalize();
            if (cam.LockCheck && (!ps.Running)) LockRot();
            else MoveRot();

            if(ps.Running) 
            {
                if (ps.ST <= 0) { ps.ST = 0;  ps.Running = false; anim.SetBool("OnRun", false); ps.OnDodge = false; }
                else { var stuse = Time.fixedDeltaTime * 20f; ui.CharPoint(2, stuse); ps.ST -= stuse; }
            }
            float moveDist = Time.fixedDeltaTime * MoveSpeed  * ps.SpeedSet(); //* BuffAmount[2]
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
        cam.OnLock();
        anim.SetFloat("OnLock", cam.LockCheck ? 1 : 0);
    }
    #endregion
    #region InputSystems
    #region Curve
    // Attack, Dodge
    AnimCurve curStateInfo = null;
    /// <summary>
    /// 0 : Fail, 1 : Success, 2 : Reserve
    /// </summary>
    int SetAnimCurve(CurveState state)
    {
        if (OffCount > 0 || _OnChangeWeapon || state == CurveState.none) return 0;
        if (ps.cCurve != CurveState.none && !data.GetCurve(ps.cCurve).Combo.Contains(state)) return 0;
        if (ps.OnCurve) return ui.ComboAdd(ps.cCurve, state);
        
        return StartCurve(state);
    }

    int StateL = 1;
    int StartCurve(CurveState state,bool IsCombo = false)
    {
        if (!IsCombo && !CanPayCurve(state)) return 0;
        if (ps.cCurve == CurveState.charge) ChargeEnd();
        ps.OnCurve = true; ps.cCurve = state;
        float cost = curStateInfo.StUsement[0];
        ui.CharPoint(2, cost); ps.ST -= cost;
        Vector3 _nd = default;
        if (cam.LockCheck)
        {
            if (Dir == Vector3.zero) _nd = mTrans.forward;
            else cam.CamFront(ref Dir, ref _nd);
            Vector3 face = Camera.main.transform.forward; face.y = 0f;
            if (face.sqrMagnitude > 0.0001f) rigid.rotation = Quaternion.LookRotation(face);
        }
        else if (Dir != Vector3.zero)
        {
            cam.CamFront(ref Dir, ref _nd);
            if (_nd.sqrMagnitude > 0.0001f) rigid.rotation = Quaternion.LookRotation(_nd);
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
            if (ps.ST < curve.StUsement[0]) return false;
            curStateInfo = curve;
            return true;
        }
        var weapon = state == CurveState.rattack ? Right : Left;
        if (!weapon) return false; var attack = weapon.Exceed(ps); if (attack == null) return false;
        curStateInfo = curve;  curve.sted[0] = attack.PlayTime[0]; curve.sted[1] = attack.PlayTime[1]; curve.StUsement[0] = attack.StUsement;
        StateL = IsAttack(ps.cCurve) ? StateL ^ 1 : 0;
        anim.ChangeClip(attack.Clip, $"Attack{StateL + 1}"); anim.ChangeClip(attack.Clip, "Rebound");
        return true;
    }

    // The next combo is selected before EndCurve closes the previous attack.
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

        st = curStateInfo.sted[0]; ed = st + ((curStateInfo.sted[1] - curStateInfo.sted[0])) * (IsReverse ? 1 : ComboStartTime);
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
            ps.nCurve = ui.GetNextCombo();
            if (ps.nCurve == CurveState.none) continue;
            if (!curStateInfo.Combo.Contains(ps.nCurve) || !data.GetCurve(ps.nCurve).Combo.Contains(ps.cCurve)) continue;
            if (CanPayCurve(ps.nCurve))
            {
                var nt = ui.ComboConsume();
                ps.nCurve = CurveState.none;
                CheckCurState = null; FinishCurve(ps.cCurve, false); StartCurve(nt, true);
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
        ResetAttackCombo();
        ps.nCurve = CurveState.none;ui.ClearCombo();
        CheckCurState = null; FinishCurve(ps.cCurve);
    }

    void FinishCurve(CurveState state, bool startPending = true)
    {
        anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y);
        ps.OnCurve = false; ps.cCurve = CurveState.none; 
        if (startPending && ps.nCurve != CurveState.none)
        {
            ps.nCurve = ui.ComboConsume(); SetAnimCurve(ps.nCurve);
        }
    }
    #endregion
    #region Dodge A Run
    WaitForSecondsRealtime DodgeGap = new WaitForSecondsRealtime(0.3f);
    public void SetDodgeGap(Vector3 g) { DodgeGap = new WaitForSecondsRealtime(g.x); GameManager.GStat.RunTime = g.x; }
    bool ToggleRun = false;
    public void ToggleRunType(int type) { ToggleRun = type == 1; GameManager.GStat.RunToggle = ToggleRun; }

    Coroutine DodgeCor = null;
    bool DodgeHolded = true;
    IEnumerator DodgeCheck()
    {
        DodgeHolded = true;
        yield return DodgeGap;
        if(ps.OnDodge)
        {
            DodgeHolded = false;
            if (ToggleRun) ps.Running = ps.Running == false;
            else ps.Running = true;
            anim.SetBool("OnRun", ps.Running);
        }
        DodgeCor = null;
    }

    // Dodge + Run
    void OnDodge(InputValue value)
    {
        if (value.isPressed)
        {
            if (ps.OnDodge || ps.ST < Time.deltaTime) return;
            ps.OnDodge = true;
            DodgeCor = StartCoroutine(DodgeCheck());
        }
        else
        {
            if (!ps.OnDodge) return;
            ps.OnDodge = false;
            if(DodgeCor != null) { StopCoroutine(DodgeCor); DodgeCor = null; DodgeGap.Reset(); }
            if (DodgeHolded) SetAnimCurve(CurveState.roll);
            if (!ToggleRun) ps.Running = false; anim.SetBool("OnRun", ps.Running);
        }
    }
    #endregion
    #region Jump
    // Jump는 시스템 자체를 좀 많이 개편해야될 듯.
    float GroundRadius = 0.1f;
    [SerializeField] LayerMask GroundMask;
    [SerializeField] Transform GroundCheck;
    void UpdateGrounded()
    {
        Vector3 pos = GroundCheck != null ? GroundCheck.position : mTrans.position;
        bool touchingGround = Physics.CheckSphere(pos, GroundRadius, GroundMask, QueryTriggerInteraction.Ignore);

        // 추후 지형 변화등으로 인한 공중 상태 고려
        // 또한 Jump는 Curve에서 제외하던가 아니면 그냥 OnCurve대용으로 쓰던가
        bool airborne = !touchingGround;
        if (ps.OnAir != airborne)
            anim.SetBool("OnMove", touchingGround && Dir != Vector3.zero);
        ps.OnAir = airborne;
        anim.SetBool("Grounded", touchingGround);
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
        if (OffCount > 0 || ps.OnCurve || !value.isPressed) return;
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
        GameManager.instance.OnCutScene(false);
        ps.Reset();
        ui.FadeInOut(t:3); anim.SetTrigger("Rest");
        RHolder.gameObject.SetActive(false); LHolder.gameObject.SetActive(false); BHolder.gameObject.SetActive(false);
    }
    public void RestEndStart()
    {
        data.Theresia.DisApeear();
        ui.FadeInOut(t:3);ui.ToggleRest(false);
        anim.SetTrigger("Combo");
    }

    public void RestEnd()
    {
        cFire = null;
        RHolder.gameObject.SetActive(true); LHolder.gameObject.SetActive(true); BHolder.gameObject.SetActive(true);
        GameManager.instance.CECancle(RestKey); GameManager.instance.OnCutScene();
        ui.FadeInOut(1,1); ui.ToggleInUI(true);
        cam.ResetSetting();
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
    WeaponScript Right => data.RWeapon[ps.wri]; WeaponScript Left => data.LWeapon[ps.wli];

    public TrailContainer trail;
    [SerializeField] Transform RHolder, LHolder, BHolder;
    public void AddWeapon(int id, bool right)
    {
        var slots = right ? data.RWeapon : data.LWeapon;
        var weapon = slots[id]; var info = weapon.Info;
        weapon.transform.SetParent(right ? RHolder : LHolder); weapon.transform.localPosition = Vector3.zero;
        weapon.transform.localEulerAngles = info.InitRot;weapon.gameObject.SetActive(id == (right ? ps.wri : ps.wli));
        if (!right) return;
        anim.ChangeClip(id * 2, info.loco[0]);
        if (info.AllowTH) anim.ChangeClip(id * 2 + 1, info.loco[1]);
        if (id == ps.wri)
        {
            cwri = ps.wri; Right.Activate();
            anim.ChangeWeapon(ps.wri); anim.ChangeClip(Right.Info.ac.Charging[0].Clip, "Charge");
            data.GetCurve(CurveState.rattack).ResetCombo(info.CanFrom);
        }
    }

    // 이거는 Slider나 Palet의 범용성을 위해서 구분해놔야됨.
    // 효과용(무기 교체하는 효과만)
    int cwri = 0;
    public void JustChangeRWeapon(int dr)
    {
        if (cwri == dr) return;
        data.RWeapon[cwri].gameObject.SetActive(false); cwri = dr; data.RWeapon[cwri].gameObject.SetActive(true);
        anim.SetWeight(2,1); anim.SetTrigger("RSwap");
    }
    public void JustChangeLWeapon(int dr)
    {
        if (ps.wli == dr) return;
        Left.ResetCombo(); Left.gameObject.SetActive(false); ps.wli = dr; Left.gameObject.SetActive(true);
    }
    // 진짜 변경용
    public void RealChangeRWeapon(bool ccc = true)
    {
        _OnChangeWeapon = false;
        if (ps.wri == cwri && ccc) return;
        if (ps.cCurve == CurveState.charge || ct > 0f) ChargeEnd(true);
        Right.ResetCombo(); Right.Deactivate(); ps.wri = cwri; Right.Activate();
        ps.TwoHanded = false; anim.ResetLayer();
        Right.gameObject.SetActive(true); data.GetCurve(CurveState.rattack).ResetCombo(Right.Info.CanFrom);
        anim.ChangeWeapon(ps.wri); anim.ChangeClip(Right.Info.ac.Charging[0].Clip,"Charge");
    }
    public void RealChangeLWeapon()
    {
    }

    // R, L
    public void AttackStart(int aid)
    {
        if (IsAttack(ps.cCurve)) (aid == 0 ? Right : Left)?.AttackPrep();
    }
    public void AttackEnd(int aid)
    {
        (aid == 0 ? Right : Left)?.AttackEnd();
    }

    void ResetAttackCombo()
    {
        Right?.ResetCombo();
        //Left?.ResetCombo();
        StateL = 1;
    }

    bool OnRebound => ps.cCurve == CurveState.rebound;
    float boundTime = 0.1f;
    public void Rebound()
    {
        if (!IsAttack(ps.cCurve)) return;
        // 책임은 WeaponScript 및 Attack Clip에만 있기에 무조건 보장됨
        var state = ani.GetCurrentAnimatorStateInfo(0);
        curStateInfo = data.GetCurve(CurveState.rebound);
        // 도당체 왜 Multiple이랑 그냥 speed랑 다른거여;
        curStateInfo.sted[0] = state.normalizedTime;
        curStateInfo.sted[1] = Mathf.Max(0f, state.normalizedTime - boundTime);
        ui.ClearCombo();
        if (CheckCurState != null) StopCoroutine(CheckCurState);
        ani.Play("Base Layer.Attack.Rebound", 0, curStateInfo.sted[0]);
        ResetAttackCombo();
        ps.nCurve = CurveState.none;
        ps.cCurve = CurveState.rebound; CheckCurState = StartCoroutine(CheckEndCurve(state.fullPathHash, state.normalizedTime, true));
    }

    float CatchScroll = -1f;
    bool opv = false;
    public void OnPalet(InputValue value)
    {
        if (value.isPressed)
        {
            if (opv || ps.OnCurve) return;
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
        if (Time.time - CatchScroll < 0.1f || ps.OnCurve) return;
        var scrollV = value.Get<float>(); if (scrollV == 0) return;
        if (ui.Slide(scrollV > 0)) { CatchScroll = Time.time; _OnChangeWeapon = true; }
    }
    void OnDouble(InputValue value)
    {
        if (!value.isPressed || ps.OnCurve || !Right.Info.AllowTH) return;
        if (ps.cCurve == CurveState.charge || ct > 0f) ChargeEnd(true);
        ResetAttackCombo();
        ps.TwoHanded = !ps.TwoHanded;
        anim.ChangeWeapon(ps.wri,ps.TwoHanded?1:0);
        //anim.SetLayerWeight(1, ps.TwoHanded ? 1 : 0); anim.SetLayerWeight(2, ps.TwoHanded ? 0 : 1);
    }
    void OnRHand(InputValue value)
    {
        if (value.isPressed && !OnRebound) SetAnimCurve(CurveState.rattack);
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
    }
    void OnCharge(InputValue value)
    {
        if (OffCount > 0 || ps.OnCurve || !Right.Info.AllowCH) return;
        if (value.isPressed)
        {
            chf.SetAB(ct, 1).SetTo(0.1f * (1 - ct));
            tick.Regist(chf);
            ps.cCurve = CurveState.charge;
        }
        else if (ps.cCurve == CurveState.charge) ChargeEnd();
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
        if (ps.cCurve == CurveState.charge)
        {
            Right.ChargeEnd();
            ps.cCurve = CurveState.none;
        }
    }
    #endregion
    #endregion
    int OffCount = 0;
    public void ToggleAction(bool off = true)
    {
        if (off)
        {
            if (OffCount++ != 0) return;
            if (DodgeCor != null) { StopCoroutine(DodgeCor); DodgeCor = null; DodgeGap.Reset(); }
            ps.ResetLoco();
            IMap.Disable();
            if (ps.OnCurve)
            {
                ui.ClearCombo();
                ps.nCurve = CurveState.none;
            }
            tick.Cancle(mf);tick.Cancle(cf);
            SmoothMove(Vector3.zero);SmothCrouch(0f);
            anim.SetBool("OnRun", false);  anim.SetBool("OnMove", false);
            if (ps.cCurve == CurveState.charge || ct > 0f) ChargeEnd(true);
        }
        else
        {
            if (OffCount == 0) return;
            if (--OffCount == 0) IMap.Enable();
        }
    }

    #region stat
    public float LastHit = -100f, HitAble = -100f;
    public void HealSta(float amount)
    {
        ps.ST = Mathf.Min(GameManager.PStat.RealStat[2], ps.ST + amount);
    }
#endregion
}
