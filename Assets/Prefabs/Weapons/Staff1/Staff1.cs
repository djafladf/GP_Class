using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class Staff1 : ItemEffect
{
    [Header("Always visible")]
    [SerializeField] Transform[] cubes;
    [SerializeField] float RSpeed = 1;

    readonly Vector3[] rates = {Vector3.right*50, Vector3.up*75, Vector3.forward*100, Vector3.one*200};
    float energy;

    int EKey = -1;
    TOne<float> et;
    void Awake()
    {
        energy = 0;
        et = new TOne<float>().SetAction(SetEnergy).SetEase(Ease.Linear).SetLink(gameObject,LinkType.Disable).SetQuitLerp(false);
    }

    public void SetEnergy(float x){ energy = x; }

    public override void EffectOn(int i)
    {
        GameManager.instance.tick.Cancle<float>(EKey); EKey = -1;
        if (i == 0)
        {
            print("ON!");
            et = et.SetTo(3 - energy * 1.5f);
            et = et.SetAB(energy, 3);
            EKey = GameManager.instance.tick.Regist<float>(et);
            print(EKey);
        }
    }

    public override void EffectOff(int i)
    {
        print("OFF!");
        GameManager.instance.tick.Cancle<float>(EKey); EKey = -1;
        et = et.SetTo(energy * 1.5f);
        et = et.SetAB(energy, 0);
        EKey = GameManager.instance.tick.Regist<float>(et);
    }

    void OnDisable()
    {
        energy = 0;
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
