using UnityEngine;
using static RhythmCut.Ink;

namespace RhythmCut
{
    public sealed partial class UIManager
    {
        struct Stroke
        {
            public Point2 A, B;
            public float Born;
        }
        struct Feedback
        {
            public Judgement Hit;
            public string Timing;
            public float Born;
        }
        readonly Stroke[] trail = new Stroke[384];
        readonly Feedback[] feedback = new Feedback[12];
        int trailHead, trailCount, feedbackHead;

        public void ClearHits()
        {
            trailHead = trailCount = feedbackHead = 0;
            System.Array.Clear(feedback, 0, feedback.Length);
        }
        public void ShowVerdict(Judgement hit)
        {
            feedback[feedbackHead++ % feedback.Length] = new Feedback {
                Hit = hit, Born = anim,
                Timing = hit.Grade == Verdict.Good ? (hit.ErrorSeconds * 1000).ToString("+0;-0;0") + " ms" : null
            };
        }

        public void AddTrail(Point2 a, Point2 b)
        {
            trail[trailHead] = new Stroke { A = a, B = b, Born = anim };
            trailHead = (trailHead + 1) % trail.Length;
            trailCount = Mathf.Min(trailCount + 1, trail.Length);
        }
        void PaintStroke()
        {
            if (!inFrame) return;
            Color32 color = CurrentPage == Page.Playing && Run.Combo >= 8 ? Hex(0xE85C85) : Teal;
            for (int i = trailCount; i > 0; --i)
            {
                Stroke line = trail[(trailHead + trail.Length - i) % trail.Length];
                float life = 1 - (anim - line.Born) / .26f;
                if (life <= 0) continue;
                float width = 1.6f + life * 3.1f;
                stage.Line(line.A, line.B, width, Fade(color, life));
                stage.Dot(line.B.X, line.B.Y, width / 2, Fade(color, life));
            }
            // The supplied cursor has a tip pivot at (110, 51) in its 144 x 128 image.
            hud.Image("cursor", pointer.X - 17.1f, pointer.Y + 5.85f, 64.8f, 57.6f);
        }

        void Shadow(float x, float y, float radius, float fade)
        {
            for (int i = 0; i < 5; ++i)
                stage.Dot(x + 1, y + 8, radius + 3 * i, Fade(Navy, .037f * fade));
        }
        void PaintNote(Note note)
        {
            float remaining = (float)(note.HitBeat - beat);
            float fade = Mathf.Clamp01((2 - remaining) * 12);
            float radius = note.Radius;
            float x = note.Center.X, y = note.Center.Y;
            float size = radius * 512 / 242;
            float diameter = (radius + 3 + Mathf.Max(0, remaining) * radius * .39f) * 512 / 244;
            Shadow(x, y, radius, fade);
            stage.Image(RecordArt[note.Label], x, y, size, size, note.Rotation(beat), fade);
            if (note.Paper)
                stage.Image("cover", note.Target.X, y, radius * 2.09f, radius * 2.09f, Note.PaperTilt, fade);
            // The moving ring continues through the early window. The fixed
            // rim signals availability, and the two meet only on the beat.
            if (remaining > 0) stage.Image("ring", x, y, diameter, diameter, 0, fade);
            if (note.Active(songTime) || note.HasEntry)
            {
                float error = (float)(songTime - note.HitTime);
                float pulse = 1 - Mathf.Clamp01(Mathf.Abs(error) / (float)Performance.PerfectWindow);
                float tail = Mathf.Clamp01(error / (float)Performance.LateWindow);
                stage.Ring(x, y, radius + 5, 9 + pulse * 10, Fade(Mint, .62f + .36f * pulse));
                stage.Ring(x, y, radius + 4, 4 + pulse * 2, Teal);
                if (error >= 0)
                    stage.Ring(x, y, radius + 12, 4, Gold, 1 - tail);
            }
            if (note.Kind == Kind.Direction)
            {
                float angle = Mathf.Atan2(note.Direction.Y, note.Direction.X);
                // The four chevrons stay in stage space while the label spins below.
                stage.Image("guide", x, y, radius * 3.2f, radius * .656f, angle, fade);
            }
        }

