using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// 라우터 + SceneLoad
[DefaultExecutionOrder(-1000)]
public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    public static WaitForSeconds MinSeconds = new WaitForSeconds(0.05f);
    public static WaitForSeconds OneSec = new WaitForSeconds(1f);
    public static WaitForSeconds TwoSec = new WaitForSeconds(2f);
    public static WaitForSeconds DotOne = new WaitForSeconds(0.1f);
    public static WaitForSeconds DotTwo = new WaitForSeconds(0.2f);
    public static WaitForSeconds DotThree = new WaitForSeconds(0.3f);
    public static WaitForSeconds DotFive = new WaitForSeconds(0.5f);
    public static SettingStatus GStat;
    public static PlayerStatus PStat;

    // Managers
    [HideInInspector] public Transform Player;
    [HideInInspector] public Player PlayerScript;
    //[HideInInspector] public BulletManager bullet;
    [HideInInspector] public UIManager UI;
    [HideInInspector] public DataManager Data;
    [HideInInspector] public AudioManager Audio;
    [HideInInspector] public CameraManager Camera;
    [HideInInspector] public FloatMessage FloatM;
    [HideInInspector] public SettingManager Setting;

    [SerializeField] UnityEngine.EventSystems.EventSystem GameET;

    public Action<int> PlayerHealFunc;


    #region Random
    public static System.Random rng = new System.Random();
    public static int rdseed = 173;
    public static void SetSeed(int seed) => rng = new System.Random(seed);
    public static void ResetSeed() => rng = new System.Random();

    public static void RandomIndex<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapInd = rng.Next(i + 1);
            (list[i], list[swapInd]) = (list[swapInd], list[i]);
        }
    }
    public static List<T> RandomIndex_Return<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapInd = rng.Next(i + 1);
            (list[i], list[swapInd]) = (list[swapInd], list[i]);
        }
        return list;
    }
    #endregion

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            // To NewtonReader
            GStat = new(); // Test
            PStat = new();
            tick = new();
        }
        else Destroy(gameObject);
    }
    public void ToggleET(bool On = true) => GameET.enabled = On;

    ReserveSystem<Action> AcceptEvent = new();
    public int AERegist(Action t) => AcceptEvent.Register(t);
    public bool AECancle(int t) => AcceptEvent.CancleRegister(t);
    public void OnAcceptEvent() => AcceptEvent.Use(1, false)?.Invoke();
    ReserveSystem<Action> CancleEvent = new();
    public int CERegist(Action t) => CancleEvent.Register(t);
    public bool CECancle(int t) => CancleEvent.CancleRegister(t);
    public void OnCancleEvent() => CancleEvent.Use(1,false)?.Invoke();

    public void OnCutScene(bool On = true)
    {       
        if(On)
        {
            Cursor.lockState = CursorLockMode.Confined; Cursor.visible = false;
            PlayerScript.ToggleAction(false);
            //GameManager.instance.Camera.CamSetting(true);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            PlayerScript.ToggleAction(true);
            //GameManager.instance.Camera.CamSetting(false);
        }
    }
    [HideInInspector] public TickManager tick;


    [SerializeField] Vector4 st;
    void Update()
    {
        tick.Update();
        tick.Debug(ref st);
    }


    private readonly PriorityQueue<float> TimeSet = new((a,b) => a < b);
    public void SetTime(float var, bool IsRemove = false)
    {
        if (IsRemove) TimeSet.Remove(var);
        else TimeSet.push(var);
        Time.timeScale = TimeSet.Count > 0 ? TimeSet.top() : 1f;
    }
}
