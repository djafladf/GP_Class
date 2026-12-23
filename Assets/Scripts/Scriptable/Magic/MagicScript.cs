using UnityEngine;

public class MagicScript : ObjScript<Magic>
{
    public virtual void AttackPrep(int i) { }
    public virtual void AttackEnd(int i) { }
    public virtual void ChargeStart() { }
    public virtual void ChargeEnd() { }
    public virtual bool CanPay(float st, float fp)
    {
        return false;
    }
}