        void PaintHit(Feedback fx)
        {
            Judgement hit = fx.Hit;
            Note n = hit.Note;
            float age = anim - fx.Born;
            if (n == null || age >= .58f || (n.Paper && hit.Success && n.Inner.Judged)) return;
            float progress = age / .58f;
            float alpha = Mathf.Clamp01((1 - progress) * 2.6f);
            Point2 c = n.Center;
            if (hit.Success)
            {
                Point2 normal = (n.Exit - n.Entry).Unit.Normal;
                float split = 1 - Mathf.Pow(1 - progress, 3);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    if (n.Paper)
                    {
                        Point2 p = n.Target + new Point2(sign * 283 * split, sign * 62 * split + 135 * progress * progress);
                        stage.Image(sign < 0 ? "tearL" : "tearR", p.X, p.Y, n.Radius * 2.09f, n.Radius * 2.09f,
                                    Note.PaperTilt + sign * progress * .7f, 1 - progress);
                    }
                    else
                    {
                        var delta = normal * (sign * (6 + split * n.Radius * .88f)) + new Point2(0, 152 * progress * progress);
                        stage.Slice(RecordArt[n.Label], c, n.Entry, normal * sign, n.Radius * 256 / 242,
                                    delta, sign * progress * .55f, 1 - progress, n.Phase);
                    }
                }
                stage.Line(n.Entry, n.Exit, 6 * (1 - progress), Fade(Paper, alpha));
                stage.Line(n.Entry, n.Exit, 3 * (1 - progress), Fade(hit.Combo >= 8 ? Hex(0xF26083) : Teal, alpha));
            }
            else
            {
                stage.Image(RecordArt[n.Label], c.X, c.Y + 90 * progress, n.Radius * 2.1f, n.Radius * 2.1f,
                            n.Phase, .54f * (1 - progress));
            }
            PaintVerdict(fx, progress, alpha);
        }

        // Keep the label above the blade trail unless it would hide a playable record.
        StageCanvas VerdictLayer(float x, float y, float width)
        {
            int end = Mathf.Min(Run.First + 8, Run.Notes.Count);
            for (int i = Run.First; i < end; ++i)
            {
                Note next = Run.Notes[i];
                if (!next.Visible(songTime)) continue;
                float pad = next.Radius * (next.Kind == Kind.Direction ? 1.6f : 1.2f);
                if (Mathf.Abs(next.Target.X - x) < width / 2 + pad &&
                    Mathf.Abs(next.Target.Y - y) < 32 + pad) return stage;
            }
            return hud;
        }

        void PaintVerdict(Feedback fx, float progress, float alpha)
        {
            Judgement hit = fx.Hit;
            Note n = hit.Note;
            bool perfect = hit.Grade == Verdict.Perfect;
            bool good = hit.Grade == Verdict.Good;
            Color32 paper = perfect ? Mint : good ? Gold : Coral;
            Color32 ink = good || perfect ? Navy : Paper;
            string title = perfect ? "PERFECT" : good ? "GOOD" : "MISS";
            float w = good ? 206 : perfect ? 165 : 122;
            float x = n.Center.X;
            // Keep the vinyl released by a successful sleeve cut exposed.
            float y = n.Center.Y + 27 - 36 * progress;
            if (n.Paper && hit.Success)
                y = n.Center.Y + (n.Center.Y > 450 ? -1 : 1) * (n.Radius + 109 - 32 * progress);
            float kick = Mathf.Sin(Mathf.Clamp01(progress * 4) * Mathf.PI);
            float h = 43 + 3 * kick;
            StageCanvas stamp = VerdictLayer(x, y, w);
            stamp.Round(x, y, w, h, 10, Fade(Navy, .85f * alpha));
            stamp.Round(x, y, w - 3, h - 3, 9, Fade(paper, alpha));
            Color32 text = Fade(ink, alpha);
            if (good)
            {
                stamp.Text(title, x - 52, y, 20 + kick, text, .5f, true, .6f);
                stamp.Box(x + 2, y, 2, 20, Fade(Navy, .32f * alpha));
                stamp.Text(fx.Timing, x + 50, y, 19, text);
            }
            else
            {
                if (perfect) stamp.Star(x - 61, y, 10 + 2 * kick, text, .15f);
                else
                {
                    stamp.Box(x - 39, y, 3, 17, text, .7854f);
                    stamp.Box(x - 39, y, 3, 17, text, -.7854f);
                }
                stamp.Text(title, x + 12, y, 20 + 2 * kick, text, .5f, true, .8f);
            }
        }

