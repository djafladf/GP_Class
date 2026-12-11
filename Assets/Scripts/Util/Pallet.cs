using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Pallet : MonoBehaviour
{
    [SerializeField] RectTransform Mid;
    [SerializeField] Transform PParent;
    [SerializeField] RectTransform gud;

    int Tiles = 4; // 나중엔 Fill Rad등으로 조절하는걸로

    [SerializeField] Sprite[] spr;
    [SerializeField] Color[] cr;

    // 위부터 반시계
    Image[] Piece;
    Image[] Mini;
    TMP_Text[] Texts;
    Action[] Selected;
    Vector2[,] TxPos;
    Vector2[,] ImPos;

    float rad,mrad;
    float oPrad;
    float ofset;

    RectTransform rct;
    private void Awake()
    {
        rct = GetComponent<RectTransform>();
        TxPos = new Vector2[Tiles,2]; ImPos = new Vector2[Tiles,2];
        Piece = new Image[Tiles]; Texts = new TMP_Text[Tiles]; Mini = new Image[Tiles]; Selected = new Action[Tiles]; 
        for(int i = 0; i < Tiles; i++)
        {
            var gt = PParent.GetChild(i);
            Piece[i] = gt.GetComponent<Image>(); Texts[i] = gt.GetChild(0).GetComponent<TMP_Text>(); Mini[i] = gt.GetChild(1).GetComponent<Image>();
            Piece[i].sprite = spr[0]; Texts[i].color = cr[0]; Mini[i].color = cr[0];
            TxPos[i, 0] = Texts[i].transform.localPosition; TxPos[i, 1] = TxPos[i, 0] * 1.1f; 
            ImPos[i, 0] = Mini[i].transform.localPosition; ImPos[i, 1] = ImPos[i, 0] * 1.1f;
        }
        rad = Mid.sizeDelta.x * 0.15f;  mrad = rad * rad;
        oPrad = 360f / Tiles; ofset = oPrad * 0.5f;
        gameObject.SetActive(false); 
        to = new TOne<Vector3>(0.2f, TChange, Vector3.zero, Vector3.one).SetEase(Ease.OutBack).SetLink(gameObject, LinkType.Disable).SetComplete(()=>tt=-1);
        fr = new TOne<Vector3>(0.2f, TChange, Vector3.one, Vector3.zero).SetEase(Ease.InQuad).SetLink(gameObject, LinkType.Disable).SetComplete(() => { ft = -1; gameObject.SetActive(false); });
    }

    public void Init(List<string> ta, List<Action> sa)
    {
        if(ta.Count < Tiles || sa.Count < Tiles) return;
        for (int i = 0; i < Tiles; i++) { Texts[i].text = ta[i]; Selected[i] = sa[i]; }
        transform.position = Input.mousePosition;
    }

    [HideInInspector]public int curs = -1;

    void Change(int id,int on = 0)
    {
        if (id < 0 || id > Tiles) return;
        Piece[id].sprite = spr[on]; Texts[id].color = cr[on]; Texts[id].transform.localPosition = TxPos[id, on]; Texts[id].fontSize = 30 + on * 5;
        Mini[id].color = cr[on]; Mini[id].transform.localPosition = ImPos[id,on]; Mini[id].rectTransform.sizeDelta = Vector2.one * (60 + on * 10);
    }

    private void Update()
    {
        var dr = Input.mousePosition - transform.position;
        if (dr.sqrMagnitude < mrad) { gud.localPosition = dr; Change(curs); curs = -1; }
        else
        {
            dr = dr.normalized; dr.z = 0; gud.localPosition = dr * rad;
            var deg = Mathf.Atan2(-dr.y, -dr.x) * Mathf.Rad2Deg + 180f + ofset;
            
            var ccurs = (Mathf.FloorToInt(deg / oPrad) - 1 + Tiles) % Tiles;
            //Texts[0].text = $"{Mathf.FloorToInt(ccurs)}";
            if (ccurs != curs)
            {
                Change(curs); curs = ccurs; Change(curs, 1);
            }
        }
    }

    public void TChange(Vector3 t)
    {
        rct.localScale = t;
    }
    TOne<Vector3> to,fr;
    int tt, ft;
    public void On()
    {
        GameManager.instance.tick.Cancle<Vector3>(tt);
        GameManager.instance.tick.Cancle<Vector3>(ft);
        to.Reset(); tt = GameManager.instance.tick.Regist(to);
        Cursor.visible = true;
        gameObject.SetActive(true);
    }
    public void Off()
    {
        GameManager.instance.tick.Cancle<Vector3>(tt);
        GameManager.instance.tick.Cancle<Vector3>(ft);
        fr.Reset(); ft = GameManager.instance.tick.Regist(fr);
        Cursor.visible = false;
    }
}
