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
    [SerializeField] Animator anim;
    [SerializeField] InputActionAsset Input;

    Transform mTrans;
    // Player, UI
    InputActionMap IMap,UMap;
    AnimatorOverrideController aoc;

    void OnAnimatorMove()
    {
        if (!OnCurve) return;
        Vector3 delta = anim.deltaPosition;
        delta.y = 0;

        rigid.MovePosition(rigid.position + delta);

    }

    private void Awake()
    {
        mTrans = transform.parent;
        GameManager.instance.Player = mTrans;
        GameManager.instance.PlayerScript = this;
        MoveAble = true;
        OnCurve = false;
        aoc = new AnimatorOverrideController(anim.runtimeAnimatorController);
        anim.runtimeAnimatorController = aoc;
        CurWeapon = new ItemInfo<Weapon>[2];

        IMap = Input.FindActionMap("Player");
        UMap = Input.FindActionMap("UI"); UMap.Enable();
    }

    private void Start()
    {
        RWeapon.Add(GameManager.instance.UI.RWeapon[0].obj); 
        RWeapon[0].transform.parent = RHolder; 
        RWeapon.Add(GameManager.instance.UI.RWeapon[1].obj); 
        RWeapon[1].transform.parent = RHolder; RWeapon[1].SetActive(false);
        CurWeapon[0] = GameManager.instance.UI.RWeapon[0];
        CurWeapon[1] = GameManager.instance.UI.RWeapon[1];

        RWeapon[0].transform.localPosition = Vector3.zero;
        RWeapon[0].transform.localEulerAngles = CurWeapon[0].Asset.InitRot;
        RWeapon[1].transform.localPosition = Vector3.zero;
        RWeapon[1].transform.localEulerAngles = CurWeapon[1].Asset.InitRot;

        CurHP = GameManager.PStat.RealStat[0];
        CurST = GameManager.PStat.RealStat[2];
    }

    public void UpdateState()
    {
        MoveSpeed = GameManager.PStat.RealStat[5] * 2;
        anim.SetFloat("ActionSpeed", GameManager.PStat.RealStat[5]);
    }

    #region Transform
    float MoveSpeed = 2f;
    [SerializeField] bool OnCurve = true, Grounded = false, MoveAble = false;
    [SerializeField] LayerMask MoveObstacleMask;
    Vector3 NextDir = Vector3.zero;
    Vector3 camF = default, camR = default;
    Vector3 Dir;
    void OnMove(InputValue value)
    {
        Dir = value.Get<Vector2>();
        anim.SetBool("OnMove", !Dir.Equals(Vector2.zero) && Grounded);
        if (!OnCurve) { anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y); }
    }
    private void FixedUpdate()
    {
        UpdateGrounded();
        if (!MoveAble || (OnCurve)) return;
        if (!Dir.Equals(Vector2.zero))
        {
            camF = Camera.main.transform.forward; camF.y = 0; camR = Camera.main.transform.right; camR.y = 0;
            NextDir = (camF * Dir.y + camR * Dir.x); NextDir.Normalize();
            if (GameManager.instance.Camera.LockCheck && (!OnRunning)) LockRot();
            else MoveRot();

            if(OnRunning) 
            {
                if (CurST <= 0) { CurST = 0;  OnRunning = false; anim.SetBool("OnRun", false); IsDodge = false; }
                else { var stuse = Time.fixedDeltaTime * 20f; GameManager.instance.UI.CharPoint(2, stuse); CurST -= stuse; }
            }
            float moveDist = Time.fixedDeltaTime * MoveSpeed  * (OnRunning ? 2.5f : 1); //* BuffAmount[2]
            var ray = Physics.Raycast(origin: mTrans.position + Vector3.up, direction: NextDir, maxDistance: moveDist + 0.3f, layerMask: MoveObstacleMask, queryTriggerInteraction: QueryTriggerInteraction.Ignore);
            if (!ray) rigid.MovePosition(rigid.position + NextDir * moveDist);
        }
    }
    Quaternion rot;
    void LockRot()
    {
        GameManager.instance.Camera.LookRot(rigid);
    }
    void MoveRot()
    {
        if (NextDir.sqrMagnitude < 0.01f) return;
        rot = Quaternion.LookRotation(NextDir);
        rigid.MoveRotation(Quaternion.RotateTowards(
            rigid.rotation,
            rot,
            540f * Time.fixedDeltaTime
        ));
    }
    void OnLock(InputValue val)
    {
        if (!MoveAble) return;
        GameManager.instance.Camera.OnLock();
        anim.SetFloat("OnLock", GameManager.instance.Camera.LockCheck ? 1 : 0);
    }
    #endregion
    #region InputSystems
    #region Keyboard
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
        if (!MoveAble || state == CurveState.none) return 0;
        if (OnCurve) return GameManager.instance.UI.ComboAdd(ref curCurv,state);
        
        return StartCurve(state);
    }

    int[] AttackLevel = { 0,0 };
    string[] AttackState = { "One1","One2","Two1","Two2" };
    int StateL = 1;

    int StartCurve(CurveState state,bool IsCombo = false)
    {
        if (!IsCombo)
        {
            if (state == CurveState.none) return 0;
            if (!CanPayCurve(state)) return 0;
        }
        OnCurve = true; curCurv = state;
        if (state == CurveState.rattack || state == CurveState.lattack) CurWeapon[wi].effect?.EffectOn(AttackLevel[curCurv == CurveState.rattack ? 0 : 1]);
        if (state == CurveState.jump) { JumpForce();Jumping = true; LeftGround = false; }
        GameManager.instance.UI.CharPoint(2, curStateInfo.StUsement);
        CurST -= curStateInfo.StUsement;

        Vector3 _nd = default;
        if (GameManager.instance.Camera.LockCheck)
        {
            if (Dir == Vector3.zero) _nd = mTrans.forward;
            else GameManager.instance.Camera.CamFront(ref Dir, ref _nd);
            Vector3 face = Camera.main.transform.forward; face.y = 0f;
            if (face.sqrMagnitude > 0.0001f) rigid.rotation = Quaternion.LookRotation(face);
        }
        else
        {
            if (Dir != Vector3.zero)
            {
                GameManager.instance.Camera.CamFront(ref Dir, ref _nd);
                if (_nd.sqrMagnitude > 0.0001f) rigid.rotation = Quaternion.LookRotation(_nd);
            }
        }

        AnimatorStateInfo before = anim.GetCurrentAnimatorStateInfo(0);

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
            var st = CurWeapon[rol].Asset.GetStUse(curCurv,AttackLevel[rol],onDouble, curCurv == CurveState.none && OnRunning);
            if (CurST >= st)
            {
                if (curCurv == CurveState.rattack ||curCurv == CurveState.lattack)StateL ^= 1;
                else StateL = 0;

                aoc[AttackState[StateL + (onDouble ? 2 : 0)]] = CurWeapon[rol].Asset.GetNextClip(curCurv, ref AttackLevel[rol], onDouble, curCurv == CurveState.none && OnRunning);
                curStateInfo = GameManager.instance.Data.GetCurve(n); curStateInfo.StUsement = st;
                return true;
            }
            else return false;
        }
        else
        {
            var nState = GameManager.instance.Data.GetCurve(n);
            if (CurST >= nState.StUsement) { curStateInfo = nState; return true; }
            else return false;
        }
    }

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
            if (anim.IsInTransition(layer)) continue;
            stt = anim.GetCurrentAnimatorStateInfo(layer);

            if (!stt.IsTag("Curve")) continue;

            // 이전 State와 다르거나, 같은 State를 처음부터 재생한 경우
            if (stt.fullPathHash != oldH ||stt.normalizedTime + 0.05f < oldT) break;
        }

        float t = 0,st,ed;
        bool cc;
        if (curStateInfo.UseInternalTime) { st = curStateInfo.ComboTime.List[0]; ed = curStateInfo.ComboTime.List[1]; }
        else { st = ComboStartTime; ed = 0.9f; }
        
        // 행동 중 감시
        while (true)
        {
            yield return null;
            stt = anim.GetCurrentAnimatorStateInfo(layer);
            if (!stt.IsTag("Curve")) break;
            if (anim.IsInTransition(layer))
            {
                stt = anim.GetNextAnimatorStateInfo(layer);
                if (!stt.IsTag("Curve"))
                {
                    while (anim.IsInTransition(layer)) yield return null;
                    break;
                }
            }
            else  // 연계 가능 시간 화긴
            {
                PInp = GameManager.instance.UI.GetNextCombo();
                cc = curStateInfo.ComboAble.Contains(PInp);
                if(PInp == CurveState.none || !cc) continue;
                t = stt.normalizedTime;
                if (st > t || t > ed) continue;
                if (CanPayCurve(PInp))
                {
                    var nt = PInp;
                    PInp = GameManager.instance.UI.ComboConsume();
                    CheckCurState = null;
                    EndCurve(false);
                    StartCurve(nt, true);
                    yield break;
                }
            }
        }
        // Combo없이 초기로 Inst
        AttackLevel[0] = AttackLevel[1] = 0; StateL = 1;
        PInp = CurveState.none;
        GameManager.instance.UI.ClearCombo();
        CheckCurState = null;
        EndCurve();
    }

    void EndCurve(bool startPending = true)
    {
        if (curCurv == CurveState.none) return;
        if (curCurv == CurveState.rattack || curCurv == CurveState.lattack) CurWeapon[wi].effect?.EffectOff(AttackLevel[curCurv == CurveState.rattack ? 0 : 1]);

        FinishCurve(curCurv, startPending);
    }


    void FinishCurve(CurveState state, bool startPending = true)
    {
        anim.SetFloat("dx", Dir.x); anim.SetFloat("dy", Dir.y);
        OnCurve = false; curCurv = CurveState.none; 
        if (startPending && PInp != CurveState.none)
        {
            PInp = GameManager.instance.UI.ComboConsume();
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
    void OnInteract(InputValue value)
    {
        if (OnCurve || !MoveAble) return;
        GameManager.instance.UI.InteractFunc();
    }
    public void OnCancel(InputValue value)
    {
        if (value.isPressed) GameManager.instance.OnCancleEvent();
    }
    public void OnSelect(InputValue value)
    {
        if (value.isPressed) GameManager.instance.OnAcceptEvent();
    }

    #region Rest
    int RestKey = -1;
    public void OnRest(Transform trans,FireLit f = null)
    {
        RestKey = GameManager.instance.CERegist(null);
        if (cFire == null) cFire = f;
        GameManager.instance.Camera.CamSetting(AllowFollow: false);
        anim.SetLayerWeight(1, 0); anim.SetLayerWeight(2, 0);
        MoveAble = false;
        GameManager.instance.UI.FadeInOut(t:3);
        anim.SetTrigger("Rest");
        RHolder.gameObject.SetActive(false); LHolder.gameObject.SetActive(false);
    }
    public void RestEndStart()
    {
        CurHP = GameManager.PStat.RealStat[0]; CurFP = GameManager.PStat.RealStat[1];  CurST = GameManager.PStat.RealStat[2];
        GameManager.instance.Data.Theresia.DisApeear();
        GameManager.instance.UI.FadeInOut(t:3);
        GameManager.instance.UI.ToggleRest(false);
        anim.SetTrigger("Combo");
    }

    public void RestEnd()
    {
        cFire = null;
        RHolder.gameObject.SetActive(true); LHolder.gameObject.SetActive(true);
        GameManager.instance.CECancle(RestKey);
        GameManager.instance.OnCutScene();
        GameManager.instance.UI.FadeInOut(1,1);
        GameManager.instance.Camera.ResetSetting();
        GameManager.instance.UI.ToggleInUI(true);
        anim.SetLayerWeight(1, onDouble ? 0 : 1);
        anim.SetLayerWeight(2, onDouble ? 1 : 0);
        MoveAble = true;
    }
    public void RestFader() { cFire.RestSetting(); }

    public void Greating(bool t = true) { anim.SetTrigger("Great"); if (t) cFire.LevelCamSetting(); else cFire.NormalCamSetting(); }
    #endregion
    #endregion
    #region Weapon
    //bool CatchScroll = true;
    //bool CurRight = true;
    //bool _OnChangeWeapon = false;
    int wi = 0;
    List<GameObject> RWeapon = new();
    List<GameObject> LWeapoon = new();
    ItemInfo<Weapon>[] CurWeapon;
    public TrailContainer trail;
    [SerializeField] Transform RHolder, LHolder, BHolder;
    public void ChangeWeapon(int dr)
    {
        //Weapons[CurWeaponInd].gameObject.SetActive(false);
        //CurWeaponInd = (CurWeaponInd + dr + Weapons.Count) % Weapons.Count;
        //Weapons[CurWeaponInd].gameObject.SetActive(true);
    }
    //void OnScroll(InputValue value)
    //{
    //    if (CatchScroll && !_onFire && MoveAble)
    //    {
    //        _OnChangeWeapon = true;
    //        anim.SetBool("OnFire", false);
    //        var scrollV = value.Get<float>();
    //        if (scrollV > 0) CurRight = true;
    //        else if(scrollV < 0) CurRight = false;
    //        GameManager.instance.UI.SlideWeapon(CurRight);
    //        CatchScroll = false;
    //        Invoke("ChangeScroll",0.1f);
    //    }
    //}
    public void ChangeWeaponEnd()
    {
        // _OnChangeWeapon = false;
    }
    void ChangeScroll()
    {
        // CatchScroll = true;
    }

    bool onDouble = false;
    void OnDouble(InputValue value)
    {
        if (!value.isPressed || !MoveAble || OnCurve || Jumping || !CurWeapon[0].Asset.AllowTH) return;

        AttackLevel[0] = AttackLevel[1] = 0;

        anim.SetLayerWeight(1, onDouble ? 1 : 0);
        anim.SetLayerWeight(2, onDouble ? 0 : 1);

        onDouble = onDouble == false;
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
    #region External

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

    FireLit cFire = null;
    public void LitStart(FireLit f)
    {
        Beatable = true;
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
        Beatable = false;
        ToggleAction(false);
    }

    #endregion 
    public float CurHP = 10, CurST = 1, CurFP = 1;

    private void OnTriggerEnter(Collider other)
    {
    }

    bool Beatable = false;
    void SetBeatable(int type)
    {
        Beatable = type == 1;
    }

    public void HealSta(float amount)
    {
        CurST = Mathf.Min(GameManager.PStat.RealStat[2], CurST + amount);
    }

    public void GetDamage(int amount)
    {
        if (Beatable) return;
        Invoke("HitGap", 0.5f);
        CurHP -= amount;
        //GameManager.instance.UI.HPChange(CurHP / MaxHP);
    }
}
