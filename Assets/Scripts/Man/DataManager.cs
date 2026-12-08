using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;
[DefaultExecutionOrder(-999)]
public class DataManager : MonoBehaviour
{
    [Header("FromUI")]
    // Norm, Plus, Minus
    [SerializeField] public Color[] ProgressColor;
    [SerializeField] public List<DoubleList<Sprite>> ButtonSet;
    [SerializeField] public List<DoubleList<Color>> ColorSet;

    [Header("Inform")]
    [SerializeField] public Theresia Theresia;
    public Color[] RarityColor;
    public List<ItemInfo<Weapon>> Weapon;
    public List<ItemInfo<Armor>> Armor;
    public List<ItemInfo<Item>> item;
    [SerializeField] List<AnimCurve> curves;
    public AnimCurve GetCurve(CurveState name) => cvDict[name];


    // RealData
    Dictionary<CurveState, AnimCurve> cvDict = new();

    //Inventory

    [HideInInspector] public List<ItemInfo<Weapon>> Weapons = new();
    [HideInInspector] public List<ItemInfo<Armor>> Armors = new();
    [HideInInspector] public List<ItemInfo<Item>> Items = new();
    

    private void Awake()
    {
        GameManager.instance.Data = this;

        foreach (var j in curves) cvDict.Add(j.name, j);
        int id = 0;
        foreach (var j in Weapon) j.ItemID = id++;
        foreach (var j in Armor) j.ItemID = id++;
        foreach (var j in item) j.ItemID = id++;

        Weapons.Add(MakeWeapon(0)); Weapons.Add(MakeWeapon(1));

    }
    public ItemInfo<Weapon> MakeWeapon(int code)
    {
        var t = Weapon[code].Clone(); t.obj = Instantiate(t.Asset.Obj);
        t.obj.TryGetComponent<ItemEffect>(out t.effect);
        return t;
    }
}
