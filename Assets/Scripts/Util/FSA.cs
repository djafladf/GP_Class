using UnityEngine;

public class FSAAttribute : PropertyAttribute
{
    public readonly int Size;

    public FSAAttribute(int size) : base(true)
    {
        Size = Mathf.Max(0, size);
    }
}
