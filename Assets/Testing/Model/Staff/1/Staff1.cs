using UnityEngine;

public class Staff1 : ItemEffect
{
    Transform[] Cubes;
    Vector3[] Rots;
    private void Awake()
    {
        Cubes = new Transform[4]
        {
            transform.GetChild(0),transform.GetChild(1),transform.GetChild(2),transform.GetChild(3)
        };
        Rots = new Vector3[4]
        {
            Vector3.right*50f,Vector3.up*75f,Vector3.forward*100f,Vector3.one*200f
        };
    }
    [SerializeField] float RSpeed = 1;
    int i;
    private void Update()
    {
        for (i = 0; i < 4; i++) Cubes[i].Rotate(Rots[i]*Time.deltaTime * RSpeed);
    }

    public override void EffectOn(int i)
    {
        RSpeed = 3;
    }
    public override void EffectOff(int i)
    {
        RSpeed = 1;
    }
}
