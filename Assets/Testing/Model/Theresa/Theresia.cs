using UnityEditor.PackageManager;
using UnityEngine;

public class Theresia : MonoBehaviour
{
    [SerializeField] GameObject SoulObj;
    FragmentAssembly FA;
    [SerializeField]Animator anim;
    [SerializeField]Transform mTrans;

    private void Awake()
    {
        FA = GetComponent<FragmentAssembly>();
        anim = GetComponent<Animator>();
        mTrans = transform.parent;
    }
    private void Start()
    {
        mTrans.gameObject.SetActive(false);
    }

    public void ToggleRestUI(int l)
    {
        if (l == 0) GameManager.instance.UI.ToggleRest(false);
        else GameManager.instance.UI.ToggleRest(true);
    }

    public void OnLevelUp()
    {
        GameManager.instance.UI.LevelUpSetting();
    }

    public void GreatFire(int i)
    {
        SoulObj.SetActive(i==0);
    }

    public void Greating()
    {
        anim.SetTrigger("Great");
    }

    public void Appear(Transform Pos = null, Vector3 Rot = default)
    {
        try
        {
            if (Pos != null)
            {
                mTrans.position = Pos.position;
                mTrans.forward = Rot;
            }
            if (!mTrans.gameObject.activeSelf) mTrans.gameObject.SetActive(true);
            else FA.Begin(true);

            var state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("Disappear"))
            {
                float p = Mathf.Clamp01(state.normalizedTime);
                anim.Play("Appear", 0, 1f - p);
            }
            else anim.SetTrigger("Appear");
        }
        catch(System.Exception e)
        {
            print(e);
        }
    }

    public void DisApeear()
    {
        if (!mTrans.gameObject.activeSelf) return;
        var state = anim.GetCurrentAnimatorStateInfo(0);
        FA.Begin(false);
        if (state.IsName("Appear"))
        {
            float p = Mathf.Clamp01(state.normalizedTime);
            anim.Play("Disappear", 0, 1f - p);
        }
        else anim.SetTrigger("Disappear");
    }

    public void Disable()
    {
        mTrans.gameObject.SetActive(false);
    }
}
