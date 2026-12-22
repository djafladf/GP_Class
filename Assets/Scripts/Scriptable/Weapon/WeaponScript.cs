using UnityEngine;

public class WeaponScript : MonoBehaviour
{
    public ItemInfo<Weapon> Item { get; private set; }
    public Weapon Info => Item.Asset;
    protected int StartInd;

    // Bound by DataManager after Instantiate, before the weapon is equipped.
    public virtual void Init(ItemInfo<Weapon> item)
    {
        Item = item;
    }

    public virtual AttackClip GetNextInfo(CurveState previous, ref int level, bool twoHanded = false, bool dash = false)
    {
        var clips = Info.ac;
        var chain = twoHanded ? clips.Two : clips.One;
        if (previous == CurveState.none){level = StartInd;}
        else if (++level >= chain.Count) level = clips.RepeatLevel[twoHanded ? 1 : 0];
        if (previous == CurveState.charge) return ChargeClip();
        if (previous == CurveState.roll) return twoHanded ? clips.TwoRoll : clips.OneRoll;
        if (dash) return twoHanded ? clips.TwoDash : clips.OneDash;
        return chain[level];
    }
    public virtual AttackClip ChargeClip() { return Info.ac.Charging[1]; }
    public virtual void Activate() { }
    public virtual void Deactivate() { }
    public virtual void AttackPrep(int i) { }
    public virtual void AttackEnd(int i) { }
    public virtual void DefenseMethod() { }
    public virtual void ChargeStart() { }
    public virtual void ChargeEnd() { }
    public virtual void CanPay() { }
}
