using System;
using UnityEngine;

public class MagicScript : ObjScript<Magic>
{
    float cTime;
    bool charging;
    protected float cPower { get; private set; }
    public virtual int StartInd => 0;
    public bool AllowCH => Info.cDuration > 0f;
    public float ChargeRatio => charging && AllowCH? Mathf.Clamp01((Time.time - cTime) / Info.cDuration): 0f;
    public AttackClip CurPlaying;

    public virtual AttackClip GetNextInfo(int level)
    {
        var ac = Info.ac;
        if (level >= ac.One.Count) return null;
        return ac.One[level];
    }

    public virtual bool CanCast(AttackClip attack, PlayerState state) => state.ST >= attack.StUsement && state.FP >= attack.FpUsement;

    public bool TryCast(Catalyst from, Player player, int level)
    {
        var attack = GetNextInfo(level);
        if (attack == null || !CanCast(attack, player.GetState())) return false;
        player.SpendCastCost(attack); AttackPrep(from.Extra,level);
        return true;
    }
    public virtual void NormalCast() => cPower = 0;

    public virtual void CastStart() { }
    public virtual void CastEnd() { }
    public virtual void AttackPrep(Action<Transform,Vector3> extra,int i) { }
    public virtual void AttackEnd(int i) { }
    public virtual void ChargeRelease() => cPower = ChargeRatio;
    public virtual void ChargeStart() { charging = true; cTime = Time.time; }
    public virtual void ChargeEnd() { charging = false; }
    
}
