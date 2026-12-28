using System;
using UnityEngine;

public class MagicBall : MonoBehaviour
{
    [SerializeField] protected Transform Ball; protected Vector3 originSize;
    [SerializeField] protected float ChargeTime = 1f, MaxSpeed;
    [SerializeField] protected GameObject[] Part;
    protected Rigidbody rg;
    protected SphereCollider sp;
    protected int ind;
    public virtual void Set(int id, Action<MagicBall> t, bool IsP)
    {
        ind = id; ReturnFunc = t;
        tag = IsP ? GameManager.instance.Data.AttackTags[0] : GameManager.instance.Data.AttackTags[1];
        AttackT = IsP ? 0 : 1;

        rg = GetComponent<Rigidbody>(); sp = GetComponent<SphereCollider>();
        Charge = new TOne<float>().SetEase(Ease.OutQuad).SetAB(0, 1).SetAction(ChargeBall).
            SetComplete(ShootBall).SetLink(gameObject, LinkType.Disable).SetTo(ChargeTime);
        originSize = Ball.localScale;

        gameObject.SetActive(false);
    }

    protected TOne<float> Charge;
    public virtual void ChargeBall(float time) { Ball.localScale = originSize * time; }
    public virtual void ShootBall() { rg.linearVelocity = dir * MaxSpeed; sp.enabled = true; }

    int AttackT = 0;
    Vector3 dir = default;
    Action<MagicBall> ReturnFunc;
    public virtual void Init(Vector3 Dir,Vector3 pos)
    {
        transform.position = pos; gameObject.SetActive(true);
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
            // 일단 타격감은 나주엥 생각함.
            ReturnFunc?.Invoke(this);
        }
    }
    protected virtual void OnDisable()
    {
        rg.linearVelocity = Vector3.zero; sp.enabled = false;
    }
}
