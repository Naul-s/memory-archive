using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 건네주기. #give 태그가 붙은 선택지를 유실물 목록으로 보여 준다.
    /// 다시 고르기가 없으므로 "고른다 → 건넨다" 두 번 눌러야 확정된다 (docs/10 4-1절).
    /// </summary>
    public sealed class GiveView : MonoBehaviour
    {
        RectTransform root;

        public static GiveView Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "Give");
            var view = rt.gameObject.AddComponent<GiveView>();
            view.root = rt;
            rt.gameObject.SetActive(false);
            return view;
        }

        public IEnumerator Pick(IList<ChoiceOption> options, GameState state, Action<int> done)
        {
            Ui.ClearChildren(root);
            root.gameObject.SetActive(true);
            Modal.OpenCount++;
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.4f);

            int pad = Ui.Pad, rowH = Ui.RowH + 2, rowGap = 3;
            float w = Mathf.Round(Ui.W * 0.5f);
            float listH = options.Count * (rowH + rowGap);
            float detailH = Ui.LineH * 2 + 6;
            float h = pad + Ui.LineH + listH + pad / 2f + detailH + pad + Ui.RowH + pad;
            float x = (Ui.W - w) / 2f;
            float y = Mathf.Max(Ui.Margin + Ui.RowH + 4, Mathf.Round((DialogueView.PanelTop - h) / 2f));
            var panel = Ui.Frame(root, "Panel", x, y, w, h, Ui.Panel, Ui.LineSoft);
            // 공책 한 장: 빨간 여백선 왼쪽에 네모 칸, 줄마다 물건 이름, 고르면 빨간 체크와 형광펜
            float paperW = w - 6;                       // 오른쪽 3px은 밑장
            float marginX = pad + 12;
            float textX = marginX + 6;
            Notebook.Margin(panel, marginX, 1, h - 6);
            var title = Ui.Text(panel, "Title", textX, pad - 1, w - textX - pad, Ui.LineH, "무엇을 건넬까", Ui.Accent);
            title.ForceMeshUpdate();
            Notebook.Underline(panel, textX - 1, pad - 1 + Ui.LineH - 3, Mathf.Round(title.preferredWidth) + 4, Ui.Accent);

            float rowY = pad + Ui.LineH;
            float detailY = rowY + listH + pad / 2f;
            // 사연 칸: 포스트잇
            var note = Notebook.PostIt(panel, textX - 2, detailY - 3, paperW - textX - pad + 2, detailH + 6);
            var detail = Ui.Text(note, "Detail", 5, 5, note.sizeDelta.x - 10, detailH, "", Ui.TextDim);
            Ui.Paragraph(detail);

            int selected = -1, confirmed = -1;
            Button confirm = null;
            var checks = new List<Image>();
            var markers = new List<RectTransform>();
            var labels = new List<TextMeshProUGUI>();
            foreach (var opt in options)
            {
                int index = opt.index;
                int me = checks.Count;
                var item = state.items.Find(opt.giveItemId);
                string itemName = item != null ? item.name : opt.text;
                bool examined = item != null && state.IsExamined(item.id);
                // 공책 줄 (글자 바로 아래)
                Notebook.Rule(panel, 2, rowY + rowH, paperW - 3);
                // 네모 칸과 체크
                var box = Notebook.Box(panel, pad, rowY + Mathf.Round((rowH - 7) / 2f) + 1);
                var check = Notebook.Check(panel, pad - 1, rowY + Mathf.Round((rowH - 7) / 2f) - 2);
                if (check != null) check.gameObject.SetActive(false);
                checks.Add(check);
                // 형광펜 (고를 때 칠함)
                var marker = Notebook.Highlight(panel, textX - 3, rowY + 4, 10, rowH - 5);
                marker.gameObject.SetActive(false);
                markers.Add(marker);
                var label = Ui.Text(panel, "Label", textX, rowY + 1, paperW - textX - pad, rowH, itemName, Ui.TextColor, TextAlignmentOptions.MidlineLeft);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                labels.Add(label);
                // 마우스를 올리면: 연필로 그은 점선 밑줄이 생기고, 글자가 살짝 앞으로 나오고, 네모 칸이 빨개진다
                label.ForceMeshUpdate();
                var pencil = Notebook.PencilLine(panel, textX, rowY + rowH - 3, Mathf.Round(label.preferredWidth) + 2);
                pencil.gameObject.SetActive(false);
                // 누르는 자리: 줄 전체 (투명). 칠하지 않으므로 그림을 가리지 않는다
                var hit = Ui.Box(panel, "Item" + index, pad - 2, rowY + 1, paperW - pad, rowH, new Color(1, 1, 1, 0), true);
                var btn = hit.gameObject.AddComponent<Button>();
                var snd = hit.gameObject.AddComponent<UiSound>();
                snd.clickSound = "";
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                var labelX = label.rectTransform.anchoredPosition;
                hit.gameObject.AddComponent<HoverHook>().onHover = on =>
                {
                    bool show = on && selected != index;
                    pencil.gameObject.SetActive(show);
                    label.rectTransform.anchoredPosition = labelX + new Vector2(show ? 2 : 0, 0);
                    if (box != null) box.color = show ? (Color)Ui.Accent : Color.white;
                };
                btn.onClick.AddListener(() =>
                {
                    selected = index;
                    pencil.gameObject.SetActive(false);
                    label.rectTransform.anchoredPosition = labelX;
                    if (box != null) box.color = Color.white;
                    for (int i = 0; i < checks.Count; i++)
                    {
                        bool on = i == me;
                        if (checks[i] != null) checks[i].gameObject.SetActive(on);
                        markers[i].gameObject.SetActive(on);
                        labels[i].color = on ? (Color)Ui.Accent : (Color)Ui.TextColor;
                    }
                    float lw = Mathf.Round(labels[me].preferredWidth) + 6;
                    markers[me].sizeDelta = new Vector2(lw, markers[me].sizeDelta.y);
                    var holder = markers[me];
                    holder.GetChild(0).GetComponent<RectTransform>().sizeDelta = new Vector2(lw - 4, holder.sizeDelta.y);
                    holder.GetChild(2).GetComponent<RectTransform>().anchoredPosition = new Vector2(lw - 2, -1);
                    AudioDirector.Ui("pen");
                    // 사연을 읽은 물건만 사연이 보인다. 조사가 곧 힌트다
                    detail.text = examined
                        ? (string.IsNullOrEmpty(item.hint) ? item.story : item.hint)
                        : "아직 살펴보지 않은 물건이다. (선반에서 살펴볼 수 있다)";
                    detail.color = examined ? (Color)Ui.TextColor : (Color)Ui.TextDim;
                    if (confirm != null) confirm.interactable = true;
                });
                rowY += rowH + rowGap;
            }

            float confirmW = Mathf.Round(Ui.F * 5.5f);
            confirm = Ui.Btn(panel, "Confirm", paperW - pad - confirmW, h - pad - Ui.RowH - 2, confirmW, Ui.RowH, "건넨다", () => confirmed = selected);
            confirm.interactable = false;

            while (confirmed < 0) yield return null;
            Modal.OpenCount--;
            root.gameObject.SetActive(false);
            Ui.ClearChildren(root);
            done(confirmed);
        }
    }
}
