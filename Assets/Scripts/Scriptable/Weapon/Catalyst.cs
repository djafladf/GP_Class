public class Catalyst : WeaponScript
{
    Player player;
    DataManager data;

    MagicScript chargingMagic;
    MagicScript castingMagic;

    MagicScript CurrentMagic
    {
        get
        {
            int i = player.GetState().mi;

            return i < data.Magic.Count? data.Magic[i] : null;
        }
    }

    public override void Init(ItemInfo<Weapon> item)
    {
        base.Init(item);

        player = GameManager.instance.PlayerScript;
        data = GameManager.instance.Data;
    }

    public override AttackClip Exceed(PlayerState state)
    {
        bool charged = state.cCurve == CurveState.charge;
        var magic = charged ? chargingMagic : CurrentMagic;
        if (!magic) return null;
        var attack = magic.Exceed(state);
        if (attack == null) return null;
        castingMagic = magic;
        if (charged) magic.ChargeRelease();
        else magic.NormalCast();

        return attack;
    }

    public override void ChargeStart()
    {
        chargingMagic = CurrentMagic;

        if (chargingMagic) chargingMagic.ChargeStart();
    }

    public override void ChargeEnd()
    {
        if (chargingMagic) chargingMagic.ChargeEnd();
        chargingMagic = null;
    }

    public override void AttackPrep()
    {
        if (castingMagic) castingMagic.AttackPrep(0);
    }

    public override void AttackEnd()
    {
        if (castingMagic) castingMagic.AttackEnd(0);
        castingMagic = null;
    }

    public override void AttackFail()
    {
        //player.CastFail();
    }

    public bool CanCharge()
    {
        var magic = CurrentMagic;

        return magic && magic.AllowCH;
    }
}