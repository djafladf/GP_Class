using UnityEngine;

public class MagicScript : ObjScript<Magic>
{
    float cTime;
    bool charging;
    protected float cPower { get; private set; }
    public bool AllowCH => Info.cDuration > 0f;
    public float ChargeRatio => charging && AllowCH? Mathf.Clamp01((Time.time - cTime) / Info.cDuration): 0f;

    public AttackClip PendingCast { get; private set; }
    public bool HasPendingCast => PendingCast != null;
    public bool Released { get; private set; }

    public AttackClip PrepareCast(PlayerState state, int level, bool checkCost)
    {
        if (HasPendingCast) return null;
        var attack = GetNextInfo(level);
        if (attack == null || !attack.Clip || (checkCost && !CanCast(attack, state))) return null;

        NormalCast();
        PendingCast = attack;
        return attack;
    }

    protected virtual AttackClip GetNextInfo(int level)
    {
        var ac = Info.ac;
        if (!ac || ac.One == null || level < 0 || level >= ac.One.Count) return null;
        return ac.One[level];
    }

    protected virtual bool CanCast(AttackClip attack, PlayerState state) => CanPay(attack, state);
    protected virtual bool CanPay(AttackClip attack, PlayerState state) =>
        state.ST >= attack.StUsement && state.FP >= attack.FpUsement;

    public bool TryCast(Player player, int level)
    {
        if (Released || PendingCast == null) return false;
        if (!CanCast(PendingCast, player.GetState()))
        {
            PendingCast = null;
            return false;
        }
        Released = true;
        player.SpendCastCost(PendingCast);
        AttackPrep(level);
        return true;
    }

    public void FinishCast(int level)
    {
        bool fired = Released;
        PendingCast = null;
        Released = false;
        if (fired) AttackEnd(level);
    }

    public virtual void NormalCast() => cPower = 0;

    public virtual void CastStart() { }
    public virtual void CastEnd() { }
    public virtual void AttackPrep(int i) { }
    public virtual void AttackEnd(int i) { }
    public virtual void ChargeRelease() => cPower = ChargeRatio;
    public virtual void ChargeStart() { charging = true; cTime = Time.time; }
    public virtual void ChargeEnd() { charging = false; }
    
}
