using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;


[DefaultExecutionOrder(-900)]
public class SettingManager : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite[] TogImageSet;
    public Color[] KeyImageSet;
    [SerializeField] TMP_SpriteAsset TSAsset;

    [SerializeField] InputActionAsset PlayerInput;

    [Header("Sound")]
    [SerializeField] List<SliderSub> Sounds;
    [Header("Camera")]
    [SerializeField] List<SliderSub> Cams;
    [Header("System")]
    [SerializeField] List<SliderSub> Systems1;
    [SerializeField] List<Toggles> Systems2;
    [Header("Key")]
    [SerializeField] List<GameObject> Keys;


    TMP_Text[] ActionName;
    Image[] KeyImages;
    TMP_Text[] KeyBinds;

    (InputAction action, int bindingIndex)[] KeyActions;
    Dictionary<string, string> Binded = new();

    SettingStatus stat;
    void Awake()
    {
        if (GameManager.instance.Setting == null)
        {
            GameManager.instance.Setting = this;
            Cursor.lockState = CursorLockMode.Confined; Cursor.visible = false;
        }
        else { Destroy(gameObject); return; }
        WindowKey = GameManager.instance.CERegist(TogleWindow);

        int i = 0, l = Keys.Count; stat = GameManager.GStat;

        // Setting Window
        Root = new Node(gameObject); WindowSet.Add(Root);

        // Setting Key // 일단은 따로 저장은 안함
        var p = PlayerInput.FindActionMap("Player");
        var ui = PlayerInput.FindActionMap("UI");

        var move = p.FindAction("Move");

        KeyActions = new (InputAction, int)[]
            {
            (move, 2),                   // 0  Up (W)
            (move, 4),                   // 1  Down (S)
            (move, 6),                   // 2  Left (A)
            (move, 8),                   // 3  Right (D)
            (p.FindAction("Dodge"), 0),  // 4
            (p.FindAction("LHand"), 1),  // 5
            (p.FindAction("RHand"), 1),  // 6
            (p.FindAction("Jump"), 0),   // 7
            (p.FindAction("Lock"), 0),   // 8
            (p.FindAction("Double"), 0), // 9
            (p.FindAction("Interact"), 0),// 10
            (p.FindAction("Special"), 0),// 11
            (p.FindAction("Crouch"),0),
            (p.FindAction("Scroll"), 0), // 12
            (p.FindAction("Palet"),0), // 13
            (ui.FindAction("Cancel"), 0), // 14
            (ui.FindAction("Select"),0) // 15,
            };
        


        KeyImages = new Image[l]; KeyBinds = new TMP_Text[l]; ActionName = new TMP_Text[l];
        for (i = 0; i < l; i++)
        {
            if (!Keys[i].TryGetComponent<EventTrigger>(out var et)) et = Keys[i].AddComponent<EventTrigger>();
            ActionName[i] = Keys[i].transform.GetChild(0).GetComponent<TMP_Text>();
            KeyImages[i] = Keys[i].transform.GetChild(1).GetComponent<Image>();
            KeyBinds[i] = Keys[i].transform.GetChild(1).GetChild(0).GetComponent<TMP_Text>();
            KeyBinds[i].spriteAsset = TSAsset; KeyBinds[i].fontSize = 75; KeyBinds[i].richText = true;
            string nmm = InputControlPath.ToHumanReadableString(
                KeyActions[i].action.bindings[KeyActions[i].bindingIndex].effectivePath,
                        InputControlPath.HumanReadableStringOptions.OmitDevice
                    );
            GameManager.GStat.KeyBindings[i] = nmm;
            KeyBinds[i].text = $"<sprite name=\"{nmm}\">";

            EventUtil<int>.ButtonInit(et, OnKey, OffKey, OnClick, i);

            Binded.Add(KeyActions[i].action.bindings[KeyActions[i].bindingIndex].effectivePath, ActionName[i].text);
        }
    }

    private void Start()
    {
        for (int i = 0; i < Sounds.Count; i++) Sounds[i].Init(stat.Sounds[i]);
        Cams[0].Init(stat.FOV[0]); Cams[1].Init(stat.FOV[1]); Cams[2].Init(stat.CamDist[0]); Cams[3].Init(stat.CamDist[1]);
        Cams[4].Init(stat.ScrollV); Cams[5].Init(stat.ScrollH); Cams[6].Init(stat.DampV[0]); Cams[7].Init(stat.DampV[1]);
        Cams[8].Init(stat.DampH[0]); Cams[9].Init(stat.DampH[1]); Cams[10].Init(stat.Shake);

        Systems1[0].Init(stat.LockDist); Systems1[1].Init(stat.CurveTime); Systems1[2].Init((float)stat.NextAble); Systems1[3].Init(stat.RunTime);
        Systems2[0].Init(stat.AllowSameLock ? 1 : 0); Systems2[1].Init(stat.AutoLockChange ? 1 : 0);
        Systems2[2].Init(stat.SameNext ? 0 : 1); Systems2[3].Init(stat.RunToggle ? 1 : 0);
    }

    #region KeySetting
    InputActionRebindingExtensions.RebindingOperation rebind;
    int CurKeyChange = -1;
    bool OnKeyChange = false;

    public void OnClick(PointerEventData dt, int ind)
    {
        if (OnKeyChange) return;
        CurKeyChange = ind;
        ChangeKey(KeyActions[ind]);
    }

    public void OnKey(PointerEventData dt, int ind)
    {
        if (OnKeyChange) return;
        CurKeyChange = ind;
        KeyImages[ind].color = KeyImageSet[1];
    }

    public void OffKey(PointerEventData dt, int ind)
    {
        KeyImages[ind].color = KeyImageSet[0];
    }

    public string PathToHuman(ref string rt)
    {
        return InputControlPath.ToHumanReadableString(rt,
                        InputControlPath.HumanReadableStringOptions.OmitDevice);
    }

    int KeyTicket = -1;
    public void ChangeKey((InputAction,int) ActionSet)
    {
        GameManager.instance.FloatM.Init($"<size=150%><color=red>{ActionName[CurKeyChange].text}</color> 입력 중\n 할당 해제<Sprite name=\"delete\">  취소<Sprite name=\"backspace\"></size>");
        GameManager.instance.ToggleET(false);
        KeyTicket = GameManager.instance.CERegist(null);
        OnKeyChange = true;

        bool Changed = true;
        string nm = "";
        var (action, bindingIndex) = ActionSet;
        action.Disable();
        rebind = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsHavingToMatchPath("<Mouse>")
            .WithExpectedControlType<ButtonControl>()
            .WithCancelingThrough(Keyboard.current.backspaceKey)
            .OnApplyBinding((op, path)=>
            {
                nm = PathToHuman(ref path);
                if (Binded.ContainsKey(path))
                {
                    Changed = false;
                    GameManager.instance.FloatM.Init(
                        $"입력된 키 <color=#B04A55>{nm}</color>은 현재\n<color=#406A91>{Binded[path]}</color>에서 사용중 입니다.",
                        closingTime: 2f
                        );
                    return;
                }
                KeyBinds[CurKeyChange].text = $"<sprite name=\"{nm}\">";
                Binded.Remove(action.bindings[bindingIndex].effectivePath);
                Binded.Add(path, ActionName[CurKeyChange].text);
                action.ApplyBindingOverride(bindingIndex, path);
            })
            .OnComplete(op =>
            {
                op.Dispose();
                rebind = null;
                action.Enable();
                OnKeyChange = false;
                if (Changed) { if (CurKeyChange == 10) GameManager.instance.UI.UpdateInteractKey(nm); GameManager.instance.FloatM.Close(-1, true); }
                GameManager.instance.ToggleET(true); GameManager.instance.CECancle(KeyTicket); KeyTicket = -1;
            }).OnCancel(op =>
            {
                op.Dispose();
                rebind = null;
                action.Enable();
                GameManager.instance.FloatM.Close(-1, true);
                OnKeyChange = false; GameManager.instance.ToggleET(true); GameManager.instance.CECancle(KeyTicket); KeyTicket = -1;
            })
            .Start();
    }
    #endregion



    #region Something Windows

    class Node
    {
        public Node parent;
        public GameObject self;
        public TransOne Oner;
        public LinkedSet<Node> child;

        public Node(GameObject _self, Node _parent = null)
        {
            parent = _parent; self = _self; child = new();
            if(_parent != null) _parent.child.Add(this);
            Oner = self.GetComponent<TransOne>();
            WindowDict.Add(_self, this);
        }

        public void Open()
        {
            if (!self) return;
            self.SetActive(true);
            if (Oner != null) Oner.Open();
        }
        public void Close()
        {
            if (!self) return;
            if (Oner != null) Oner.Close();
            else if(self) self.SetActive(false);
        }
        public void Hide()
        {
            if (!self) return;
            if (Oner != null) Oner.Hide();
            else if (self) self.SetActive(false);
        }
        public void Show()
        {
            if (!self) return;
            if (Oner != null) Oner.Show();
            else if (self) self.SetActive(true);
        }

        public void RemoveNode()
        {
            parent?.Removechild(this); parent = null;
            while (child.Last(out var T)) T.RemoveNode();
            WindowSet.Remove(this); WindowDict.Remove(self);
            Close();
        }
        public void Removechild(Node node)
        {
            child.Remove(node);
        }
    }

    [SerializeField] GameObject MinMenu;

    Node Root; // Manager

    static LinkedSet<Node> WindowSet = new();  // Root 기본 탑재
    static Dictionary<GameObject, Node> WindowDict = new();

    int WindowKey = -1;
    public void TogleWindow()
    {
        // Cur Root = Manager
        // Rollback
        WindowSet.Last(out var t);
        if (t == Root)
        {
            GameManager.instance.OnCutScene(false);
            GameManager.instance.Camera.CamSetting(false);
            AddWindow(MinMenu);
        }
        // End Menu Mode
        else
        {
            t.RemoveNode(); WindowSet.Last(out t);
            if (t == Root)
            {
                GameManager.instance.OnCutScene();
                GameManager.instance.Camera.CamSetting(true);
            }
            else t.Open();
        }
    }

    // 일단은 계층적으로 켜진다고 생각해( grand -> grandchild 같은건 없다)
    // 일단은 Root 하위에 다 있다고 생각읋..?
    public void AddWindow(GameObject window)
    {
        WindowSet.Last(out var et); var t = et;
        if (t.self.transform != window.transform.parent) t.Close();
        var wt = new Node(window, WindowDict[window.transform.parent.gameObject]);
        WindowSet.Add(wt); wt.Open();
    }

    /// <summary>
    /// Root 직속 자식에서는 사용 금지.
    /// </summary>
    public void JustRemove(GameObject window)
    {
        if(WindowDict.TryGetValue(window,out var t)) t.RemoveNode();
    }

    private void OnDestroy()
    {
        if (WindowKey != -1) GameManager.instance.CECancle(WindowKey);
    }

    #endregion
}
