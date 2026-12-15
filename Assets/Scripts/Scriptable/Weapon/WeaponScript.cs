using UnityEngine;

public class WeaponScript : MonoBehaviour
{
    public Weapon info;

    public int StartInd = 0;

    public AttackClip GetNextInfo(CurveState c, ref int Level, bool TH = false, bool ds = false)
    {
        if (c != CurveState.none)
        {
            Level = Level + 1;
            if (Level >= (TH ? info.ac.Two.Count : info.ac.One.Count)) Level = TH ? info.ac.RepeatLevel[1] : info.ac.RepeatLevel[0];
        }
        else Level = StartInd;
        if (c == CurveState.roll) return TH ? info.ac.TwoRoll : info.ac.OneRoll;
        else if (ds) return TH ? info.ac.TwoDash : info.ac.OneDash;
        return TH ? info.ac.Two[Level] : info.ac.One[Level];
    }

    public AnimationClip GetNextClip(CurveState c, ref int Level, bool TH = false, bool ds = false)
    {
        if (c != CurveState.none) { Level = Level + 1; if (Level >= (TH ? info.ac.Two.Count : info.ac.One.Count)) Level = TH ? info.ac.RepeatLevel[1] : info.ac.RepeatLevel[0]; }
        if (c == CurveState.roll) return TH ? info.ac.TwoRoll.Clip : info.ac.OneRoll.Clip;
        else if (ds) return TH ? info.ac.TwoDash.Clip : info.ac.OneDash.Clip;
        return TH ? info.ac.Two[Level].Clip : info.ac.One[Level].Clip;
    }

    public float GetStUse(CurveState c, int Level = 0, bool TH = false, bool ds = false)
    {
        if (c != CurveState.none) { Level = Level + 1; if (Level >= (TH ? info.ac.Two.Count : info.ac.One.Count)) Level = TH ? info.ac.RepeatLevel[1] : info.ac.RepeatLevel[0]; }
        if (c == CurveState.roll) return TH ? info.ac.TwoRoll.StUsement : info.ac.OneRoll.StUsement;
        else if (ds) return TH ? info.ac.TwoDash.StUsement : info.ac.OneDash.StUsement;
        return TH ? info.ac.Two[Level].StUsement : info.ac.One[Level].StUsement;
    }

    public virtual void CanPay() { }
    public virtual void EffectOn(int i) { }
    public virtual void EffectOff(int i) { }
}
