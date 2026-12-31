using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Weapon", menuName = "Game/Weapon")]
public class Weapon : Item, ISerializationCallbackReceiver
{
    public Locomotion[] loco;
    public bool AllowTH = true,AllowCH = false;
    public List<CurveState> CanFrom;
    public Vector3 InitRot;
    /// Clip Info
    public AttackClips ac;

    // 실제 Damage용
    Dictionary<AttackType, (float, float)> PReal;
    public AttackType[] PType;
    public float[] ADamage; // 기본 Damage
    public float[] AConst;  // 근력, 적응(마력만) 기본 보정치

    // 부가 효과들
    Dictionary<Elemental, (float, float)> EReal;
    public Elemental[] EType;
    public float[] EDamage; // 기본 Damage
    public float[] EConst;  // 적응 보정치

    public float[] RequireStat; // 근, 적
    public float[] Reduce; // One , Two (One은 방패에서만 씀)

    public float Stagger;
    public float[] LConst; // Level에 따른 (근,적) 보정치 상승량
    //
    public int returnCount(bool IsTwo) { return IsTwo ? ac.Two.Count : ac.One.Count; }
    

    public (
        (float cor, int damage, int bonus) physical,
        (float cor, int damage, int bonus) magic
    ) WStat(int lev)
        => WStat(lev, GameManager.PStat.RealStat[9], GameManager.PStat.RealStat[10]);

    private (
        (float cor, int damage, int bonus) physical,
        (float cor, int damage, int bonus) magic
    ) WStat(float lev, float strength, float adaptability)
    {
        float lv = LConst[0] * lev, lv2 = LConst[1] * lev;
        float stat = strength * 0.02f, stat2 = adaptability * 0.02f;
        float cor = 0, damage = 0, bonus = 0;
        float cor2 = 0, damage2 = 0, bonus2 = 0;
        float p = 0, m = 0;
        for (int i = 0; i < ADamage.Length; i++)
        {
            if (PType[i] == AttackType.magic)
            {
                float dm = ADamage[i] * (1 + lv2);
                float st = AConst[i] + lv2 * 0.4f;
                damage2 += dm; bonus2 += dm * stat2 * st; cor2 += st;
                m++;
            }
            else
            {
                float dm = ADamage[i] * (1 + lv);
                float st = AConst[i] + lv * 0.4f;
                damage += dm; bonus += dm * stat * st; cor += st;
                p++;
            }
        }
        p = 1f / Mathf.Max(1, p); m = 1f / Mathf.Max(1, m);
        return ((cor * p, Mathf.FloorToInt(damage * p), Mathf.FloorToInt(bonus * p)), 
                (cor2 * m, Mathf.FloorToInt(damage2 * m), Mathf.FloorToInt(bonus2 * m)));
    }

    public float Stat((float strength, float adaptability, float level) stat)
    {
        var (phy, mag) = WStat(stat.level, stat.strength, stat.adaptability);
        float physical = phy.damage + phy.bonus;
        float magic = mag.damage + mag.bonus;
        if (physical == 0f) return magic;
        if (magic == 0f) return physical;
        return (physical + magic) * 0.5f;
    }

    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize()
    {
        PReal = new(); EReal = new();
        for (int i = 0; i < ADamage.Length; i++) PReal[PType[i]] = (ADamage[i], AConst[i]);
        for (int i = 0; i < EDamage.Length; i++) EReal[EType[i]] = (EDamage[i], EConst[i]);
    }
}
