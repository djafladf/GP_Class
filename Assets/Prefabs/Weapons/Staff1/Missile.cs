using System;
using UnityEngine;

public class Missile : MonoBehaviour
{
    [SerializeField] Transform Trail;
    [SerializeField] GameObject HitEffectPref;
    GameObject HitEffect;

    protected Rigidbody rig; protected Collider col;

    public Vector3 rotateVector = new Vector3(0, 600, 600);
    public float mSpeed, fPower, acc;

    Transform FollowT;
    Vector3 FollowV;
    bool OnFollow;

    float elapsed = 0;

    protected virtual void FixedUpdate()
    {
        var lv = rig.linearVelocity;
        var dt = Time.deltaTime;
        Trail.Rotate(rotateVector * dt);

        elapsed += dt; float power = Mathf.Clamp01(elapsed * fPower); power = power * power;
        

        Vector3 Dir;
        if (OnFollow && FollowT == null) Dir = lv.normalized;
        else Dir = ((FollowT == null ? FollowV : FollowT.position) - transform.position).normalized;

        Vector3 v = Vector3.ProjectOnPlane(lv, Dir);
        lv -= v * Mathf.Clamp01(10f * power * dt);
        lv += Dir * 65f * power * dt;
        float s = Mathf.Min(mSpeed, lv.magnitude + acc * dt);
        rig.linearVelocity = lv.normalized * s;
    }
    int initi;
    public virtual void Set(int i,Action<Missile> f, bool IsP)
    {
        initi = i;
        ReturnFunc = f; tag = IsP ? GameManager.instance.Data.AttackTags[0] : GameManager.instance.Data.AttackTags[1];
        AttackT = IsP ? 0 : 1;
        rig = GetComponent<Rigidbody>(); col = GetComponent<Collider>();
        gameObject.SetActive(false);
    }
    public virtual void Init(Vector3 Init,Transform TT = null, Vector3 TV = default)
    {
        gameObject.SetActive(true);
        FollowT = TT; FollowV = TV; OnFollow = TT != null; elapsed = 0;
        rig.linearVelocity = Init; col.enabled = true;
    }
    
    Action<Missile> ReturnFunc;
    int AttackT = 0;
    protected virtual void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(GameManager.instance.Data.AttackTags[AttackT ^ 1]))
        {//DMG

        }
        else if (!other.CompareTag(GameManager.instance.Data.AttackTags[AttackT]))
        {
            if (HitEffect == null) HitEffect = Instantiate(HitEffectPref);
            if (HitEffect.activeInHierarchy) HitEffect.SetActive(false);
            HitEffect.transform.position = transform.position - rig.linearVelocity.normalized * 0.65f;
            HitEffect.SetActive(true);
            ReturnFunc?.Invoke(this);
        }
    }

    protected virtual void OnDisable()
    {
        rig.linearVelocity = Vector3.zero; col.enabled = false;
    }
}
