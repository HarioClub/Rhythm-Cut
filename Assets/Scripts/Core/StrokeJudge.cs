using System;
using System.Collections.Generic;

namespace RhythmCut
{
    public enum Verdict { Perfect, Good, WrongWay, Miss }

    public struct Judgement
    {
        public Note Note;
        public Verdict Grade;
        public int Combo;
        public double ErrorSeconds;
        // Speed in radii per second and proximity to the centre (0..1).
        public float Speed, Centrality;
        public bool Success { get { return Grade == Verdict.Perfect || Grade == Verdict.Good; } }
    }

    public sealed class Performance
    {
        public const double EarlyWindow = .200;
        public const double LateWindow = .220;
        public const double PerfectWindow = .080;
        const double MaxCrossingTime = .340;
        const double IdleLimit = .100;
        const double ExitGrace = .080;
        const double Epsilon = 1e-7;
        public readonly Beatmap Map;
        public readonly List<Note> Notes;
        public readonly List<Note> Pieces = new List<Note>();
        public int Combo, MaxCombo, Perfects, Goods, Misses;
        public int Score { get { return Perfects * 100 + Goods * 60; } }
        public int First { get; private set; }
        public Action<Judgement> Judged;
        public Func<Note, bool> Candidate;
        Point2 last;
        double lastTime;
        bool tracking;

        public Performance(Beatmap map, bool remix = false)
        {
            Map = map;
            Notes = Setlist.Arrange(map, remix);
        }

        public void BreakStroke()
        {
            tracking = false;
            for (int i = First; i < Notes.Count && Notes[i].AppearsAt <= lastTime; ++i)
                Notes[i].HasEntry = false;
        }

        public void Tick(double time, Point2 pointer, bool cutting)
        {
            if (tracking && (!cutting || time < lastTime || time - lastTime > .25)) BreakStroke();
            bool moving = tracking && cutting && (pointer - last).Length > .001f;
            for (int i = First; i < Notes.Count; ++i)
            {
                Note note = Notes[i];
                if (note.AppearsAt > time) break;
                if (!note.Visible(time)) continue;
                if (note.HasEntry && lastTime - note.LastMotion > IdleLimit)
                    note.HasEntry = false;
                // Physics2D may omit linecasts starting inside a collider.
                if (moving && note.CanCross(lastTime, time) &&
                    (note.HasEntry || note.Contains(last) || Candidate == null || Candidate(note)))
                    Sweep(note, time, pointer);
                if (note.Judged) continue;
                if (note.HasEntry && (time - note.EnteredAt > MaxCrossingTime ||
                                     time - note.LastMotion > IdleLimit)) note.HasEntry = false;
                if (time > note.ClosesAt + Epsilon && (!note.HasEntry ||
                    time > note.ClosesAt + ExitGrace + Epsilon)) Finish(note, Verdict.Miss, time);
            }
            while (First < Notes.Count && Notes[First].Judged) ++First;
            last = pointer;
            lastTime = time;
            tracking = cutting;
        }

