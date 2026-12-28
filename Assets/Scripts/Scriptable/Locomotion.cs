using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Locomotion", menuName = "Anim/Locomotion")]
public class Locomotion : ScriptableObject, ISerializationCallbackReceiver
{
    [SerializeField] AnimationClip Idle;
    [Tooltip("N F B L R")][SerializeField] AnimationClip[] Walk;
    [SerializeField] AnimationClip Run;
    [Tooltip("F B L R FL FR BL BR")][SerializeField] AnimationClip[] Roll;
    [Tooltip("Jump Fall Land")][SerializeField] AnimationClip[] Jump;
    [Tooltip("Id,W,WF,WB,WL,WR")][SerializeField] AnimationClip[] Crouch;
    [Tooltip("ETC")] public AnimationClip[] Etc;

    [System.NonSerialized]
    public List<AnimationClip> AllClips;
    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize()
    {
        AllClips = new List<AnimationClip>();
        AllClips.Add(Idle); AllClips.AddRange(Walk); AllClips.Add(Run);
        if (Roll.Length != 0) AllClips.AddRange(Roll);
        if(Jump.Length != 0) AllClips.AddRange(Jump);
        if (Crouch.Length != 0) AllClips.AddRange(Crouch);
    }
}
