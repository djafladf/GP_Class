using System;
using UnityEngine;

public class TransOne : MonoBehaviour
{
    [SerializeField] OneSet[] Sets;
    [SerializeField] bool Auto = false;

    void Awake()
    {
        foreach (var j in Sets){ j.cM = SetDisable; j.Init();  }
    }
    [System.Serializable]
    public class OneSet
    {
        public enum TT
        {
            Position,
            Scale,
            Rotation,
        }
        [SerializeField] TT tp;
        [SerializeField] bool UseInitial, UseLocal;
        [Header("a->b->a")][SerializeField] Vector3 a, b;
        [SerializeField] float time;
        [Header("EndCall, Update")][SerializeField] bool type;
        [SerializeField] LinkType lt;
        [SerializeField] Ease es;
        [SerializeField] AnimationCurve cv;
        [SerializeField] GameObject gameObject;
        [SerializeField] Transform transform;
        Action<Vector3> act;
        TOne<Vector3> one, Two;

        public void Init()
        {
            if (UseInitial) a = tp switch
            {
                TT.Scale => transform.localScale,
                TT.Rotation => UseLocal ? transform.localEulerAngles : transform.eulerAngles,
                _ => UseLocal ? transform.localPosition : transform.position,
            };
            act = tp switch { TT.Scale => UpdateScale, TT.Rotation => UpdateRot, _ => UpdatePos };
            one = new TOne<Vector3>(time, act, a, b)
                .SetLink(gameObject, lt).SetType(type).SetComplete(OEnd);
            if (es == Ease.Custom) one = one.SetEase(cv); else one = one.SetEase(es);
            Two = new TOne<Vector3>(time, act, b, a).SetLink(gameObject, lt).SetType(type)
                .SetLink(gameObject, lt).SetType(type).SetComplete(CEnd); ;
            if (es == Ease.Custom) Two = Two.SetEase(cv); else Two = Two.SetEase(es);
        }

        public void UpdatePos(Vector3 pos) { if (UseLocal) transform.localPosition = pos; else transform.position = pos; }
        public void UpdateRot(Vector3 rot) { if (UseLocal) transform.localEulerAngles = rot; else transform.eulerAngles = rot; }
        public void UpdateScale(Vector3 scale) { if (UseLocal) transform.localScale = scale; }//world는 몰루

        public Action cM;

        int ot = -1, ct = -1;
        public void Open()
        {
            CancleAll();
            one.Reset();
            ot = GameManager.instance.tick.Regist(one);
        }
        public void OEnd() { ot = -1;  }
        public void Close()
        {
            CancleAll();
            Two.Reset();
            ct = GameManager.instance.tick.Regist(Two);
        }
        public void CEnd() { ct = -1; cM?.Invoke(); }
        public void CancleAll() 
        { 
            GameManager.instance.tick.Cancle<Vector3>(ot); GameManager.instance.tick.Cancle<Vector3>(ct); ot = -1; ct = -1;
        }
        public void Show()
        {
            act.Invoke(b);
            CancleAll();
        }
        public void Hide()
        {
            act.Invoke(a);
            CancleAll();
        }
    }
    public void SetDisable() { ot--; if (ot <= 0) gameObject.SetActive(false); }

    private void OnEnable() { ot = 0; if (Auto) Open(); }

    int ot = 0;
    public virtual void Open()
    {
        gameObject.SetActive (true);
        foreach (var j in Sets) j.Open();
    }
    public virtual void Close()
    {
        if (Sets.Length == 0) { gameObject.SetActive(false); return; }
        ot = Sets.Length;
        foreach (var j in Sets) j.Close();
    }
    public virtual void Show()
    {
        gameObject.SetActive(true);
        foreach (var j in Sets) j.Show();
        ot = Sets.Length;
    }
    public virtual void Hide()
    {
        foreach(var j in Sets)  j.Hide();
        ot = 0;
        gameObject.SetActive(false);
    }
}
