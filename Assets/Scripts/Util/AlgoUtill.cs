using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public static class MathUtil
{
    public static int Sign(int var) { return (var == 0 ? 0 : (var < 0 ? -1 : 1)); }
    public static float Evaluate(Ease ease, float t)
    {
        return ease switch
        {
            Ease.Linear => t,
            Ease.InQuad => t * t,
            Ease.OutQuad => t * (2f - t),
            Ease.InOutQuad => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t),
            Ease.InCubic => t * t * t,
            Ease.OutCubic => 1f - (1f - t) * (1f - t) * (1f - t),
            Ease.InOutCubic => t < 0.5f ? 4f * t * t * t : 1f - 4f * (1f - t) * (1f - t) * (1f - t),
            Ease.InSine => 1f - Mathf.Cos(t * Mathf.PI * 0.5f),
            Ease.OutSine => Mathf.Sin(t * Mathf.PI * 0.5f),
            Ease.InOutSine => (1f - Mathf.Cos(t * Mathf.PI)) * 0.5f,
            Ease.InBack => t * t * (2.70158f * t - 1.70158f),
            Ease.OutBack => 1f + (t - 1f) * (t - 1f) * (2.70158f * (t - 1f) + 1.70158f),
            Ease.InOutBack => t < 0.5f ? 2f * t * t * (7.189819f * t - 2.5949095f) : 1f + 2f * (t - 1f) * (t - 1f) * (7.189819f * (t - 1f) + 2.5949095f),
            _ => t
        };
    }
    public static int ParseInt(string s)
    {
        int i = 0,n = 0;
        foreach (var c in s)
        {
            i *= 10;
            n = c - '0';
            if (n > 9) return int.MinValue;
            i += n;
        }
        return i;
    }
    public static int Parse1(string s)
    {
        if (s.Length != 1) return int.MinValue;
        int n = s[0] - '0';
        if ((uint)n <= 9) return n;
        n = (s[0] | 0x20) - 'a';
        if ((uint)n <= 5) return n + 10;
        return int.MinValue;
    }
}
#region TOner
// 애는 기니까 분리해둠
public enum Ease
{
    Linear,

    InQuad, OutQuad, InOutQuad,
    InCubic, OutCubic, InOutCubic,
    InSine, OutSine, InOutSine,
    InBack, OutBack, InOutBack,

    Custom
}
public enum LinkType
{
    None,
    Disable,
    Destroy
}
public enum OneType
{
    flt,
    v3,
    cl,
    qt
}

public class TickManager
{
    readonly Dictionary<Type, ITick> ticks = new();

    public void Update() { foreach (var j in ticks.Values) j.Update(); }

    public TickManager()
    {
        Add<float>(Mathf.LerpUnclamped); Add<Vector3>(Vector3.LerpUnclamped);
        Add<Color>(Color.LerpUnclamped); Add<Quaternion>(Quaternion.SlerpUnclamped);
    }

    public void Debug(ref Vector4 v)
    {
        v.x = Get<float>().count; v.y = Get<Vector3>().count;
        v.z = Get<Color>().count; v.w = Get<Quaternion>().count;
    }

    void Add<T>(Func<T, T, float, T> lerp)
    {
        ticks.Add(typeof(T), new Notone<T>(lerp));
    }

    public bool Alive<T>(TOne<T> item) => Get<T>().Alive(item);

    public Notone<T> Get<T>()
    {
        return (Notone<T>)ticks[typeof(T)];
    }

    public bool Regist<T>(TOne<T> t)
    {
        if (!ticks.ContainsKey(typeof(T))) return false;
        return Get<T>().Regist(t);
    }

    public bool Cancle<T>(TOne<T> item)
    {
        return Get<T>().Cancle(item);
    }
}

// Tween 반대 유희임 이상한거 아님;
public class TOne<T>
{
    Action End;
    Action<T> action;
    [SerializeField] AnimationCurve cv;
    [SerializeField] T a, b;
    [SerializeField] float st, dp;
    [SerializeField] bool type; // Update, EndCall
    [SerializeField] bool QuitToEnd = false;
    [SerializeField] Ease es;
    internal Notone<T> Owner;

    internal void Begin(Notone<T> owner)
    {
        if (Owner != owner) Owner?.Remove(this);
        Owner = owner;
        st = 0;
    }
    GameObject link;
    LinkType lkType = LinkType.None; // def, dis, dis a des

