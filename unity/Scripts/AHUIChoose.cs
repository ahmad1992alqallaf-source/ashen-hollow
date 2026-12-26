// Ashen Hollow: a small card with a question and up to four answers (the dungeon's difficulty, and other choices).
using System;
using UnityEngine;
using UnityEngine.UI;

public partial class AHUI
{
    RectTransform chRoot; Text chText; readonly RectTransform[] chBtn = new RectTransform[4]; readonly Text[] chLbl = new Text[4]; Action[] chActs;
    public bool ChooseOpen { get { return chRoot != null && chRoot.gameObject.activeSelf; } }
    public void Choose(string text, string[] labels, Action[] acts)
    {
        if (chRoot == null)
        {
            chRoot = Img("Choose", transform, cgCard != null ? cgCard : white, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(560, 190), Color.white);
            if (cgCard != null) chRoot.GetComponent<Image>().type = Image.Type.Sliced;
            chText = Label(chRoot, "T", "", 18, TextAnchor.UpperCenter, Vector2.zero, new Vector2(520, 70), Color.white);
            chText.rectTransform.anchorMin = chText.rectTransform.anchorMax = new Vector2(0.5f, 1f); chText.rectTransform.pivot = new Vector2(0.5f, 1f); chText.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            chText.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var b = Img("C" + i, chRoot, i == 0 ? (cgPillSky != null ? cgPillSky : white) : (cgPillGlass != null ? cgPillGlass : white), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(120, 46), Color.white);
                b.GetComponent<Image>().type = Image.Type.Sliced;
                chLbl[i] = Center(Label(b, "T", "", 16, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(116, 40), Color.white)); chLbl[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                chBtn[i] = b;
                taps.Insert(0, new TapBtn { rt = b, layer = 14, act = () => { var a = chActs != null && k < chActs.Length ? chActs[k] : null; chRoot.gameObject.SetActive(false); if (a != null) a(); } });
            }
        }
        int n = Mathf.Min(4, labels.Length); chActs = acts; chText.text = text;
        float w = 128f, x0 = -(n - 1) * w / 2f;
        for (int i = 0; i < 4; i++)
        {
            chBtn[i].gameObject.SetActive(i < n);
            if (i < n) { chBtn[i].anchoredPosition = new Vector2(x0 + i * w, 34f); chLbl[i].text = labels[i]; }
        }
        chRoot.gameObject.SetActive(true); chRoot.SetAsLastSibling(); AHSound.Play("coin");
    }
    public void PressChoose(int k) { if (!ChooseOpen) return; var a = chActs != null && k < chActs.Length ? chActs[k] : null; chRoot.gameObject.SetActive(false); if (a != null) a(); }
    public void CloseChoose() { if (chRoot != null) chRoot.gameObject.SetActive(false); }
}