        void Sweep(Note note, double now, Point2 end)
        {
            float tIn, tOut;
            bool crosses = note.Paper
                ? CutGeometry.Square(last, end, note.Target, note.Radius, Note.PaperTilt, out tIn, out tOut)
                : CutGeometry.Crossings(last, end, note.Center, note.Radius, out tIn, out tOut);
            if (!crosses) return;
            Point2 movement = end - last;
            double dt = now - lastTime;
            float begin = Math.Max(0f, tIn), endT = Math.Min(1f, tOut);
            // A player may turn around before ever leaving the record.
            // Re-arm at the turn, so neither direction nor timing inherits
            // the positioning pass. Require real reverse travel, not jitter.
            if (note.Kind == Kind.Direction && note.HasEntry &&
                Point2.Dot(note.Entry - last, note.Direction) > note.Radius * .12f &&
                Point2.Dot(movement.Unit, note.Direction) >= .7071066f)
                note.HasEntry = false;
            if (!note.HasEntry)
            {
                // Only count actual movement after activation. Never award a
                // cut just for hovering, or extrapolate the player's effort.
                if (lastTime < note.OpensAt && dt > 0)
                    begin = Math.Max(begin, (float)((note.OpensAt - lastTime) / dt));
                if (begin > endT || !note.Active(lastTime + dt * begin)) return;
                note.StartedInside = tIn < begin - 1e-5f;
                note.MovedFromRest = !note.StartedInside;
                note.EnteredAt = lastTime + dt * begin;
                note.Entry = last + movement * begin;
                note.NearestSquared = float.PositiveInfinity;
                note.HasEntry = true;
            }
            // Ignore a few pixels of hand tremor while waiting inside. Keep
            // the original position as the anchor so even a slow drag counts.
            if (!note.MovedFromRest)
            {
                if ((end - note.Entry).Length < note.Radius * .045f)
                {
                    if (tOut <= 1 || now > note.ClosesAt) note.HasEntry = false;
                    note.LastMotion = now;
                    return;
                }
                note.EnteredAt = lastTime + dt * begin;
                note.MovedFromRest = true;
            }
            // Time the part of the actual polyline closest to the target, not
            // the rim. Interpolate each input segment, even within one frame.
            float u = Point2.Dot(note.Target - last, movement) / Point2.Dot(movement, movement);
            u = Math.Max(begin, Math.Min(endT, u));
            Point2 away = last + movement * u - note.Target;
            float distance = Point2.Dot(away, away);
            if (distance < note.NearestSquared)
            {
                note.NearestSquared = distance;
                note.NearestTime = lastTime + dt * u;
            }
            note.LastMotion = now;
            if (tOut < 0 || tOut > 1) return;
            note.HasEntry = false;
            double exited = lastTime + dt * tOut;
            if (exited - note.EnteredAt > MaxCrossingTime + Epsilon ||
                exited > note.ClosesAt + ExitGrace + Epsilon || !note.Active(note.NearestTime)) return;
            note.Exit = last + movement * tOut;
            Point2 chord = note.Exit - note.Entry;
            if (chord.Length < note.Radius * (note.StartedInside ? .18f : .48f)) return;
            // Crossing against the chevrons is positioning. Leave the note
            // unjudged until a valid return stroke or its usual deadline.
            if (note.Kind == Kind.Direction && Point2.Dot(chord.Unit, note.Direction) < .7071066f)
                return;
            if (note.StartedInside)
            {
                // Extend the graphic back to the rim only after measuring
                // real travel. This also rejects shallow tangents.
                float a, b;
                bool valid = note.Paper
                    ? CutGeometry.Square(note.Entry, note.Exit, note.Target, note.Radius, Note.PaperTilt, out a, out b)
                    : CutGeometry.Crossings(note.Entry, note.Exit, note.Target, note.Radius, out a, out b);
                if (!valid || (b - a) * chord.Length < note.Radius * .48f) return;
                note.Entry += chord * a;
            }
            // The graphic may extend to the opposite rim. Only measured
            // movement contributes to the sound, even on a one-sample cut.
            float speed = (float)(chord.Length / note.Radius / Math.Max(.001, exited - note.EnteredAt));
            Finish(note, Math.Abs(note.NearestTime - note.HitTime) <= PerfectWindow + Epsilon
                   ? Verdict.Perfect : Verdict.Good, exited, speed);
        }

        void Finish(Note note, Verdict grade, double time, float speed = 0)
        {
            note.Judged = true;
            note.HasEntry = false;
            note.Phase = note.Rotation(Map.BeatAt(time));
            if (grade == Verdict.Perfect || grade == Verdict.Good)
            {
                if (grade == Verdict.Perfect) ++Perfects;
                else ++Goods;
                MaxCombo = Math.Max(MaxCombo, ++Combo);
                if (note.Paper)
                {
                    // The same sweep that tore the sleeve cannot also hit the inner vinyl.
                    note.Inner.AppearsAt = Math.Max(time, note.LastMotion) + .000001;
                    note.Inner.Unlocked = true;
                }
                else Pieces.Add(note);
            }
            else
            {
                Combo = 0;
                ++Misses;
                if (note.Paper) note.Inner.Judged = true;
            }
            if (Judged != null) Judged(new Judgement {
                Note = note, Grade = grade, Combo = Combo,
                Speed = speed, Centrality = grade == Verdict.Miss ? 0 :
                    Math.Max(0, 1 - (float)Math.Sqrt(note.NearestSquared) / note.Radius),
                ErrorSeconds = grade == Verdict.Miss ? time - note.HitTime : note.NearestTime - note.HitTime
            });
        }
    }
}
