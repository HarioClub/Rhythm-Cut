using UnityEngine;
using static RhythmCut.Ink;

namespace RhythmCut
{
    public sealed partial class UIManager
    {
        int grab = -1;
        void Panel(float x, float width, string title)
        {
            hud.Round(x + 8, 460, width, 652, 28, Fade(Navy, .2f));
            hud.Round(x, 450, width, 652, 28, Navy);
            hud.Round(x, 450, width - 6, 646, 25, Paper);
            hud.Text(title, x - width / 2 + 44, 189, 36, Navy, 0);
            hud.Box(x, 248, width - 88, 2, Fade(Navy, .22f));
        }

        float Slider(int id, float x, float y, string name, float value, bool timing = false)
        {
            float start = x - 108;
            const float width = 272;
            hud.Text(name, x - 272, y, 22, Navy, 0);
            if (pressed && Over(start + width / 2, y, width + 30, 54))
            {
                grab = id;
                pressed = false;
            }
            if (grab == id)
            {
                float stepCount = timing ? 80 : 100;
                value = Mathf.Round(Mathf.Clamp01((pointer.X - start) / width) * stepCount) / stepCount;
            }
            float handle = start + width * value;
            hud.Round(start + width / 2, y, width, 9, 4, Hex(0xDEDDCF));
            hud.Round(start + width * value / 2, y, width * value, 9, 4, Teal);
            if (timing) hud.Box(start + width / 2, y, 2, 23, Grey);
            hud.Dot(handle, y, 14, Navy);
            hud.Dot(handle, y, 9, grab == id ? Mint : Gold);
            string shown = timing ? Mathf.RoundToInt(value * 400 - 200).ToString("+0;-0;0") + " ms"
                                  : Mathf.RoundToInt(value * 100) + "%";
            hud.Text(shown, x + 272, y, 20, Navy, 1);
            return value;
        }

        void PaintSettings(float x, bool paused)
        {
            Panel(x, 632, "설정");
            hud.Text("SETTINGS", x + 272, 190, 17, Teal, 1, true, 1.8f);
            sound.MusicLevel = Slider(0, x, 296, "음악", sound.MusicLevel);
            sound.HitLevel = Slider(1, x, 362, "효과음", sound.HitLevel);
            sound.ClickLevel = Slider(2, x, 428, "메트로놈", sound.ClickLevel / .4f) * .4f;
            game.OffsetMilliseconds = Mathf.RoundToInt(Slider(3, x, 494, "판정 보정",
                (game.OffsetMilliseconds + 200) / 400f, true) * 400 - 200);
            hud.Text("음악보다 늦게 치는 편이면 값을 높이세요.", x, 541, 18, Grey);
            hud.Box(x, 576, 544, 2, Fade(Navy, .14f));
            if (Click(Control.Stage)) effects.SetStageEffects(!effects.Enabled);
            panel.Layout(Control.Stage, out float toggleX, out float toggleY, out float toggleWidth, out _);
            hud.Text("무대 효과", toggleX - toggleWidth / 2, toggleY, 23, Navy, 0);
            float knob = toggleX + toggleWidth / 2 - 48;
            hud.Round(knob, toggleY, 96, 40, 20, effects.Enabled ? Teal : Grey);
            hud.Dot(knob + (effects.Enabled ? 27 : -27), toggleY, 15, effects.Enabled ? Mint : Paper);
            hud.Text(effects.Enabled ? "ON" : "OFF", knob + (effects.Enabled ? -14 : 14), toggleY, 15, Paper, .5f, true);
            if (MenuButton(Control.Defaults, "기본값"))
            {
                sound.MusicLevel = sound.HitLevel = .7f;
                sound.ClickLevel = .12f;
                game.OffsetMilliseconds = 0;
                effects.SetStageEffects(true);
            }
            sound.ApplyVolumes(paused);
            if (paused)
                hud.Text("ESC   /   P     계속하기", x + 112, 706, 18, Teal);
            else if (MenuButton(Control.Save, "저장하고 닫기", true))
                flow.Switch(Page.Menu);
        }

        void PaintOptions()
        {
            stage.Image("Mint", 270, 420, 548, 548, clock * .25f);
            stage.Image("Apricot", 1350, 520, 516, 516, -clock * .32f);
            stage.Star(1370, 181, 42, Coral, clock * .1f);
            stage.Star(220, 745, 32, Teal);
            PaintSettings(800, false);
        }
    }
}
