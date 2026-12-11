using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "AttackClips", menuName = "Anim/AttackClips")]
public class AttackClips : ScriptableObject
{
    public List<AttackClip> One;
    public List<AttackClip> Two;
    public int[] RepeatLevel = { 0, 0 };
    public AttackClip OneDash;
    public AttackClip TwoDash;
    public AttackClip OneRoll;
    public AttackClip TwoRoll;
    public AnimationClip[] Defense;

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