    public TOne() { type = true; }
    public TOne(float to) { st = 0; dp = (to == 0 ? 0 : 1f / to); type = true; }
    public TOne(float to, Action<T> act, T aa, T bb)
    {
        st = 0; dp = (to == 0 ? 0 : 1f / to); action = act; a = aa; b = bb; type = true;
    }
    public TOne<T> SetTo(float to) { dp = (to == 0 ? 0 : 1f / to); return this; }
    public TOne<T> SetAB(T A, T B) { a = A; b = B; return this; }
    public TOne<T> SetEase(Ease ease) { es = ease; cv = null; return this; }
    public TOne<T> SetEase(AnimationCurve ac) { es = Ease.Custom; cv = ac; return this; }
    public TOne<T> SetLink(GameObject obj, LinkType lt) { link = obj; lkType = lt; return this; }
    public TOne<T> SetType(bool t) { type = t; return this; }
    public TOne<T> SetAction(Action<T> t) { action = t; return this; }
    public TOne<T> SetComplete(Action t) { End = t; return this; }
    public TOne<T> SetQuitLerp(bool t) { QuitToEnd = t; return this; }

    internal bool LinkExpired => lkType != LinkType.None &&
        (link == null || (lkType == LinkType.Disable && !link.activeInHierarchy));

    internal bool Advance(float delta, Func<T, T, float, T> lerp)
    {
        if (float.IsPositiveInfinity(dp)) return true;
        st += dp * delta;
        if (st >= 1f) return true;
        if (type)
        {
            float p = es == Ease.Custom ? cv.Evaluate(st) : MathUtil.Evaluate(es, st);
            action?.Invoke(lerp(a, b, p));
        }
        return false;
    }

    internal void Complete()
    {
        var complete = End;
        action?.Invoke(b);
        complete?.Invoke();
    }

    internal void Quit()
    {
        if (QuitToEnd) Complete();
    }
}

public interface ITick
{
    void Update();
}
public class Notone<T> : ITick
{
    readonly Func<T, T, float, T> lerp;
    readonly HashSet<TOne<T>> active = new();
    readonly List<TOne<T>> pending = new();
    float lastTime;

    public Notone(Func<T, T, float, T> lerp)
    {
        this.lerp = lerp;
        lastTime = Time.time;
    }

    public int count => active.Count;
    public bool Alive(TOne<T> item) => active.Contains(item);

    public bool Regist(TOne<T> item)
    {
        if (!active.Add(item)) item.Quit();
        item.Begin(this);
        return true;
    }

    internal bool Remove(TOne<T> item)
    {
        if (item == null || item.Owner != this || !active.Remove(item)) return false;
        item.Owner = null;
        return true;
    }

    public bool Cancle(TOne<T> item)
    {
        if (!Remove(item)) return false;
        item.Quit();
        return true;
    }

