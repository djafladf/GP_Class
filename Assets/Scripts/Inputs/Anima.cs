using System.Collections.Generic;
using UnityEngine;

public enum AnimLayer
{
    Left = 1, Right, Upper, Root
}

public class Anima : MonoBehaviour
{
    [SerializeField] Animator anim;
    AnimatorOverrideController[] aocs;
    
    List<KeyValuePair<AnimationClip, AnimationClip>>[] overrides;
    Locomotion[] locos = new Locomotion[7];

    string[] Loco = {
        "Idle","Walk","WalkF", "WalkB", "WalkL", "WalkR", "Run",
        "RollF", "RollB", "RollL", "RollR",
        "RollFL", "RollFR", "RollBL", "RollBR",
        "Jump", "Falling", "Landing",
        "CIdle", "CWalk","CWalkF", "CWalkB", "CWalkL", "CWalkR"
    };
    //string[] Attack = { "Attack1", "Attack2", "Rebound"};
    Dictionary<string, (int,AnimationClip)> idx = new();

    List<int> Triggers = new();
    Dictionary<string, int> Param = new();
    Dictionary<string, int> Hash = new();
    
    private void Awake()
    {
        foreach (var j in anim.parameters)
        {
            Param[j.name] = j.nameHash; if (j.type == AnimatorControllerParameterType.Trigger) Triggers.Add(j.nameHash);
        }
        aocs = new AnimatorOverrideController[6];
        for(int i = 0; i <6; i++) aocs[i] = new AnimatorOverrideController(anim.runtimeAnimatorController);
        overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>[6];
        for (int i = 0; i < 6; i++)
        {
            overrides[i] = new List<KeyValuePair<AnimationClip, AnimationClip>>(aocs[0].overridesCount);
            aocs[0].GetOverrides(overrides[i]);
        }

        for (int i = 0; i < overrides[0].Count; i++) idx[overrides[0][i].Key.name] = (i, overrides[0][i].Key); 
        ln = Loco.Length;
    }

    int ln;
    /// <summary>
    /// Change Locos
    /// </summary>
    public void ChangeClip(int id, Locomotion loco = null)
    {
        if (locos[id] == loco) return;
        locos[id] = loco;
        int i = 0;
        if (loco != null)
        {
            for (i = 0; i < ln; i++)
            {
                var t = idx[Loco[i]];
                var clip = i < loco.AllClips.Count ? loco.AllClips[i] : null;
                overrides[id][t.Item1] = new KeyValuePair<AnimationClip, AnimationClip>(t.Item2, clip);
            }
        }
        if(i!=0)aocs[id].ApplyOverrides(overrides[id]);
    }

    /// <summary>
    /// Just One. 보통 공격 Change에 쓸 듯
    /// </summary>
    public void ChangeClip(AnimationClip a, string c)
    {
        if (!idx.TryGetValue(c,out var t)) return;
        overrides[cid][t.Item1] = new(t.Item2, a);
        aocs[cid][t.Item2] = a;
    }

    int cid = 6;
    public void ChangeWeapon(int id,int IsTH = 0)
    {
        int next = 2 * id + IsTH;
        if (cid == next) return;
        bool needChange = locos[cid] != locos[next];
        if (needChange)
        {
            cid = next; anim.runtimeAnimatorController = aocs[cid];
        }
    }

    public void Play(string name, AnimLayer Layer, float st = 0f)
    {
        anim.Play(name, (int)Layer, st);
    }

    public int GetHash(string name)
    {
        if (!Hash.ContainsKey(name)) Hash.Add(name, Animator.StringToHash(name));
        return Hash[name];
    }

    public void ResetLayer() { for (int i = 1; i <= 4; i++) anim.SetLayerWeight(i, 0); }
    public void SetLayer(AnimLayer layer, float weight) => anim.SetLayerWeight((int)layer, weight);
    public void SetWeight(int id, float weight) => anim.SetLayerWeight(id, weight);
    public void SetFloat(string name, float value) => anim.SetFloat(Param[name], value);
    public void SetBool(string name, bool value) => anim.SetBool(Param[name], value);
    public void SetTrigger(string name) => anim.SetTrigger(Param[name]);
    public void ResetTrigger(string name) => anim.ResetTrigger(Param[name]);
    public void ResetAllTrigger() { foreach (var j in Triggers) anim.ResetTrigger(j); }
    public void SetUpperMask(float ct,bool PA = true)
    {
        SetLayer(AnimLayer.Root, ct * 0.5f); SetLayer(AnimLayer.Upper, ct);
        if (ct == 0 && PA) anim.Play("None",(int)AnimLayer.Upper,0f);
    }
    void OnDisable()
    {
        ResetAllTrigger();
    }
}
