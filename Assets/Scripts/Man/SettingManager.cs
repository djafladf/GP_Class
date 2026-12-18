using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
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
    (string modifier, string key)[] shortcuts;
    readonly Dictionary<int, int> addedBindings = new();
    int interactRow;
    public string InteractLabel => interactRow >= 0 ? ShortcutLabel(interactRow) : "—";

    HashSet<string> ExclusiveActions = new()
    {
        "RHand", "LHand", "Dodge", "Urg", "Jump", "Crouch"
    };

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
            (move, 2),                    // 0  Up (W)
            (move, 4),                    // 1  Down (S)
            (move, 6),                    // 2  Left (A)
            (move, 8),                    // 3  Right (D)
            (p.FindAction("Dodge"), 0),   // 4
            (p.FindAction("Urg"),0),      // 5  긴회
            (p.FindAction("LHand"), 1),   // 6  왼손
            (p.FindAction("RHand"), 1),   // 7  오른손
            (p.FindAction("Charge"),0),   // 8  차징
            (p.FindAction("Jump"), 0),    // 9
            (p.FindAction("Lock"), 0),    // 10
            (p.FindAction("Double"), 0),  // 11
            (p.FindAction("Interact"), 0),// 12
            (p.FindAction("Special"), 0), // 13
            (p.FindAction("Crouch"),0),   // 14
            (p.FindAction("Scroll"), 0),  // 15
            (p.FindAction("Palet"),0),    // 16
            (ui.FindAction("Cancel"), 0), // 17
            (ui.FindAction("Select"),0)   // 18,
            };
        shortcuts = new (string, string)[l];
        KeyImages = new Image[l]; KeyBinds = new TMP_Text[l]; ActionName = new TMP_Text[l];
        for (i = 0; i < l; i++)
        {
            if (!Keys[i].TryGetComponent<EventTrigger>(out var et)) et = Keys[i].AddComponent<EventTrigger>();
            ActionName[i] = Keys[i].transform.GetChild(0).GetComponent<TMP_Text>();
            KeyImages[i] = Keys[i].transform.GetChild(1).GetComponent<Image>();
            KeyBinds[i] = Keys[i].transform.GetChild(1).GetChild(0).GetComponent<TMP_Text>();
            var (action, index) = KeyActions[i];
            var binding = action.bindings[index];
            if (action.name.CompareTo("Interact") == 0) interactRow = i;

            if (binding.isComposite)
            {
                var parts = ModifierParts(action, index);
                ShowShortcut(i, action.bindings[parts.modifier].effectivePath, action.bindings[parts.key].effectivePath);
            }
            else ShowShortcut(i, null, binding.effectivePath); 
            EventUtil<int>.ButtonInit(et, OnKey, OffKey, OnClick, i);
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
    KeyControl pendingModifier;
    readonly List<InputAction> pausedActions = new();
    int CurKeyChange = -1;
    bool OnKeyChange = false;
    float ignoreClicksUntil;

    public void OnClick(PointerEventData dt, int ind)
    {
        if (OnKeyChange || Time.unscaledTime < ignoreClicksUntil || dt.button != PointerEventData.InputButton.Left) return;
        CurKeyChange = ind;
        ChangeKey();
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

    string KeyIcon(string path)
    {
        var name = KeyName(path);
        return TSAsset && TSAsset.GetSpriteIndexFromName(name) >= 0
            ? $"<sprite name=\"{name}\">" : name;
    }

    static string KeyName(string path) => InputControlPath.ToHumanReadableString(path,
        InputControlPath.HumanReadableStringOptions.OmitDevice);

    public string ShortcutLabel(int row)
    {
        var (modifier, key) = shortcuts[row];
        if (string.IsNullOrEmpty(key)) return "—";
        return modifier == null ? KeyIcon(key) : $"{KeyIcon(modifier)} + {KeyIcon(key)}";
    }

    void ShowShortcut(int row, string modifier, string key)
    {
        shortcuts[row] = (modifier, key);
        stat.KeyBindings[row] = string.IsNullOrEmpty(key) ? "" :
            (modifier == null ? "" : KeyName(modifier) + " + ") + KeyName(key);
        var label = KeyBinds[row];
        string text = ShortcutLabel(row);
        if (label.text == text) return;
        label.text = text;
        // Keep icon size stable. Only shrink long text fallbacks for missing artwork.
        label.fontSize = label.fontSizeMax;
        float width = label.rectTransform.rect.width;
        if (width > 0 && label.preferredWidth > width)
            label.fontSize = Mathf.Max(30, label.fontSizeMax * width / label.preferredWidth);
    }

    int KeyTicket = -1;
    void ChangeKey()
    {
        GameManager.instance.FloatM.Init($"<size=150%><color=red>{ActionName[CurKeyChange].text}</color> 입력 중\n할당 해제 <sprite name=\"delete\">  취소 <sprite name=\"backspace\"></size>");
        GameManager.instance.ToggleET(false);
        KeyTicket = GameManager.instance.CERegist(null);
        OnKeyChange = true;
        pendingModifier = null;
        foreach (var action in PlayerInput.FindActionMap("UI").actions) PauseAction(action);
        PauseAction(KeyActions[CurKeyChange].action);
        InputSystem.onAfterUpdate += ReadShortcut;
    }

    void PauseAction(InputAction action)
    {
        if (!action.enabled) return;
        pausedActions.Add(action);
        action.Disable();
    }

    bool IsModifier(Key key) => key is Key.LeftShift or Key.RightShift or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt;

    void ReadShortcut()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.backspaceKey.wasPressedThisFrame) { EndCapture(); return; }
        if (keyboard != null && keyboard.deleteKey.wasPressedThisFrame) { AssignShortcut(null, ""); return; }

        string key = null;
        if (keyboard != null)
        {
            foreach (var control in keyboard.allKeys)
            {
                if (IsModifier(control.keyCode))
                {
                    if (control.isPressed || control.wasPressedThisFrame) pendingModifier = control;
                }
                else if (control.wasPressedThisFrame) key = "<Keyboard>/" + control.name;
            }
        }

        string modifier = pendingModifier == null ? null : "<Keyboard>/" + pendingModifier.name;
        
        var mouse = Mouse.current;
        if (mouse != null)
        {
            ButtonControl button = mouse.leftButton.wasPressedThisFrame ? mouse.leftButton :
                mouse.rightButton.wasPressedThisFrame ? mouse.rightButton :
                mouse.middleButton.wasPressedThisFrame ? mouse.middleButton :
                mouse.forwardButton.wasPressedThisFrame ? mouse.forwardButton :
                mouse.backButton.wasPressedThisFrame ? mouse.backButton : null;
            if (button != null)
            {
                ignoreClicksUntil = Time.unscaledTime + 0.2f;
                AssignShortcut(modifier, "<Mouse>/" + button.name);
                return;
            }
            if (mouse.scroll.y.ReadValue() != 0 && KeyActions[CurKeyChange].action.name == "Scroll")
                key = "<Mouse>/scroll/y";
        }

        // A modifier alone is committed on release so it can also start a chord.
        if (key != null) AssignShortcut(modifier, key);
        else if (pendingModifier != null && !pendingModifier.isPressed) AssignShortcut(null, modifier);
    }

    (int modifier, int key) ModifierParts(InputAction action, int root)
    {
        int modifier = -1, key = -1;
        var bindings = action.bindings;
        for (int i = root + 1; i < bindings.Count && bindings[i].isPartOfComposite; i++)
        {
            if (string.Equals(bindings[i].name, "modifier", System.StringComparison.OrdinalIgnoreCase)) modifier = i;
            if (string.Equals(bindings[i].name, "binding", System.StringComparison.OrdinalIgnoreCase)) key = i;
        }
        return (modifier, key);
    }

    bool SameControl(string a, string b)
    {
        if (string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase)) return true;
        if (a == null || b == null) return false;
        // The default Shift/Ctrl/Alt bindings cover both physical keys.
        return (a, b) switch
        {
            ("<Keyboard>/shift", "<Keyboard>/leftShift" or "<Keyboard>/rightShift") => true,
            ("<Keyboard>/ctrl", "<Keyboard>/leftCtrl" or "<Keyboard>/rightCtrl") => true,
            ("<Keyboard>/alt", "<Keyboard>/leftAlt" or "<Keyboard>/rightAlt") => true,
            _ => false
        };
    }

    void AssignShortcut(string modifier, string key)
    {
        int row = CurKeyChange;
        var (action, index) = KeyActions[row];
        if (modifier != null && action.bindings[index].isPartOfComposite)
        {
            EndCapture("이동 방향은 단일 키만 사용할 수 있습니다.");
            return;
        }
        string ksub,modi;
        bool exclusive = ExclusiveActions.Contains(action.name);
        for (int i = 0; i < shortcuts.Length; i++)
        {
            if (i == row || key.Length == 0) continue;
            (modi,ksub) = shortcuts[i];
            if ((modifier != null && modi == null && ExclusiveActions.Contains(KeyActions[i].action.name) &&SameControl(ksub, modifier))||
                (modifier == null && modi != null &&exclusive && SameControl(modi, key)))
                {
                    EndCapture($"<color=#406A91>{ActionName[i].text}</color>에서 사용중인 키와 충돌합니다.");
                    return;
                } 
        }

        // Only replace the keyboard/mouse slot. Keep the original gamepad bindings intact.
        try
        {
            ApplyShortcut(action, index, row, modifier, key);
            ShowShortcut(row, modifier, key);
            if (row == interactRow) GameManager.instance.UI.UpdateInteractKey(InteractLabel);
        }
        finally { EndCapture(); }
    }

    void ApplyShortcut(InputAction action, int index, int row, string modifier, string key)
    {
        if (addedBindings.TryGetValue(row, out int previous))
        {
            action.ChangeBinding(previous).Erase();
            addedBindings.Remove(row);
        }

        // Preserve authored composites. A single key uses a temporary standalone binding.
        if (action.bindings[index].isComposite)
        {
            var parts = ModifierParts(action, index);
            action.ApplyBindingOverride(parts.modifier, modifier ?? "");
            action.ApplyBindingOverride(parts.key, modifier == null ? "" : key);
            if (modifier == null && key.Length != 0)
            {
                addedBindings[row] = action.bindings.Count;
                action.AddBinding(key, groups: "Keyboard&Mouse");
            }
            return;
        }

        action.ApplyBindingOverride(index, modifier == null ? key : "");
        if (modifier == null) return;
        addedBindings[row] = action.bindings.Count;
        action.AddCompositeBinding("OneModifier")
            .With("Modifier", modifier, "Keyboard&Mouse")
            .With("Binding", key, "Keyboard&Mouse");

    }

    void EndCapture(string error = null)
    {
        InputSystem.onAfterUpdate -= ReadShortcut;
        OnKeyChange = false;
        pendingModifier = null;
        foreach (var action in pausedActions) action.Enable();
        pausedActions.Clear();
        GameManager.instance.CECancle(KeyTicket);
        KeyTicket = -1;
        GameManager.instance.ToggleET(true);
        if (error == null) GameManager.instance.FloatM.Close(-1, true);
        else GameManager.instance.FloatM.Init(error, closingTime: 2f);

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
        if (OnKeyChange) EndCapture();
        if (WindowKey != -1) GameManager.instance.CECancle(WindowKey);
    }

    #endregion
}
