using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Weapon", menuName = "Game/Weapon")]
public class Weapon : Item, ISerializationCallbackReceiver
{
    public bool AllowTH = true;
    
    public List<CurveState> CanFrom;
    public Vector3 InitRot;

    /// Clip Info
    // 점프는 현재 버그로 인해 잠시 보류
    public List<AttackClip> One;
    public List<AttackClip> Two;
    public int[] RepeatLevel = { 0, 0 };
    public AttackClip OneDash;
    public AttackClip TwoDash;
    public AttackClip OneRoll;
    public AttackClip TwoRoll;

    // 일단 이 Field는 표기용
    // 애초에 공격 시스템이 없으니 일단은 보류
    // Damage Type (Physic)
    Dictionary<Physic, (float, float)> PReal;
    public Physic[] PType;
    public float[] PDamage; // 기본 Damage
    public float[] PConst;  // 근력 보정치

    // Elemental Type
    Dictionary<Elemental, (float, float)> EReal;
    public Elemental[] EType;
    public float[] EDamage; // 기본 Damage
    public float[] EConst;  // 적응 보정치

    public float[] RequireStat; // 근, 적
    public float[] Reduce; // One , Two

    public float Stagger;
    public float[] LConst; // Level에 따른 (근,적) 보정치 상승량
    //
    public int returnCount(bool IsTwo) { return IsTwo ? Two.Count : One.Count; }

    public float Stat((float, float, float) stat)
    {
        float lv = (LConst[0] * stat.Item3); // 렙에 따른 증폭값
        float PRein = (1+lv) * (1 + stat.Item1 * (PConst[0] + lv * 0.4f) * 0.02f);
        float PD = PDamage[0] * PRein;
        if (EType.Length > 0)
        {
            lv = (LConst[1] * stat.Item3);
            float ERein = (1 + lv) * (1 + stat.Item2 * (EConst[0] + lv) * 0.02f);
            float ED = EDamage[0] * ERein;
            PD += ED;
        }

        return PD;
    }

    public AnimationClip GetNextClip(CurveState c, ref int Level, bool TH = false, bool ds = false)
    {
        if (c != CurveState.none) { Level = Level + 1; if (Level >= (TH ? Two.Count : One.Count)) Level = TH ? RepeatLevel[1] : RepeatLevel[0]; }
        if (c == CurveState.roll) return TH ? TwoRoll.Clip : OneRoll.Clip;
        else if (ds) return TH ? TwoDash.Clip : OneDash.Clip;
        return TH ? Two[Level].Clip : One[Level].Clip;
    }

    public float GetStUse(CurveState c, int Level = 0, bool TH = false, bool ds = false)
    {
        if (c != CurveState.none) { Level = Level + 1; if (Level >= (TH ? Two.Count : One.Count)) Level = TH ? RepeatLevel[1] : RepeatLevel[0]; }
        if (c == CurveState.roll) return TH ? TwoRoll.StUsement : OneRoll.StUsement;
        else if (ds) return TH ? TwoDash.StUsement : OneDash.StUsement;
        return TH ? Two[Level].StUsement : One[Level].StUsement;
    }

    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize()
    {
        PReal = new(); EReal = new();
        for (int i = 0; i < PDamage.Length; i++) PReal[PType[i]] = (PDamage[i], PConst[i]);
        for (int i = 0; i < EDamage.Length; i++) EReal[EType[i]] = (EDamage[i], EConst[i]);
    }
}
