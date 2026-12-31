using UnityEngine;

public abstract class ObjScript : MonoBehaviour
{
    public abstract Item Asset { get; }
    public int Level { get; protected set; }
    protected int LastVersion = -1;
    public Vector2Int InventAt { get; set; }

    public Sprite spr => Asset.Im;
    public string nam => Asset.Name;
    public virtual void Activate() { }
    public virtual void Deactivate() { }
    public virtual void RefreshData() { }
    
}

public abstract class ObjScript<T> : ObjScript where T : Item
{
    public T Info { get; protected set; }
    public override Item Asset => Info;
    // Bound by DataManager after Instantiate, before the weapon is equipped.
    public virtual void Init(T item)
    {
        Info = item;
    }
}