    public void Update()
    {
        float now = Time.time;
        float delta = now - lastTime;
        lastTime = now;
        if (active.Count == 0) return;
        pending.Clear(); pending.AddRange(active);
        foreach (var obj in pending)
        {
            if (!active.Contains(obj)) continue;
            try
            {
                if (obj.LinkExpired) Cancle(obj);
                else if (obj.Advance(delta, lerp))
                {
                    Remove(obj); obj.Complete();
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
#endregion
#region Button
public static class EventUtil
{
    static void AddButtonEvent(EventTrigger eventTrigger, EventTriggerType Type, Action<PointerEventData> Event)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = Type;
        entry.callback.AddListener((data) => { Event((PointerEventData)data); });
        eventTrigger.triggers.Add(entry);
    }

    public static void ButtonInit(EventTrigger eventTrigger, Action<PointerEventData> OnPointer, Action<PointerEventData> OutPointer,
        Action<PointerEventData> ClickPointer)
    {
        //data.pointerId : left -> -1, right -> -2, Wheel -> -3;
        if (OnPointer != null) AddButtonEvent(eventTrigger, EventTriggerType.PointerEnter, OnPointer);

        if (OutPointer != null) AddButtonEvent(eventTrigger, EventTriggerType.PointerExit, OutPointer);

        if (ClickPointer != null) AddButtonEvent(eventTrigger, EventTriggerType.PointerClick, ClickPointer);
    }
}

public static class EventUtil<T>
{
    static void AddEvent(EventTrigger eventTrigger, EventTriggerType Type, Action<PointerEventData, T> Event, T param)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = Type;
        entry.callback.AddListener((data) => { Event((PointerEventData)data, param); });
        eventTrigger.triggers.Add(entry);
    }

    public static void ButtonInit(EventTrigger eventTrigger, Action<PointerEventData, T> OnPointer, Action<PointerEventData, T> OutPointer, 
        Action<PointerEventData, T> ClickPointer, T i)
    {
        //data.pointerId : left -> -1, right -> -2, Wheel -> -3;
        if (OnPointer != null) AddEvent(eventTrigger, EventTriggerType.PointerEnter, OnPointer, i);

        if (OutPointer != null) AddEvent(eventTrigger, EventTriggerType.PointerExit, OutPointer, i);

        if (ClickPointer != null) AddEvent(eventTrigger, EventTriggerType.PointerClick, ClickPointer, i);
    }
}
#endregion
#region Struct
public class LinkedSet<T> : IEnumerable<T>
{
    LinkedList<T> value = new();
    Dictionary<T, LinkedListNode<T>> Nodes = new();

    public IEnumerator<T> GetEnumerator() { foreach (var v in value) yield return v; }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Clear()
    {
        value.Clear(); Nodes.Clear();
    }

    public void Add(T item)
    {
        Nodes.Add(item,value.AddLast(item));
    }
    public bool Remove(T item)
    {
        if(Nodes.Remove(item,out var t)) { value.Remove(t); return true; }
        return false;
    }

    public bool First(out T var) 
    { 
        if(value.First == null) { var = default; return false; }
        var = value.First.Value; return true;
    }
    public bool Last(out T var)
    {
        if (value.First == null) { var = default; return false; }
        var = value.Last.Value; return true;
    }
    public bool Swap(T a, T b)
    {
        if (!Nodes.TryGetValue(a, out var na) ||!Nodes.TryGetValue(b, out var nb) ||na == nb) return false;

        (na.Value, nb.Value) = (nb.Value, na.Value); (Nodes[a], Nodes[b]) = (Nodes[b], Nodes[a]);
        return true;
    }

    public bool At(int a, out T var)
    {
        var t = value.First;
        while(a-->0 && t != null) t = t.Next;
        if (t != null) var = t.Value; else var = default;
        return t != null;
    }
    public bool PopFirst(out T item)
    {
        var node = value.First;
        if (node == null)
        {
            item = default;
            return false;
        }

        item = node.Value;
        Nodes.Remove(item);
        value.RemoveFirst();
        return true;
    }

    public bool PopLast(out T item)
    {
        var node = value.Last;
        if (node == null)
        {
            item = default;
            return false;
        }

        item = node.Value;
        Nodes.Remove(item);
        value.RemoveLast();
        return true;
    }
}
public class ReserveSystem<T>
{
    public Dictionary<int, T> Content = new();
    Queue<int> ITicket = new();
    LinkedList<int> Reserve = new();
    Dictionary<int, LinkedListNode<int>> Nodes = new();

    public ReserveSystem()
    {
        ITicket.Enqueue(0);
    }

    public int Count => Content.Count;

    public bool First(out T value)
    {
        if(Reserve.First == null) { value = default; return false; }
        value = Content[Reserve.First.Value];
        return true;
    }

    public int Register(T Object)
    {
        int NextT;
        if (!ITicket.TryDequeue(out NextT)) NextT = Content.Count;
        Content[NextT] = Object;
        Nodes.Add(NextT, Reserve.AddLast(NextT));
        return NextT;
    }
    public bool CancleRegister(int _ticket)
    {
        if (!Content.Remove(_ticket)) return false;
        if (Nodes.Remove(_ticket, out var node)) Reserve.Remove(node);
        ITicket.Enqueue(_ticket);
        return true;
    }

    /// <param name="Reuse"> 0 : Remove , 1 : Reuse(First), 2 : Reuse(Last)</param>
    /// <returns>Reserved Object</returns>
    public T Use(int Reuse = 0,bool FIFO = true)
    {
        if (Reserve.First == null) return default(T);
        int curTicket = FIFO ? Reserve.First.Value : Reserve.Last.Value;
        var some = Content[curTicket];
        switch (Reuse)
        {
            case 0: CancleRegister(curTicket); break;
            case 1: break;
            case 2: var node = Reserve.First; Reserve.RemoveFirst(); Reserve.AddLast(node); break;
        }
        return some;
    }

    /// <summary>
    /// Use For Default != null;
    /// </summary>
    /// <param name="Reuse"> 0 : Remove , 1 : Reuse(First), 2 : Reuse(Last)</param>
    public bool TryUse(out T some, int Reuse = 0, bool FIFO = true)
    {
        if (Reserve.First == null) { some = default; return false; }
        int curTicket = FIFO ? Reserve.First.Value : Reserve.Last.Value;
        some = Content[curTicket];
        switch (Reuse)
        {
            case 0: CancleRegister(curTicket); break;
            case 1: break;
            case 2: var node = Reserve.First; Reserve.RemoveFirst(); Reserve.AddLast(node); break;
        }
        return true;
    }
}
public class PriorityQueue<T>
{
    List<T> ele = new List<T>();
    public int Count => ele.Count;
    public bool isEmpty => ele.Count == 0;
    public void Clear() => ele.Clear();
    
    Func<T,T, bool> Compare;
    

    public PriorityQueue(Func<T,T, bool> compare)
    {
        Compare = compare ?? throw new ArgumentNullException(nameof(compare));
    }

    public void Remove(T item)
    {
        if (ele.Count == 0) throw new InvalidOperationException("empty");
        ele.Remove(item);
    } 
    public T top()
    {
        if (ele.Count == 0) throw new InvalidOperationException("empty");
        return ele[0];
    }

    public void push(T x)
    {
        ele.Add(x);
        int i = ele.Count - 1;
        while (true)
        {
            int p = (i - 1) >> 1;
            if (i <= 0 || !Compare(ele[i], ele[p])) break;
            (ele[i], ele[p]) = (ele[p], ele[i]);
            i = p;
        }
    }
    public T pop()
    {
        if (ele.Count == 0) throw new InvalidOperationException("empty");
        var top = ele[0];
        int lr = ele.Count - 1;
        ele[0] = ele[lr]; ele.RemoveAt(lr);
        if (ele.Count > 0)
        {
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < ele.Count && Compare(ele[l], ele[m])) m = l;
                if (r < ele.Count && Compare(ele[r], ele[m])) m = r;
                if (m == i) break;
                (ele[i], ele[m]) = (ele[m], ele[i]); i = m;
            }
        }
        return top;
    }
}
public class PriorityQueue<T1,T2>
{
    List<(T1,T2)> ele = new List<(T1,T2)>();
    public int Count => ele.Count;
    public bool isEmpty => ele.Count == 0;
    public void Clear() => ele.Clear();
    Func<(T1, T2), (T1, T2), bool> Compare;

