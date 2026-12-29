using System.Collections;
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

    [SerializeField] GameObject Mis;
    

    public override void Init(ItemInfo<Weapon> item)
    {
        base.Init(item);
        energy = 0; rMe = MaxEnergy > 0f ? 1f / MaxEnergy : 0f;
        SetFragmentCharge(0f);
        et = new TOne<float>().SetAction(SetEnergy).SetEase(Ease.Linear).SetQuitLerp(false);
        for (int i = 0; i < 25; i++) 
        { var t = Instantiate(Mis).TryGetComponent<Missile>(out var tt); tt?.Set(UseEnd, true); unused.Add(tt); }
    }
    public void UseEnd(Missile i) { i.gameObject.SetActive(false); onused.Remove(i); unused.Add(i); }

    Color cC;
    int ei = 0;
    public void SetEnergy(float x)
    {
        // A full charge takes 10 seconds at 1 FP per second.
        float cost = (x - energy) * 10f * rMe;
        if (cost <= 0f) return;
        var player = GameManager.instance.PlayerScript;
        float paid = player.ConsumeFP(cost);
        ApplyEnergy(paid >= cost ? x : Mathf.Lerp(energy, x, paid / cost));
        if (player.GetState().FP <= 0f) ChargeEnd();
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

    LinkedSet<Missile> unused = new(), onused = new();
    int side = 1;
    public override void Extra(Transform t, Vector3 v)
    {
        

        if (energy >= 0.5f)
        {
            StartCoroutine(Shot(t, v));
            ApplyEnergy(energy - 0.5f);
        }
    }
    IEnumerator Shot(Transform t, Vector3 v)
    {
        int x = Mathf.CeilToInt(energy * 0.4f);
        for (int i = 0; i < x; i++)
        {
            if (!unused.PopFirst(out var e)) yield break;
            e.transform.position = Core.position;
            var pl = GameManager.instance.Player; side *= -1;
            Vector3 init = pl.right * side * Random.Range(3f, 4f) + Vector3.up * Random.Range(1.5f, 2.5f) + pl.forward * 4f;
            e.Init(init, t, v); onused.Add(e);
            yield return GameManager.DotOne;
        }
    }

    public override void ChargeStart()
    {
        if (energy >= MaxEnergy || GameManager.instance.PlayerScript.GetState().FP <= 0f) return;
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
        ApplyEnergy(0);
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
