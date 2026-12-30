using System;
using System.Security.Cryptography;
using UnityEngine;
using Random = UnityEngine.Random;


public class Magic1 : MagicScript
{
    [SerializeField] GameObject Ball;
    [SerializeField] GameObject[] BackPlate;
    Material BMat;
    PoolSystem<MagicBall> bPool;
    TOne<float> Emerge;
    Player pl;

    public override int StartInd => BackPlate[1].activeSelf ? 1 : 0;
    public override void Init(ItemInfo<Magic> item)
    {
        base.Init(item);
        bPool = new PoolSystem<MagicBall>(8, 
            () => Instantiate(Ball).GetComponent<MagicBall>(),
            (i, obj, ret) => obj.Set(i, UseEnd, true)
        );
        var t = BackPlate[0].GetComponent<MeshRenderer>();
        t.material = BMat = new Material(t.material);
        Emerge = new TOne<float>().SetEase(Ease.Linear).SetAB(0, 1).SetTo(1).SetAction(EPlate).SetComplete(EEnd);
    }
    int parm = Shader.PropertyToID("_Progress");
    public void EPlate(float t) => BMat.SetFloat(parm, t);
    public void EEnd() 
    {
        if (!oDi) { BackPlate[0].SetActive(false); BackPlate[1].SetActive(true); }
        else { BackPlate[0].SetActive(false); gameObject.SetActive(false); }
    }

    // 첫 공격시 Effect용 뒷판 생성(Charge 모션 나감)
    // 다음 공격부터 Magic Ball 발사.
    public override void AttackPrep(Action<Transform, Vector3> extra,int i)
    {
        if (i == 0)
        {
            BackPlate[0].SetActive(true); Emerge.SetAB(0, 1); GameManager.instance.tick.Regist(Emerge);
        }
        else Use(extra);
    }

    // 이일단은 10개로 제한함
    public void Use(Action<Transform, Vector3> ext) 
    {
        if (!bPool.Get(out var e)) return;
        float rad = Random.Range(1.047f, 2.094f);
        float dist = Random.Range(1f, 1.5f);
        Vector3 te = transform.position + (transform.forward * Mathf.Cos(rad) + Vector3.up * Mathf.Sin(rad)) * dist;

        Vector3 dir = default;
        var pl = GameManager.instance.Player;
        var cam = GameManager.instance.Camera.MainCam.transform;
        var tg = GameManager.instance.Camera.CurLock;
        if (tg == null)
        {
            Vector3 aim = (cam.position + cam.forward * 35f - te).normalized;
            
            Vector3 horizontal = Vector3.ProjectOnPlane(aim, Vector3.up);
            Vector3 forward = Vector3.RotateTowards(pl.forward, horizontal.normalized, 30f * Mathf.Deg2Rad, 0);
            dir = (forward.normalized * horizontal.magnitude + Vector3.up * aim.y);
            ext?.Invoke(null,te + dir.normalized * 35f );
        }
        else { ext?.Invoke(tg, Vector3.one); dir = tg.position - te; }
        dir.Normalize();
        
        e.Init(dir,te);
    }
    public void UseEnd(MagicBall i) => bPool.Return(i);

    public override void Activate()
    {
        if (pl == null) pl = GameManager.instance.PlayerScript;
        oDi = false;
        gameObject.SetActive(true);
        BackPlate[0].SetActive(false); BackPlate[1].SetActive(false);
        //transform.localPosition = new Vector3(0, 0, -2);
        //transform.localScale = new Vector3(1, 0.5f, 1);
    }
    bool oDi;
    public override void Deactivate()
    {
        oDi = true;
        if (!BackPlate[1].activeInHierarchy) return;
        BackPlate[1].SetActive(false); BackPlate[0].SetActive(true);
        Emerge.SetAB(1,0); GameManager.instance.tick.Regist(Emerge);
    }
    private void OnDestroy()
    {
        bPool.Clear(); Destroy(BMat);
    }
}
