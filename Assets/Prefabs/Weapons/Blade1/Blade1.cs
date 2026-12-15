using UnityEngine;
using UnityEngine.VFX;

public class Blade1 : WeaponScript
{
    [SerializeField] Material mat;
    [SerializeField] Transform B, T;
    [SerializeField] Color _Emissive_Color;
    [SerializeField] VisualEffect vf;

    int _Emissive = Shader.PropertyToID("_Emissive_Color");
    float intens = 0f;
    void LateUpdate()
    {
        intens = Mathf.PingPong(Time.time,2) - 1f;
        var c = _Emissive_Color * Mathf.Pow(2f,intens); c.a = 1;
        mat.SetColor(_Emissive,c);
    }
    public override void EffectOn(int i)
    {
        GameManager.instance.PlayerScript.trail.Regis(B,T);
        GameManager.instance.PlayerScript.trail.On();
        vf.Play();
    }
    public override void EffectOff(int i)
    {
        vf.Stop();
        GameManager.instance.PlayerScript.trail.Off();
    }
}
