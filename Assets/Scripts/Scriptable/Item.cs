using UnityEngine;

public class Item : ScriptableObject
{
    public string Name;
    public int MaxCount;
    public int DBId;
    [Range(0, 4)] public int hat;
    public float Weight;

    // 표기용
    public string Describe;
    public GameObject Obj;
    public Sprite Im;
}
