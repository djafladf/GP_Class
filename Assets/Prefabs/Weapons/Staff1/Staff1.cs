using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public class Staff1 : WeaponScript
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

    int EKey = -1;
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
        energy = x; if (energy >= MaxEnergy) StartInd = 1; if (energy <= 0) StartInd = 0;
        clight.intensity = energy * 0.1f;
        Core.localScale = new Vector3(energy,energy,energy);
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

    public override void AttackPrep(int i)
    {
        GameManager.instance.tick.Cancle<float>(EKey); EKey = -1;
        if (i == 0)
        {
            float mt = (MaxEnergy - energy) * 2 * rMe;

            et = et.SetTo(mt);
            et = et.SetAB(energy, 3);
            ps.Play();
            EKey = GameManager.instance.tick.Regist<float>(et);
        }
    }

    public override void AttackEnd(int i)
    {
        if(ps.isPlaying) ps.Stop();
        //GameManager.instance.tick.Cancle<float>(EKey); EKey = -1;
        //et = et.SetTo(energy * 2 * rMe);
        //et = et.SetAB(energy, 0);
        //EKey = GameManager.instance.tick.Regist<float>(et);
    }

    void OnDisable()
    {
        GameManager.instance.tick.Cancle<float>(EKey); EKey = -1;
        SetEnergy(0);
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
