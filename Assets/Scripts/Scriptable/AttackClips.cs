using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class AttackClip
{
    public float StUsement;
    public float FpUsement;
    // FP 부족해도 사용 가능
    public bool CAWOF = true;
    public float StaggerRatio;
    [Tooltip("Attack,Delay")][FSA(2)] public float[] PlayTime;
    public AnimationClip Clip;
    public DamageType DType;

    public bool CanPay(float st, float fp) => StUsement < st && (FpUsement < fp || CAWOF);
}

[CreateAssetMenu(fileName = "AttackClips", menuName = "Anim/AttackClips")]
public class AttackClips : ScriptableObject
{
    public List<AttackClip> One;
    public List<AttackClip> Two;
    public List<AttackClip> Charging;
    public int[] RepeatLevel = { 0, 0 };
    public AttackClip OneDash;
    public AttackClip TwoDash;
    public AttackClip OneRoll;
    public AttackClip TwoRoll;
    public AnimationClip[] Defense;
    public AnimationClip FailClip;

    // 일단 대충 짬통용
    public AttackClip[] EtcClips;

    [System.NonSerialized]
    public List<AnimationClip> AllClips;
    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize()
    {
        AllClips = new List<AnimationClip>();
        AllClips.AddRange(One.Select(x => x.Clip)); AllClips.Add(OneDash.Clip); AllClips.Add(OneRoll.Clip);
        if (Two.Count > 0) 
        { 
            AllClips.AddRange(Two.Select(x => x.Clip)); AllClips.Add(TwoDash.Clip); AllClips.Add(TwoRoll.Clip);
            AllClips.AddRange(Defense);
        }
    }
}
