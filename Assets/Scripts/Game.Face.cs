using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Лицо преподавателя на пульте. Нервы видны по причёске, рту и бровям, усталость по векам и мешкам под глазами,
    // события дня дают короткую гримасу. Усталость только показывается, на правила она не влияет.
    public partial class Game
    {
        const float FacePixel = 3, FaceSize = 54 * FacePixel;
        RectTransform faceFrame, faceBody; Image faceBack; Text faceLabel;
        readonly Dictionary<string, Image> faceLayers = new Dictionary<string, Image>();
        string reaction = ""; float reactionUntil, meBlinkAt, yawnAt, yawnUntil; bool dirtyFace, furryFace; float coffeeRest;

        /// <summary>0 — бодр, 100 — спит сидя: недосып с прошлых ночей плюс сегодняшние часы.</summary>
        float Fatigue { get { return Mathf.Clamp(s.tired + (clock - DayStart) / (DayEnd - DayStart) * 70 - coffeeRest, 0, 100); } }

        void BuildFace()
        {
            // рамка заходит на край кафедры, чтобы лицо было крупным
            faceFrame = Ui.Img(root, "ui_panel", SceneW - FaceSize - 24, SceneH - 58, FaceSize + 12, FaceSize + 12, Ui.Hex(0x6a736c)).rectTransform;
            faceBack = Ui.Img(faceFrame, null, 6, 6, FaceSize, FaceSize, Ui.Hex(0x33423c));
            faceBack.gameObject.AddComponent<RectMask2D>();
            faceBody = Ui.Rect(faceBack.transform, "Me", 0, 0, FaceSize, FaceSize);
            foreach (var n in new[] { "suit", "face", "bags", "stubble", "white", "veins", "pupil", "lid", "hair", "brow", "glasses", "mouth", "mask", "dirt", "fur" })
                faceLayers[n] = Ui.Img(faceBody, null, 0, 0, FaceSize, FaceSize);
            faceLayers["sweat"] = Ui.Img(faceBody, "me_sweat", 0, 0, 10 * FacePixel, 12 * FacePixel);
            Ui.Img(faceBack.transform, null, 0, FaceSize - 26, FaceSize, 26, new Color(.07f, .08f, .08f, .86f));
            faceLabel = Ui.Fit(Ui.Txt(faceBack.transform, "", 2, FaceSize - 26, FaceSize - 4, 26, 18, Ui.Paper, TextAnchor.MiddleCenter), 11);
        }

        /// <summary>Короткая гримаса: glad, hurt, shock, warm.</summary>
        void React(string how, float seconds = 1.8f) { reaction = how; reactionUntil = Time.time + seconds; }

        void Layer(string name, string sprite)
        {
            var i = faceLayers[name]; i.enabled = sprite != null; if (sprite == null) return;
            var sp = Resources.Load<Sprite>("Art/me_" + sprite); if (i.sprite != sp) i.sprite = sp;
        }

        void AnimateFace()
        {
            bool visible = shiftOn && !tugging && !(storyPanel && storyPanel.gameObject.activeSelf);
            if (faceFrame.gameObject.activeSelf != visible) faceFrame.gameObject.SetActive(visible);
            if (!visible) return;
            float now = Time.time, tired = Fatigue; int nerves = s.nerves;
            string r = now < reactionUntil ? reaction : blackout ? "shock" : ragHeld ? "fight" : "";

            // моргание, зевота и дёрганое веко
            if (now > meBlinkAt + .13f) meBlinkAt = now + (nerves < 25 ? Random.Range(.4f, 1.4f) : Random.Range(1.8f, 4.5f));
            bool blink = now > meBlinkAt;
            if (tired < 50 || r != "") yawnAt = now + Random.Range(6f, 12f);
            else if (now > yawnAt) { yawnUntil = now + 1.7f; yawnAt = now + Random.Range(11f, 20f); }
            bool yawn = now < yawnUntil && r == "";

            string white = "white", pupil = "pupil", lid = null, brow, mouth;
            // нервы
            if (nerves > 75) { brow = "brow_up"; mouth = "mouth_smile"; }
            else if (nerves > 50) { brow = "brow_calm"; mouth = "mouth_flat"; }
            else if (nerves > 25) { brow = "brow_worry"; mouth = "mouth_frown"; }
            else { brow = "brow_worry"; mouth = nerves > 12 ? "mouth_wobble" : "mouth_grit"; white = "white_wide"; pupil = "pupil_small"; }
            // усталость тянет веки вниз, пока нервы не держат глаза открытыми
            if (tired > 78 && nerves > 25) { lid = "lid_low"; brow = "brow_droop"; if (mouth == "mouth_smile") mouth = "mouth_flat"; }
            else if (tired > 48 && nerves > 25) lid = "lid_half";
            // гримасы
            if (r == "glad") { lid = "lid_happy"; brow = "brow_up"; mouth = "mouth_smile"; }
            if (r == "warm") { lid = "lid_closed"; brow = "brow_calm"; mouth = "mouth_smile"; }
            if (r == "hurt") { lid = null; brow = "brow_worry"; mouth = "mouth_grit"; }
            if (r == "shock") { white = "white_wide"; pupil = "pupil_small"; lid = null; brow = "brow_up"; mouth = "mouth_open"; }
            if (r == "fight") { white = "white"; pupil = "pupil"; lid = null; brow = "brow_angry"; mouth = "mouth_grit"; }
            if (yawn) { lid = "lid_closed"; brow = "brow_up"; mouth = "mouth_yawn"; }
            else if (blink && r != "glad" && r != "shock") lid = "lid_closed";

            Layer("suit", "suit"); Layer("face", "face"); Layer("white", white); Layer("pupil", pupil); Layer("lid", lid); Layer("brow", brow); Layer("mouth", mouth);
            Layer("bags", tired > 60 ? "bags2" : tired > 30 ? "bags1" : null);
            Layer("veins", nerves <= 25 || tired > 85 ? "veins" : null);
            Layer("hair", nerves > 60 ? "hair0" : nerves > 25 ? "hair1" : "hair2");
            Layer("glasses", nerves <= 25 || r == "fight" ? "glasses_askew" : "glasses");
            int week = s.endless ? 1 + s.wave : s.day; Layer("stubble", week >= 5 ? "stubble2" : week >= 3 ? "stubble1" : null);   // бриться некогда
            Layer("mask", MaskDay ? "mask" : null);
            Layer("dirt", dirtyFace ? "dirt" : null); Layer("fur", furryFace ? "fur" : null);

            // бледнеет от нервов, краснеет в драке
            faceLayers["face"].color = r == "fight" ? Ui.Hex(0xffc8b8) : Color.Lerp(Ui.Hex(0xc4dcc0), Color.white, Mathf.Clamp01(nerves / 45f));
            // зрачки следят за курсором, при панике бегают
            var look = Pointer() - new Vector2(SceneW - FaceSize / 2 - 18, SceneH + 20);
            var eye = nerves <= 25 && r == "" ? new Vector2(Mathf.Sin(now * 9) > 0 ? 1 : -1, 0) : new Vector2(Mathf.Clamp(Mathf.Round(look.x / 220), -2, 2), Mathf.Clamp(Mathf.Round(look.y / 200), -1, 1));
            faceLayers["pupil"].rectTransform.anchoredPosition = new Vector2(eye.x, -eye.y) * FacePixel;

            // пот катится с виска
            var drop = faceLayers["sweat"]; drop.enabled = nerves <= 45; float fall = now * (nerves <= 25 ? .7f : .35f) % 1;
            drop.rectTransform.anchoredPosition = new Vector2(39, -(14 + fall * 24)) * FacePixel; drop.color = new Color(1, 1, 1, Mathf.Clamp01((1 - fall) * 3));

            // дыхание, клевание носом, дрожь
            float y = Mathf.Sin(now * (nerves <= 25 ? 7 : 1.8f)) > .3f ? 1 : 0, x = 0;
            if (tired > 78 && r == "" && !yawn) y += Mathf.Max(0, Mathf.Sin(now * .9f)) * 3;
            if (nerves <= 12 || r == "hurt" || r == "fight") x = Mathf.Sin(now * 55) > 0 ? 1 : -1;
            faceBody.anchoredPosition = new Vector2(x, -Mathf.Round(y)) * FacePixel;

            faceBack.color = Color.Lerp(Ui.Hex(0x5a2a28), Ui.Hex(0x33423c), Mathf.Clamp01((nerves - 10) / 40f));
            faceLabel.text = nerves <= 12 ? "НА ГРАНИ" : nerves <= 25 ? "ПАНИКА" : tired > 78 ? "ЗАСЫПАЕТ" : nerves <= 50 ? "НА ВЗВОДЕ" : tired > 48 ? "УСТАЛОСТЬ" : nerves > 75 ? "БОДРОСТЬ" : "СПОКОЙСТВИЕ";
            faceLabel.color = nerves <= 25 ? Ui.Hex(0xff9a88) : nerves <= 50 || tired > 78 ? Ui.Lamp : Ui.Paper;
        }
    }
}
