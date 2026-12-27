using UnityEngine;

public class MagicScript : ObjScript<Magic>
{
    float cTime;
    bool charging;
    protected float cPower { get; private set; }
    public bool AllowCH => Info.cDuration > 0f;
    public float ChargeRatio => charging && AllowCH? Mathf.Clamp01((Time.time - cTime) / Info.cDuration): 0f;

    public override AttackClip Exceed(PlayerState state)
    {
        bool charged = state.cCurve == CurveState.charge;
        var ac = Info.ac; if (!ac) return null;
        var attack = charged ? (ac.Charging.Count > 1 ? ac.Charging[1] : null) : (ac.One.Count > 0 ? ac.One[0] : null);
        if (attack == null || attack.Clip == null) return null;
        if (!CanPay(attack, state)) return null;
        return attack;
    }
    protected virtual bool CanPay(AttackClip attack, PlayerState state) => attack.CanPay(state.ST, state.FP);
    public virtual void NormalCast() => cPower = 0;


    public virtual void AttackPrep(int i) { }
    public virtual void AttackEnd(int i) { }
    public virtual void ChargeRelease() => cPower = ChargeRatio;
    public virtual void ChargeStart() { charging = true; cTime = Time.time; }
    public virtual void ChargeEnd() { charging = false; }
    
}
