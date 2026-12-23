using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Zachetku
{
    // Лупа: ведёте курсором по студенту, его рукам или фото в билете, в стекле видно крупно.
    // Над глазами, ртом и руками стекло наводится на мелочи, которых без него не разглядеть.
    public partial class Game
    {
        const float Glass = 272, FarZoom = 9.6f, HandsX = 432, HandsY = 556, HandsW = 224, HandsH = 80;
        RectTransform lens, twinClip; RawImage lensFar, lensNear, lensTwin; Image handsRest, handsCuffs; Button lensButton, maskButton;
        bool lensInHand = true; string lensZone = "", nearShown = "";
        readonly Dictionary<string, Texture2D> nearPictures = new Dictionary<string, Texture2D>();
        readonly List<RaycastResult> under = new List<RaycastResult>();

        void BuildHands()
        {
            handsCuffs = Ui.Img(scene, "hands_cuffs", HandsX, HandsY, HandsW, HandsH); handsRest = Ui.Img(scene, "hands_rest", HandsX, HandsY, HandsW, HandsH); ShowHands(null);
        }
        void ShowHands(Student st)
        {
            handsRest.enabled = handsCuffs.enabled = st != null; nearPictures.Clear(); nearShown = ""; if (st == null) return;
            handsRest.color = Portrait.SkinColor(st.look.skin); handsCuffs.color = Portrait.BodyColor(st.look.bodyColor);
        }
        void BuildLens()
        {
            lens = Ui.Rect(root, "Lens", 0, 0, Glass, Glass); lens.pivot = new Vector2(.5f, .5f);
            var hole = Ui.Img(lens, "lens_hole", 0, 0, Glass, Glass, Ui.Hex(0x4a5650)); hole.gameObject.AddComponent<Mask>();
            lensFar = Ui.Raw(hole.transform, "Far", null, 0, 0, 10, 10);
            twinClip = Ui.Rect(hole.transform, "Twin", Glass / 2, 0, Glass / 2, Glass); twinClip.gameObject.AddComponent<RectMask2D>();
            Ui.Img(twinClip, null, 0, 0, Glass / 2, Glass, Ui.Hex(0x4a5650)); lensTwin = Ui.Raw(twinClip, "Twin", null, 0, 0, 10, 10); Ui.Img(twinClip, null, 0, 0, 3, Glass, Ui.Hex(0xcea854));
            lensNear = Ui.Raw(hole.transform, "Near", null, 0, 0, 10, 10);
            Ui.Img(lens, "lens", -16, -16, 464, 464); lens.gameObject.SetActive(false);
        }
        void ToggleLens() { lensInHand = !lensInHand; Sfx.Play("click"); RefreshActions(); }

        /// <summary>Что под курсором: face, eyes, teeth, hands, photo или пусто.</summary>
        string LensOver(Vector2 p)
        {
            if (!lensInHand || !canAct || cur == null || pauses > 0 || paused || leaving || blackout || ragHeld || tutorialPanel) return "";
            if (handsRest.enabled && p.x > HandsX + 20 && p.x < HandsX + HandsW - 20 && p.y > HandsY - 6 && p.y < HandsY + HandsH) return "hands";
            float x = (p.x - StudentX) / 4, y = (p.y - StudentY) / 4;
            if (p.y < 544 && x > 12 && x < 108 && y > 12 && y < 130)
                return Mathf.Abs(x - 60) < 24 && Mathf.Abs(y - 57) < 8 ? "eyes" : Mathf.Abs(x - 60) < 15 && Mathf.Abs(y - 85) < 8 && (cur.mask < 0 || cur.maskDown) ? "teeth" : "face";
            if (!photoPic || Input.GetMouseButton(0) || EventSystem.current == null) return "";
            if (!Around(0, photoPic).Contains(p)) return "";
            under.Clear(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, root.TransformPoint(new Vector3(p.x - 960, 540 - p.y))) }, under);
            return under.Count > 0 && under[0].gameObject == photoPic.gameObject ? "photo" : "";   // билет может лежать под другими бумагами
        }
        void AnimateLens()
        {
            var p = Pointer(); lensZone = LensOver(p); bool on = lensZone != "";
            if (lens.gameObject.activeSelf != on) lens.gameObject.SetActive(on);
            if (!on) { nearShown = ""; return; }
            lens.anchoredPosition = new Vector2(p.x, -p.y);
            float x = (p.x - StudentX) / 4, y = (p.y - StudentY) / 4; bool photo = lensZone == "photo", near = lensZone == "eyes" || lensZone == "teeth" || lensZone == "hands";
            if (photo)
            {
                var r = Around(0, photoPic); var t = photoPic.texture; float u = (p.x - r.x) / r.width, v = (p.y - r.y) / r.height;
                Focus(lensFar, t, FarZoom * 80 / t.width, u * t.width, v * t.height, 0); x = u * Portrait.PhotoW + Portrait.PhotoX; y = v * Portrait.PhotoH + Portrait.PhotoTop;
            }
            else if (lensZone != "hands") Focus(lensFar, student.texture, FarZoom, x, y, 0);
            // двойное стекло: слева то, на что смотрите, справа то же место на второй картинке
            bool twin = s.upLoupe && !near && cur.photoSprite == null; twinClip.gameObject.SetActive(twin);
            if (twin && photo) Focus(lensTwin, student.texture, FarZoom, x, y, Glass / 2);
            else if (twin) Focus(lensTwin, photoPic.texture, FarZoom, x - Portrait.PhotoX, y - Portrait.PhotoTop, Glass / 2);
            lensFar.enabled = lensZone != "hands"; lensNear.enabled = near;
            if (!near) { nearShown = ""; return; }
            if (nearShown != lensZone) { nearShown = lensZone; lensNear.color = new Color(1, 1, 1, lensZone == "hands" ? 1 : 0); Sfx.Play("click", .35f); }
            lensNear.color = new Color(1, 1, 1, Mathf.MoveTowards(lensNear.color.a, 1, Time.unscaledDeltaTime * 7));   // стекло наводится на резкость
            var pic = NearPicture(lensZone);
            if (lensZone == "eyes") Focus(lensNear, pic, 6.5f, Mathf.Clamp(50 + (x - 60) * 2.1f, 21, 79), Mathf.Clamp(29 + (y - 57) * .8f, 21, 35), 0);
            else if (lensZone == "teeth") Focus(lensNear, pic, 5.6f, Mathf.Clamp(50 + (x - 60) * 1.8f, 24.4f, 75.6f), Mathf.Clamp(28 + (y - 85) * .5f, 24.4f, 31.6f), 0);
            else Focus(lensNear, pic, 5, 29 + (p.x - HandsX - 20) / (HandsW - 40) * 10, 28, 0);
        }
        /// <summary>Ставит картинку так, чтобы её точка x, y оказалась в середине стекла.</summary>
        static void Focus(RawImage i, Texture t, float zoom, float x, float y, float left)
        {
            i.texture = t; i.rectTransform.sizeDelta = new Vector2(t.width, t.height) * zoom; i.rectTransform.anchoredPosition = new Vector2(Glass / 2 - left - x * zoom, y * zoom - Glass / 2);
        }
        Texture2D NearPicture(string zone)
        {
            Texture2D t; if (nearPictures.TryGetValue(zone, out t)) return t;
            t = zone == "eyes" ? Portrait.CloseEyes(cur.look, cur.eyes) : zone == "teeth" ? Portrait.CloseTeeth(cur.look, cur.teeth) : Portrait.Closeup("close_hands_" + cur.hands.ToString().ToLowerInvariant(), cur.look.skin);
            return nearPictures[zone] = Keep(t);
        }

        // ---------------------------------------------------------------- карантин
        bool MaskDay { get { return s.maskDay == Cycle; } }
        void HandOutMasks() { if (MaskDay) foreach (var q in queue) if (q.student != null) q.student.mask = Random.Range(0, 3); }
        void AskMask()
        {
            if (!canAct || cur.mask < 0 || cur.maskDown) return;
            Spend(3); cur.maskDown = true; PaintFaces(cur); RefreshActions(); Sfx.Play("paper");
            StudentSays(PickLine(IsDouble(cur) ? Content.MaskDouble : cur.flaws.Contains(Flaw.Impostor) ? Content.MaskImpostor : cur.Foreign ? Content.MaskForeign : Content.MaskOk), "Снимите, пожалуйста, маску");
        }
    }
}
