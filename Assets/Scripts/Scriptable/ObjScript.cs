using UnityEngine;

public abstract class ObjScript<T> : MonoBehaviour where T : Item
{
    public ItemInfo<T> Item { get; protected set; }
    public T Info => Item.Asset;
    public Sprite spr => Item.Asset.Im;

    // Bound by DataManager after Instantiate, before the weapon is equipped.
    public virtual void Init(ItemInfo<T> item)
    {
        Item = item;
    }
    public virtual AttackClip Exceed(PlayerState st) { return null; }
    public virtual void Activate() { }
    public virtual void Deactivate() { }
}
