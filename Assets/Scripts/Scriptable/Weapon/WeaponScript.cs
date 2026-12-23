using UnityEngine;

public class WeaponScript : ObjScript<Weapon>
{
    protected int StartInd;
    public int AttackLevel { get; private set; }
    public void ResetCombo() => AttackLevel = 0;

    public override AttackClip Exceed(PlayerState state)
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

    protected virtual AttackClip GetNextInfo(PlayerState state, out int next)
    {
        var clips = Info.ac;
        bool two = state.TwoHanded;
        var chain = two ? clips.Two : clips.One;
        next = state.cCurve == CurveState.none ? StartInd : AttackLevel + 1;
        if (next >= chain.Count) next = clips.RepeatLevel[two ? 1 : 0];

        if (state.cCurve == CurveState.charge) return ChargeClip();
        if (state.cCurve == CurveState.roll) return two ? clips.TwoRoll : clips.OneRoll;
        if (state.OnRun) return two ? clips.TwoDash : clips.OneDash;
        return (uint)next < (uint)chain.Count ? chain[next] : null;
    }

    public virtual AttackClip ChargeClip() => Info.ac.Charging.Count > 1 ? Info.ac.Charging[1] : null;
    public virtual void AttackPrep() { }
    public virtual void AttackEnd() { }
    public virtual void DefenseMethod() { }
    public virtual void ChargeStart() { }
    public virtual void ChargeEnd() { }
    public virtual void AttackFail() { }
}
