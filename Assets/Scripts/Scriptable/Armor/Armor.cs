using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Armor", menuName = "Game/Armor")]
public class Armor : Item
{
    // 머, 갑, 장, 신
    public int Parts;
    public float Weight;
    public float Stagger;
    // 참, 타, 관, 속, 아, 내성
    public float[] Reduce;
    // 추후 구현
    public Action BEffect;
}
