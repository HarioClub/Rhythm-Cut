using UnityEngine;
using static RhythmCut.Ink;

namespace RhythmCut
{
    public sealed partial class UIManager
    {
        static readonly string[] RecordArt = { "Apricot", "Mint", "Lavender", "Honey" };

        public void Paint()
        {
            SelectPanel(CurrentPage);
            pressed = notes.Pressed;
            if (!notes.Held) grab = -1;
            stage.Begin();
            hud.Begin();
            stage.Image("paper", 800, 450, 1600, 900);
            switch (CurrentPage)
            {
                case Page.Menu: PaintMenu(); break;
                case Page.Help: PaintHelp(); break;
                case Page.Options: PaintOptions(); break;
                case Page.Playing: PaintPlayfield(); break;
                case Page.Paused: PaintPlayfield(); PaintPause(); break;
                case Page.Results: PaintResult(); break;
            }
            if (CurrentPage == Page.Playing) PaintStroke();
            stage.Flush();
            hud.Flush(panel.Surface);
        }

        int shownSeconds = -1;
        string timeText;

        void PaintRemainingTime()
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(map.Length - System.Math.Max(0, songTime))));
            // The track list rounds the clip length. Keep that starting value,
            // then count down whole seconds without showing zero before the end.
            seconds = Mathf.Min(seconds, Mathf.RoundToInt((float)map.Length));
            if (shownSeconds != seconds)
            {
                shownSeconds = seconds;
                timeText = (seconds / 60).ToString("D2") + ":" + (seconds % 60).ToString("D2");
            }
            hud.Text("남은 시간", 590, 443, 17, Grey, 0);
            hud.Text(timeText, 724, 443, 21, Navy, 1);
        }

        void PaintPause()
        {
            hud.Box(800, 450, 1600, 900, Fade(Navy, .43f));
            Panel(468, 608, "일시 정지");
            hud.Text("ESC   /   P", 725, 190, 18, Teal, 1, true, 1);
            hud.Image("Mint", 357, 385, 176, 176, .25f);
            hud.Image("album", 306, 383, 178, 178, -.09f);
            hud.Text(sound.TrackTitle, 476, 341, 40, Navy, 0);
            hud.Text(sound.TrackArtist, 478, 394, 24, Grey, 0);
            hud.Text(remix ? "REMIX" : "NORMAL", 479, 443, 18, Teal, 0, true, 1.6f);
            PaintRemainingTime();
            if (MenuButton(Control.Resume, "계속하기", true, true)) flow.Resume();
            if (MenuButton(Control.Retry, "다시 플레이")) flow.PlaySong();
            if (MenuButton(Control.Menu, "메인 메뉴")) flow.MainMenu();
            if (CurrentPage == Page.Paused) PaintSettings(1120, true);
        }

        // Freeze the printed values before the saved high score changes.
        sealed class ResultPrint
        {
            public readonly bool NewBest;
            public readonly string[] ScoreGroups;
            public readonly string Best, Combo, Perfect, Good, Miss, Tempo, Stamp, Rate;

            public ResultPrint(Performance run, int best, int bpm)
            {
                NewBest = run.Score > best;
                ScoreGroups = FormatScore(run.Score).Split(',');
                Best = "최고 점수   " + FormatScore(best);
                Combo = run.MaxCombo.ToString();
                Perfect = run.Perfects.ToString();
                Good = run.Goods.ToString();
                Miss = run.Misses.ToString();
                Tempo = bpm + " BPM";

                // A missed sleeve locks the disc inside it. Only the sleeve gets a verdict.
                int hits = run.Perfects + run.Goods;
                int judged = hits + run.Misses;
                bool full = run.MaxCombo > 0 && run.MaxCombo == run.Notes.Count;
                Stamp = full ? (run.Goods == 0 ? "ALL PERFECT" : "FULL COMBO") : "HIT RATE";
                float percent = judged == 0 ? 0 : 100f * hits / judged;
                Rate = percent.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
            }

            public static string FormatScore(int value) =>
                value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        }
        ResultPrint result;

        void ResultStamp(float age)
        {
            const float x = 654, y = 617;
            float drop = Mathf.Clamp01((age - .32f) / .24f);
            if (drop <= 0) return;
            float scale = drop * (1 + .26f * Mathf.Sin(drop * Mathf.PI));
            float r = 92 * scale;
            // A scalloped gold foil seal with a dark pressed edge.
            hud.Dot(x + 4, y + 7, r * 1.06f, Fade(Navy, .24f));
            for (int layer = 0; layer < 2; ++layer)
            {
                Color32 ink = layer == 0 ? Navy : Gold;
                float inset = layer * 3 * scale;
                hud.Dot(x, y, r - inset, ink);
                for (int i = 0; i < 20; ++i)
                {
                    Point2 p = Point2.Polar(i * Mathf.PI / 10 + .08f) * (r * .91f);
                    hud.Dot(x + p.X, y + p.Y, r * .165f - inset, ink);
                }
            }
            hud.Ring(x, y, r * .86f, 2 * scale, Navy);
            hud.Star(x, y - 51 * scale, 10 * scale, Navy);
            hud.Text(result.Stamp, x, y - 21 * scale, (result.Stamp.Length > 8 ? 15 : 18) * scale, Navy, .5f, true, scale);
            hud.Text(result.Rate, x, y + 16 * scale, 36 * scale, Navy, .5f, true);
            hud.Star(x, y + 51 * scale, 8 * scale, Navy);
        }

        void ResultGrade(float x, string label, string count, Color32 ink)
        {
            hud.Dot(x - 10 - hud.Measure(label, 17, true, 1) * .5f, 602, 6, ink);
            hud.Text(label, x + 6, 602, 17, Grey, .5f, true, 1);
            hud.Text(count, x, 650, 41, Navy, .5f, true);
        }

        void DrawScore(string[] groups, float x, float y, float maxSize, float maxWidth, Color32 ink, float align = .5f)
        {
            // The heavy typeface has no comma. Set the regular punctuation on the digit baseline.
            float width = (groups.Length - 1) * .30f;
            foreach (string group in groups) width += hud.Measure(group, 1, true);
            float size = Mathf.Min(maxSize, maxWidth / width);
            float left = x - width * size * align;
            for (int i = 0; i < groups.Length; ++i)
            {
                if (i > 0)
                {
                    hud.Text(",", left + size * .15f, y, size * .94f, ink);
                    left += size * .30f;
                }
                hud.Text(groups[i], left, y, size, ink, 0, true);
                left += hud.Measure(groups[i], size, true);
            }
        }

        void ResultTicket(float age, Color32 accent)
        {
            const float x = 1188, w = 664;
            hud.Round(x + 6, 452, w, 508, 24, Navy);
            hud.Round(x, 444, w, 508, 24, Navy);
            hud.Round(x, 559, w - 7, 271, 21, Paper);
            hud.Box(x, 431, w - 7, 44, Paper);

            hud.Text("최종 점수", 900, 241, 26, Paper, 0);
            if (result.NewBest)
            {
                hud.Star(1322, 240, 14, Gold, .12f);
                hud.Text("NEW BEST", 1475, 241, 21, Gold, 1, true, 1.8f);
            }
            else
            {
                hud.Text(result.Best, 1475, 241, 22, accent, 1);
            }
            float remaining = 1 - Mathf.Clamp01(age / .72f);
            string[] groups = remaining <= 0 ? result.ScoreGroups :
                ResultPrint.FormatScore(Mathf.RoundToInt(Run.Score * (1 - remaining * remaining * remaining))).Split(',');
            DrawScore(groups, x, 322, 112, 576, Paper);

            for (int i = 0; i < 3; ++i)
                hud.Box(909 + 15 * i, 478, 9, 35, i == 0 ? Teal : accent, .37f);
            hud.Text("최대 콤보", 972, 478, 30, Navy, 0);
            hud.Text(result.Combo, 1476, 475, 70, Teal, 1, true);

            // Perforation and thumb cuts separate the three judgement totals.
            for (int i = 0; i < 30; ++i)
                hud.Box(x + (i - 14.5f) * 20, 546, 11, 2, Grey);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = x + side * w / 2;
                hud.Dot(edge, 546, 20, Navy);
                hud.Dot(edge + side * 4, 546, 17, Paper);
                hud.Box(x + side * 102, 626, 2, 68, Fade(Navy, .13f));
            }
            ResultGrade(x - 204, "PERFECT", result.Perfect, Teal);
            ResultGrade(x, "GOOD", result.Good, Gold);
            ResultGrade(x + 204, "MISS", result.Miss, Coral);
        }

        void PaintResult()
        {
            float age = clock - changeTime;
            Color32 accent = remix ? Lilac : Mint;
            effects.DrawRain(stage, Run.Pieces, RecordArt);
            PaintJacket();
            hud.Box(800, 73, 1600, 146, Fade(Paper, .88f));
            PaintBrand();
            Meter(958, 81, 75, 51, Teal, clock, 11);
            hud.Text("연주 완료", 1058, 80, 34, Navy, 0);
            hud.Text("RESULTS", 1224, 82, 18, Grey, 0, true, 1.8f);
            hud.Round(1445, 82, 157, 51, 12, Navy);
            hud.Round(1445, 82, 152, 46, 10, accent);
            hud.Text(remix ? "REMIX" : "NORMAL", 1445, 82, 19, Navy, .5f, true, 1.4f);
            ResultStamp(age);

            hud.Round(426, 790, 704, 96, 18, Fade(Paper, .93f));
            DrawMiniDisc(125, 790, 28, accent);
            hud.Text(sound.TrackTitle, 177, 773, 31, Navy, 0);
            hud.Text(sound.TrackArtist, 179, 810, 21, Grey, 0);
            Meter(345, 790, 247, 49, Teal, clock, 39);
            hud.Text(result.Tempo, 747, 791, 19, Navy, 1, true, 1);

            ResultTicket(age, accent);
            if (MenuButton(Control.Retry, "다시 플레이", true, true)) flow.PlaySong();
            else if (MenuButton(Control.Menu, "메인 메뉴"))
            {
                flow.MainMenu();
                sound.Confirm(.6f);
            }
        }
    }
}
