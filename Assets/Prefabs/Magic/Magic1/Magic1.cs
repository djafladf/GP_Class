using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;


public class Magic1 : MagicScript
{
    [SerializeField] GameObject Ball;
    [SerializeField] GameObject BackPlate;
    LinkedSet<MagicBall> unused = new(), onused = new();
    Player pl;

    public override void Init(ItemInfo<Magic> item)
    {
        base.Init(item);
        for (int i = 0; i < 8; i++) { var t = Instantiate(Ball).TryGetComponent<MagicBall>(out var tt); tt?.Set(i, UseEnd, true); unused.Add(tt); }
    }

    // 첫 공격시 Effect용 뒷판 생성(Charge 모션 나감)
    // 다음 공격부터 Magic Ball 발사.
    public override void AttackPrep(Action<Transform, Vector3> extra,int i)
    {
        Use(extra); return;
        if (i == 0) BackPlate.SetActive(true);
        else Use(extra);
    }

    // 이일단은 10개로 제한함
    public void Use(Action<Transform, Vector3> ext) 
    {
        if (!unused.PopFirst(out var e)) return;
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
        
        e.Init(dir,te); onused.Add(e); 
    }
    public void UseEnd(MagicBall i) { i.gameObject.SetActive(false); onused.Remove(i); unused.Add(i); }

    public override void Activate()
    {
        if (pl == null) pl = GameManager.instance.PlayerScript;
        transform.localPosition = new Vector3(0, 0, -2);
        transform.localScale = new Vector3(1, 0.5f, 1);
    }

    public override void Deactivate()
    {
        //BackPlate.SetActive(false);
        foreach (var j in onused) unused.Add(j); onused.Clear();
    }
    private void OnDestroy()
    {
        foreach (var j in unused) if(j != null) Destroy(j.gameObject); foreach (var j in onused) if(j != null) Destroy(j.gameObject);
    }
}
