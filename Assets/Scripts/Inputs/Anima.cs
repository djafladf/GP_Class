using System.Collections.Generic;
using UnityEngine;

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
        "Jump", "Falling", "Landing"
    };
    string[] CLoco = { "CIdle", "CWalkF", "CWalkB", "CWalkL", "CWalkR", "CRun" };
    string[] Attack = { "Attack1", "Attack2" };
    Dictionary<string, (int,AnimationClip)> idx = new();

    Dictionary<string, int> Param = new();
    
    private void Awake()
    {
        foreach (var j in anim.parameters) Param[j.name] = j.nameHash;
        aocs = new AnimatorOverrideController[6];
        for(int i = 0; i <6; i++) aocs[i] = new AnimatorOverrideController(anim.runtimeAnimatorController);
        overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>[6];
        for (int i = 0; i < 6; i++)
        {
            overrides[i] = new List<KeyValuePair<AnimationClip, AnimationClip>>(aocs[0].overridesCount);
            aocs[0].GetOverrides(overrides[i]);
        }

        for (int i = 0; i < overrides[0].Count; i++) idx[overrides[0][i].Key.name] = (i,overrides[0][i].Key);
        ln = Loco.Length; lc = CLoco.Length;
    }

    int ln, lc;
    /// <summary>
    /// Change Locos
    /// </summary>
    public void ChangeClip(int id, Locomotion loco = null)
    {
        if (locos[id] == loco) return;
        locos[id] = loco;
        int i = 0;
        if(loco != null)for (i = 0; i < ln; i++)
        {
            var t = idx[Loco[i]];
            overrides[id][t.Item1] = new KeyValuePair<AnimationClip, AnimationClip>(t.Item2, loco.AllClips[i]);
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
        if(cid != 6)
        {
            print($"{locos[cid].name} -> {locos[next]}");
        }
        if (needChange)
        {
            cid = next; anim.runtimeAnimatorController = aocs[cid];
        }
    }

    public void SetWeight(int id, float weight) => anim.SetLayerWeight(id, weight);
    public void SetFloat(string name, float value) => anim.SetFloat(Param[name], value);
    public void SetBool(string name, bool value) => anim.SetBool(Param[name], value);
    public void SetTrigger(string name) => anim.SetTrigger(Param[name]);
}
