using NUnit.Framework;
using UnityEngine;

[CreateAssetMenu(fileName = "Magic", menuName = "Game/Magic")]
public class Magic :  Item
{
    public float cDuration;

    public AttackClips ac;
    public bool IsLast = false;

    public AttackType[] PType;
    public float[] PDamage;
    public float[] PConst;

    public Elemental[] EType;
    public float[] EDamage;
    public float[] EConst;

    public float Stagger;
    public float[] LConst;
    public float[] RequireStat;
}
