using System;
using UnityEngine;

public class MagicBall : MonoBehaviour
{
    [SerializeField] protected Transform Ball; protected Vector3 originSize;
    [SerializeField] protected float ChargeTime = 1f, MaxSpeed;
    [SerializeField] protected GameObject[] Part;
    [SerializeField] protected GameObject HitEffectPref;
    protected GameObject HitEffect;
    protected Rigidbody rg;
    protected SphereCollider sp;
    protected int ind;
    public virtual void Set(int id, Action<MagicBall> t, bool IsP)
    {
        ind = id; ReturnFunc = t;
        tag = IsP ? GameManager.instance.Data.AttackTags[0] : GameManager.instance.Data.AttackTags[1];
        AttackT = IsP ? 0 : 1;

        rg = GetComponent<Rigidbody>(); sp = GetComponent<SphereCollider>();
        Charge = new TOne<float>().SetEase(Ease.Linear).SetAB(0, 1).SetAction(ChargeBall).
            SetComplete(ShootBall).SetLink(gameObject, LinkType.Disable).SetTo(ChargeTime);
        originSize = Ball.localScale;
        HitEffect = Instantiate(HitEffectPref);
        HitEffect.SetActive(false);

        gameObject.SetActive(false);
    }

    protected TOne<float> Charge;
    public virtual void ChargeBall(float time)
    {
        float size = 1f - (1f - time) * (1f - time);
        size -= 0.22f * Mathf.SmoothStep(0f, 1f, (time - 0.76f) / 0.15f);
        size += 0.22f * Mathf.SmoothStep(0f, 1f, (time - 0.91f) / 0.09f);
        Ball.localScale = originSize * size;
    }
    public virtual void ShootBall() { rg.linearVelocity = dir * MaxSpeed; sp.enabled = true; }

    int AttackT = 0;
    Vector3 dir = default;
    Action<MagicBall> ReturnFunc;
    public virtual void Init(Vector3 Dir,Vector3 pos)
    {
        transform.position = pos;
        Ball.localScale = originSize * 0.01f;
        sp.enabled = false;
        gameObject.SetActive(true);
        rg.linearVelocity = Vector3.zero; Part[0].SetActive(true); Part[1].SetActive(true);
        dir = Dir; GameManager.instance.tick.Regist(Charge);
    }
    protected virtual void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(GameManager.instance.Data.AttackTags[AttackT ^ 1])) 
        {//Damage
                                                                                   
        }
        else if(!other.CompareTag(GameManager.instance.Data.AttackTags[AttackT]))
        {
            if (HitEffect.activeInHierarchy) HitEffect.SetActive(false);
            HitEffect.transform.position = transform.position - dir * 0.15f;
            HitEffect.SetActive(true);
            ReturnFunc?.Invoke(this);
        }
    }
    protected virtual void OnDestroy()
    {
        if (HitEffect) Destroy(HitEffect);
    }

    protected virtual void OnDisable()
    {
        rg.linearVelocity = Vector3.zero; sp.enabled = false;
    }
}
