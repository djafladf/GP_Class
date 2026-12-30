using UnityEngine;

public class Catalyst : WeaponScript
{
    DataManager dt;
    Player pl;

    readonly AttackClip fallback = new() { PlayTime = new[] { 0.69f, 0.95f } };

    MagicScript CurrentMagic
    {
        get
        {
            int i = pl.GetState().mi;
            return i >= 0 && i < dt.Magic.Count ? dt.Magic[i] : null;
        }
    }

    private void Start()
    {
        dt = GameManager.instance.Data; pl = GameManager.instance.PlayerScript;
    }

    AnimationClip Extra(int index)
    {
        var loco = Info.loco;
        int slot = pl.GetState().TwoHanded ? 1 : 0;
        if (loco == null || slot >= loco.Length || !loco[slot]) return null;
        var clips = loco[slot].Etc;
        return clips != null && index < clips.Length ? clips[index] : null;
    }

    public bool CanMagicCharge()
    {
        var magic = CurrentMagic;
        return magic && magic.AllowCH;
    }

    public bool BeginMagicCharge()
    {
        var magic = CurrentMagic;
        if (!magic || !magic.AllowCH) return false;
        magic.ChargeStart();
        return true;
    }

    public void EndMagicCharge(bool release)
    {
        var magic = CurrentMagic;
        if (!magic) return;
        if (release) magic.ChargeRelease();
        magic.ChargeEnd();
    }

    public override AttackClip Exceed(PlayerState state)
    {
        var magic = CurrentMagic;
        bool followUp = state.cCurve == CurveState.rattack;
        int next = magic ? magic.StartInd : 0;
        if (followUp)
        {
            if (!magic || !magic.Info.ac) return null;
            next = NextLevel(magic.Info.ac, false, AttackLevel + 1);
        }
        var attack = magic ? magic.GetNextInfo(next) : null;
        // 실패 세팅?
        if (attack == null)
        {
            if (followUp) return null;
            fallback.Clip = Extra(0);
            if (!fallback.Clip) return null;
            attack = fallback;
        }
        AttackLevel = next;
        return attack;
    }

    bool AttackFailed = false;
    public override void AttackPrep()
    {
        var magic = CurrentMagic; AttackFailed = false;
        //if (magic) return;
        if (!magic || !magic.TryCast(this, pl, AttackLevel))
        {
            AttackFailed = true;
            var clip = magic && magic.Info.ac ? magic.Info.ac.FailClip : null;
            pl.anim.ChangeClip(clip ? clip : Extra(1), "CastFail");
        }
        else OnCastSuccess();
    }
    public virtual void Extra(Transform t, Vector3 v) { }
    protected virtual void OnCastSuccess() { }
    public override void AttackEnd()
    {
        if (AttackFailed)
        {
            AttackFailed = false;
            pl.CastFail();
            return;
        }
    }
    public override void AttackFail()
    {
    }
}
