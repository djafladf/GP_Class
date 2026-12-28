using UnityEngine;
using UnityEngine.VFX;

public class Staff1 : Catalyst
{
    [Header("Always visible")]
    [SerializeField] Transform[] cubes;
    [SerializeField] Material[] Mats;
    [SerializeField] Light clight;
    [SerializeField] Transform Core;
    [SerializeField] ParticleSystem ps;
    [SerializeField] VisualEffect vfx;

    [SerializeField] Color[] BaseColor;
    [SerializeField] Color AdditiveColor;

    [SerializeField] float MaxEnergy;

    readonly Vector3[] rates = {Vector3.right*50, Vector3.up*75, Vector3.forward*100, Vector3.one*200};
    float energy,rMe;
    int mID = Shader.PropertyToID("_CoreColor");
    int mID2 = Shader.PropertyToID("_Energy");

    TOne<float> et;

    void Awake()
    {
        energy = 0; rMe = MaxEnergy > 0f ? 1f / MaxEnergy : 0f;
        SetFragmentCharge(0f);
        et = new TOne<float>().SetAction(SetEnergy).SetEase(Ease.Linear).SetQuitLerp(false);
    }

    Color cC;
    int ei = 0;
    public void SetEnergy(float x)
    {
        GameManager.instance.UI.CharPoint(1, Time.deltaTime);
        ApplyEnergy(x);
    }

    void ApplyEnergy(float x)
    {
        energy = x; if (energy >= MaxEnergy) StartInd = 1; if (energy <= 0) StartInd = 0;
        GameManager.instance.UI.SetGage(energy * 0.5f);
        float eenergy = energy * 0.33f;
        clight.intensity = energy * 0.25f;
        Core.localScale = new Vector3(eenergy, eenergy, eenergy);
        cC = Color.LerpUnclamped(Color.white,AdditiveColor,energy * rMe); cC.a = 1f;
        for (ei = 0; ei < 3; ei++) Mats[ei].SetColor(mID, BaseColor[ei] * cC);
        SetFragmentCharge(energy * rMe);
    }

    void SetFragmentCharge(float charge)
    {
        if (vfx)
        {
            vfx.SetVector4(mID, new Vector4(1f, 1f, 1f, Mathf.Clamp01(charge)));
            vfx.SetFloat(mID2, energy + 1);
        }
    }

    protected override void OnCastSuccess()
    {
        if (energy >= 2) ApplyEnergy(energy - 2);
    }
    public override void ChargeStart()
    {
        float mt = (MaxEnergy - energy) * 10 * rMe;
        et = et.SetTo(mt); et = et.SetAB(energy, MaxEnergy); ps.Play();
        GameManager.instance.tick.Regist(et);
        base.ChargeStart();
    }
    public override void ChargeEnd()
    {
        GameManager.instance.tick.Cancle(et); ps.Stop();
    }

    public override void AttackEnd()
    {
        if(ps.isPlaying) ps.Stop();
        base.AttackEnd();
    }
    [SerializeField] Sprite gi;
    [SerializeField] Color gc;
    public override void Activate()
    {
        GameManager.instance.UI.InitGage(gi,5, gc, transform);
    }
    public override void Deactivate()
    {
        GameManager.instance.tick.Cancle(et);
        SetEnergy(0);
        GameManager.instance.UI.ReGage(transform);
    }

    void LateUpdate() => Tick(Time.deltaTime);


    void Tick(float dt)
    {
        float spin = (1 + 3.8f * energy);
        for(int j=0;j<4;j++)
        {
            cubes[j].Rotate(rates[j] * dt * spin);
        }
    }
}
