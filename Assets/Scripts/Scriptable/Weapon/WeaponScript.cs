public class WeaponScript : ObjScript<Weapon>
{
    protected int StartInd;
    public int AttackLevel { get; protected set; }
    public void ResetCombo() => AttackLevel = 0;

    public virtual AttackClip Exceed(PlayerState state)
    {
        var attack = GetNextInfo(state, out int next);
        if (attack == null || !attack.Clip || !CanPay(attack, state))
        {
            AttackFail();
            return null;
        }
        AttackLevel = next;
        return attack;
    }

    protected virtual bool CanPay(AttackClip attack, PlayerState state) => attack.CanPay(state.ST, state.FP);

    protected int NextLevel(AttackClips clips, bool twoHanded, int candidate)
    {
        var chain = twoHanded ? clips.Two : clips.One;
        if (chain == null || chain.Count == 0) return -1;
        if (candidate < chain.Count) return candidate;
        int slot = twoHanded ? 1 : 0;
        return clips.RepeatLevel != null && slot < clips.RepeatLevel.Length ? clips.RepeatLevel[slot] : -1;
    }

    protected virtual AttackClip GetNextInfo(PlayerState state, out int next)
    {
        var clips = Info.ac;
        bool two = state.TwoHanded;
        var chain = two ? clips.Two : clips.One;
        next = NextLevel(clips, two, state.cCurve == CurveState.none ? StartInd : AttackLevel + 1);

        if (state.cCurve == CurveState.charge) return ChargeClip();
        if (state.cCurve == CurveState.roll) return two ? clips.TwoRoll : clips.OneRoll;
        if (state.OnRun) return two ? clips.TwoDash : clips.OneDash;
        return next >= 0 && next < chain.Count ? chain[next] : null;
    }

    public virtual AttackClip ChargeClip() => Info.ac.Charging.Count > 1 ? Info.ac.Charging[1] : null;

    ((float cor, float damage, float bonus) physical, (float cor, float damage, float bonus) magic) sData;
    public virtual  ((float cor, float damage, float bonus) physical, (float cor, float damage, float bonus) magic)
        GetData()
    {
        var cv = GameManager.instance.PlayerScript.GetState().version;
        if (cv != LastVersion) RefreshData();
        cv = LastVersion;
        return sData;
    }
    public override void RefreshData()
    {
        sData = Info.WStat(Level);
    }

    public virtual void AttackPrep() { }
    public virtual void AttackEnd() { }
    public virtual void DefenseMethod() { }
    public virtual void ChargeStart() { }
    public virtual void ChargeEnd() { }
    public virtual void AttackFail() { }
}
