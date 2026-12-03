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

    [Header("Items")]
    [SerializeField] public Theresia Theresia;
    public Color[] RarityColor;


    public List<ItemInfo<Weapon>> Weapon;
    public List<ItemInfo<Armor>> Armor;
    public List<AnimCurve> curves;

    List<int> norm, rare, epic,legd;


    private void Awake()
    {
        GameManager.instance.Data = this;
    }
}