        // Reuse formatted strings between hits.
        int shownScore = -1, shownCombo = -1;
        int shownPerfect = -1, shownGood = -1, shownMiss = -1;
        string[] scoreDigits;
        string comboText, perfectText, goodText, missText;

        static string NumberText(int value, ref int previous, ref string text)
        {
            if (value != previous)
            {
                previous = value;
                text = value.ToString();
            }
            return text;
        }

        void LiveGrade(float x, string label, string value, Color32 ink, float pulse)
        {
            hud.Dot(x, 69, 5 + 2 * pulse, ink);
            hud.Text(label, x + 13, 69, 17, Grey, 0, true, .4f);
            float numberX = x + 25 + hud.Measure(label, 17, true, .4f);
            hud.Text(value, numberX, 68, 25 + 2 * pulse, Navy, 0, true);
        }

        void PaintCombo(float pulse)
        {
            int combo = Run.Combo;
            string digits = NumberText(combo, ref shownCombo, ref comboText);
            const float right = 1481;
            float labelX = right - hud.Measure(digits, 38, true) - 13;
            hud.Text("COMBO", labelX, 80, 18, Navy, 1, true, .9f);
            hud.Text(digits, right, 78 - 2 * pulse, 37 + 4 * pulse, combo == 0 ? Grey : Navy, 1, true);
            for (int i = 0; i < 3; ++i)
            {
                Color32 ink = i == 0 ? Teal : i == 1 ? Coral : Navy;
                hud.Box(right + 19 + i * 10, 78, 5, 20 + 4 * pulse,
                        combo >= (4 << i) ? ink : Fade(Navy, .19f), .35f);
            }
        }

        void PaintLiveHud()
        {
            if (shownScore != Run.Score)
            {
                shownScore = Run.Score;
                scoreDigits = ResultPrint.FormatScore(shownScore).Split(',');
            }
            Feedback last = feedback[(feedbackHead + feedback.Length - 1) % feedback.Length];
            float pulse = last.Hit.Note == null ? 0 : Mathf.Clamp01(1 - (anim - last.Born) / .18f);
            Verdict grade = last.Hit.Grade;

            DrawMiniDisc(83, 78, 22, remix ? Lilac : Mint);
            hud.Text("점수", 118, 79, 18, Grey, 0);
            DrawScore(scoreDigits, 164, 78, 37, 141, Navy, 0);
            PaintCombo(last.Hit.Success ? pulse : 0);

            // Soften only the part of an incoming timing ring under the counters.
            for (int i = 0; i < 4; ++i)
                hud.Round(800, 77, 538 + i * 10, 48 + i * 6, 23 + i * 3, Fade(Paper, .38f));
            LiveGrade(548, "PERFECT", NumberText(Run.Perfects, ref shownPerfect, ref perfectText),
                      Teal, grade == Verdict.Perfect ? pulse : 0);
            LiveGrade(760, "GOOD", NumberText(Run.Goods, ref shownGood, ref goodText),
                      Gold, grade == Verdict.Good ? pulse : 0);
            LiveGrade(932, "MISS", NumberText(Run.Misses, ref shownMiss, ref missText),
                      Coral, !last.Hit.Success ? pulse : 0);

            const float length = 516;
            float played = map.Length > 0 ? Mathf.Clamp01((float)(songTime / map.Length)) : 0;
            float filled = length * played;
            hud.Round(800, 95, length, 4, 2, Fade(Navy, .17f));
            hud.Round(800 - (length - filled) / 2, 95, filled, 4, 2, Teal);
            hud.Dot(800 - length / 2 + filled, 95, 5, Coral);
        }

        void PaintPlayfield()
        {
            effects.PaintStage(stage);
            foreach (Feedback f in feedback) PaintHit(f);
            for (int i = Mathf.Min(Run.Notes.Count - 1, Run.First + 7); i >= Run.First; --i)
            {
                Note note = Run.Notes[i];
                if (note.Visible(songTime)) PaintNote(note);
            }
            if (songTime < 0)
            {
                int count = Mathf.CeilToInt((float)(map.StartBeat - beat));
                if (count > 0 && count <= 4) hud.Text(count.ToString(), 800, 428, 92, Teal);
            }
            PaintLiveHud();
        }
    }
}