    public PriorityQueue(Func<(T1, T2), (T1, T2), bool> compare)
    {
        Compare = compare ?? throw new ArgumentNullException(nameof(compare));
    }

    public (T1,T2) top()
    {
        if (ele.Count == 0) throw new InvalidOperationException("empty");
        return ele[0];
    }

    public void push((T1,T2) x)
    {
        ele.Add(x);
        int i = ele.Count - 1;
        while (true)
        {
            int p = (i - 1) >> 1;
            if (i <= 0 || !Compare(ele[i], ele[p])) break;
            (ele[i], ele[p]) = (ele[p], ele[i]);
            i = p;
        }
    }
    public (T1,T2) pop()
    {
        if (ele.Count == 0) throw new InvalidOperationException("empty");
        var top = ele[0];
        int lr = ele.Count - 1;
        ele[0] = ele[lr]; ele.RemoveAt(lr);
        if (ele.Count > 0)
        {
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < ele.Count && Compare(ele[l], ele[m])) m = l;
                if (r < ele.Count && Compare(ele[r], ele[m])) m = r;
                if (m == i) break;
                (ele[i], ele[m]) = (ele[m], ele[i]); i = m;
            }
        }
        return top;
    }
}
public class PoolSystem<T> where T : MonoBehaviour
{
    LinkedSet<T> unused = new(), onused = new();
    Func<IEnumerable<T>, T> collect;
    /// <param name="n"> Pool Count </param>
    /// <param name="inst"> Instantiate Func </param>
    /// <param name="init"> Init Func(ind,obj,release) </param>
    /// <param name="collect"> Collect Func </param>
    public PoolSystem(int n, Func<T> inst,
        Action<int,T, Action<T>> init,
        Func<IEnumerable<T>, T> collect = null)
    {
        this.collect = collect;
        Action<T> release = Return;

        for (int i = 0; i < n; i++)
        {
            T obj = inst();
            init?.Invoke(i,obj,release);
            obj.gameObject.SetActive(false);
            unused.Add(obj);
        }
    }
    public bool Get(out T e)
    {
        if (!unused.PopFirst(out e)) e = Collect();
        if(e != null) onused.Add(e);
        return e != null;
    }
    public void Return(T obj)
    {
        if (!onused.Remove(obj)) return;
        obj.gameObject.SetActive(false);
        unused.Add(obj);
    }

    public void Clear()
    {
        foreach(var j in unused) if(j != null) UnityEngine.Object.Destroy(j);
        foreach(var j in onused) if (j != null) UnityEngine.Object.Destroy(j);
    }


    public T Collect()
    {
        T obj = collect?.Invoke(onused);
        if (!obj || !onused.Remove(obj)) return null;
        obj.gameObject.SetActive(false); onused.Add(obj);
        return obj;
    }
}
#endregion
