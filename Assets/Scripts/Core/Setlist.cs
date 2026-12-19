using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace RhythmCut
{
    // Song times are seconds relative to PlayScheduled. Beat coordinates stay
    // continuous across tempo changes, including the four negative count-in beats.
    public sealed class Beatmap
    {
        struct Tempo
        {
            public double Time, Beat, Duration;
        }
        readonly List<Tempo> tempos = new List<Tempo>();
        public readonly List<double> Times = new List<double>();
        internal readonly HashSet<int> RemixRests = new HashSet<int>();
        internal readonly List<(int Beat, Point2 Center)> NormalPickups = new List<(int, Point2)>();
        public readonly double Length;

        public Beatmap(string text, double duration)
        {
            Length = duration;
            string section = "";
            using (var reader = new StringReader(text))
            {
                string row;
                while ((row = reader.ReadLine()) != null)
                {
                    row = row.Trim();
                    if (row.StartsWith("[")) { section = row; continue; }
                    if (row.Length == 0 || row.StartsWith("//")) continue;
                    string[] data = row.Split(',');
                    if (section == "[RhythmCut]" && data.Length >= 2 &&
                        int.TryParse(data[1], out int beatNumber) && beatNumber >= 0)
                    {
                        if (data[0] == "RemixRest") RemixRests.Add(beatNumber);
                        if (data[0] == "NormalPickup" && data.Length == 4 &&
                            int.TryParse(data[2], out int x) && x >= 102 && x <= 1498 &&
                            int.TryParse(data[3], out int y) && y >= 102 && y <= 798)
                            NormalPickups.Add((beatNumber, new Point2(x, y)));
                        continue;
                    }
                    double at, ms;
                    if (section == "[TimingPoints]" && data.Length >= 2 &&
                        Number(data[0], out at) && Number(data[1], out ms) &&
                        (data.Length < 7 || data[6] == "1") && ms >= 150 && ms <= 3000)
                    {
                        double time = at / 1000;
                        if (tempos.Count > 0 && time <= tempos[tempos.Count - 1].Time) continue;
                        double beat = tempos.Count == 0 ? 0 : BeatAt(time);
                        tempos.Add(new Tempo { Time = time, Duration = ms / 1000, Beat = beat });
                    }
                    if (section == "[HitObjects]" && data.Length >= 3 && Number(data[2], out at)
                        && at >= 0 && at / 1000 < duration - .65)
                        Times.Add(at / 1000);
                }
            }
            if (tempos.Count == 0 || Times.Count == 0)
                throw new InvalidDataException("The chart needs timing points and playable hit objects.");
            Times.Sort();
        }

        static bool Number(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   && !double.IsNaN(value) && !double.IsInfinity(value);
        }
        public double BeatAt(double time)
        {
            int i = tempos.Count - 1;
            while (i > 0 && tempos[i].Time > time) --i;
            Tempo p = tempos[i];
            return p.Beat + (time - p.Time) / p.Duration;
        }
        public double TimeAt(double beat)
        {
            int i = tempos.Count - 1;
            while (i > 0 && tempos[i].Beat > beat) --i;
            Tempo p = tempos[i];
            return p.Time + (beat - p.Beat) * p.Duration;
        }
        public double StartBeat { get { return Math.Ceiling(BeatAt(-.002)); } }
        public double FirstInterval { get { return tempos[0].Duration; } }

        // Move notes AND tempo changes by the same amount. Do this once, before
        // arranging either difficulty, so that clicks and added notes also align.
        public void Shift(double seconds)
        {
            for (int i = 0; i < tempos.Count; i++)
            {
                Tempo p = tempos[i];
                p.Time += seconds;
                tempos[i] = p;
            }
            for (int i = 0; i < Times.Count; i++) Times[i] += seconds;
        }
    }

    // The supplied recording has crisp attacks on its first eight cues.
    // Check the decoded PCM itself: MP3 padding can vary between decoders.
    public static class BeatAlignment
    {
        public static double Measure(Beatmap map, int rate, int channels, Func<float[], int, bool> read)
        {
            if (map.Times.Count < 8 || rate < 8000 || channels < 1) return 0;
            int step = (int)Math.Round(rate * .002);
            const int radius = 44;
            var pcm = new float[2 * radius * step * channels];
            var energy = new double[2 * radius];
            var offsets = new double[8];
            int count = 0;
            for (int i = 0; i < offsets.Length; i++)
            {
                int start = (int)Math.Round(map.Times[i] * rate) - radius * step;
                if (start < 0 || !read(pcm, start)) return 0;
                Array.Clear(energy, 0, energy.Length);
                for (int j = channels; j < pcm.Length; j++)
                    energy[j / (step * channels)] += Math.Abs(pcm[j] - pcm[j - channels]);
                double best = 0;
                int edge = -1;
                for (int j = 4; j < energy.Length - 2; ++j)
                {
                    double before = energy[j - 4] + energy[j - 3] + energy[j - 2];
                    double after = energy[j] + energy[j + 1] + energy[j + 2];
                    if (after - before <= best || after < before * 1.25) continue;
                    best = after - before;
                    edge = j;
                }
                if (edge >= 0) offsets[count++] = (double)(edge - radius) * step / rate;
            }
            if (count < 5) return 0;
            Array.Sort(offsets, 0, count);
            double median = offsets[count / 2];
            int agreeing = 0;
            for (int i = 0; i < count; ++i)
                if (Math.Abs(offsets[i] - median) <= .010) agreeing++;
            return agreeing >= 5 && Math.Abs(median) <= .075 ? median : 0;
        }
    }

    public enum Kind { Plain, Direction, Sleeve, Inside }

    public sealed class Note
    {
        public const float PaperTilt = -.122173f;
        public Kind Kind;
        public int Index, Label;
        public double HitTime, HitBeat, AppearsAt, EnteredAt;
        public float Radius, Phase;
        public Point2 Center, Direction, Entry, Exit;
        public bool HasEntry, Judged, Unlocked;
        internal bool StartedInside, MovedFromRest;
        internal float NearestSquared;
        internal double NearestTime, LastMotion;
        public double OpensAt { get { return Math.Max(AppearsAt, HitTime - Performance.EarlyWindow); } }
        public double ClosesAt { get { return HitTime + Performance.LateWindow; } }
        public Note Inner;
        public bool Paper { get { return Kind == Kind.Sleeve; } }
        public Point2 Target { get { return Paper ? Center - new Point2(Radius * .32f, 0) : Center; } }
        public bool Visible(double time) { return Unlocked && !Judged && time >= AppearsAt; }
        public bool Active(double time)
        {
            return Visible(time) && time >= OpensAt - 1e-7 && time <= ClosesAt + 1e-7;
        }
        public bool CanCross(double from, double to)
        {
            if (!Visible(to)) return false;
            // Test the interval too: one fast sample may straddle the end of the window.
            return HasEntry || (from <= ClosesAt + 1e-7 && to >= OpensAt - 1e-7);
        }
        public bool Contains(Point2 point)
        {
            Point2 p = point - Target;
            if (!Paper) return Point2.Dot(p, p) < Radius * Radius;
            p = p.Rotate(-PaperTilt);
            return Math.Abs(p.X) < Radius && Math.Abs(p.Y) < Radius;
        }
        public float Rotation(double beat)
        {
            // Angular speed rises and eases away around each beat.
            return Index * 1.71f + (float)(beat * .44 + .052 * Math.Sin(beat * 2 * Math.PI));
        }
    }

    public static class Setlist
    {
        static readonly Point2[] Locations = {
            new Point2(378, 435), new Point2(1030, 583), new Point2(790, 285), new Point2(1284, 320),
            new Point2(645, 621), new Point2(316, 324), new Point2(841, 304), new Point2(1290, 605),
            new Point2(670, 626), new Point2(1075, 310), new Point2(374, 370), new Point2(870, 620),
            new Point2(1312, 347), new Point2(365, 600), new Point2(794, 345), new Point2(1305, 318)
        };
        static readonly int[] Directions = { 0, -1, 1, -2, -3, 4, 2, 3 };

        public static List<Note> Arrange(Beatmap map, bool remix = false)
        {
            var notes = new List<Note>();
            int index = 0, arrow = 0;
            double previous = -100;
            var times = new List<double>(map.Times);
            if (remix)
            {
                for (int i = 1; i < map.Times.Count; ++i)
                {
                    double start = map.BeatAt(map.Times[i-1]);
                    double gap = map.BeatAt(map.Times[i]) - start;
                    if (gap < 1.95 || gap > 4.05) continue;
                    double extra = start + 1;
                    int nearest = (int)Math.Round(extra);
                    // The authored millisecond timestamps can be a fraction of a beat off-grid.
                    if (Math.Abs(extra - nearest) < .01 && map.RemixRests.Contains(nearest)) continue;
                    times.Add(map.TimeAt(extra));
                }
                times.Sort();
            }
            foreach (double time in times)
            {
                double beat = map.BeatAt(time);
                // Simultaneous and tightly packed chart notes share a single gesture.
                if (beat - previous < .89) continue;
                bool paper = (index == 14 || (index > 14 && (index - 14) % 13 == 0)) &&
                             map.TimeAt(beat + 1) < map.Length - .65;
                bool directed = !paper && index >= 3 && (index % 8 == 1 || index % 8 == 2 || index % 8 == 5 || (remix && index % 4 == 3));
                int label = (index * 3 + index / 4) % 4;
                if (index % 8 == 1) label = 0;
                if (index % 8 == 2) label = 2;
                var note = new Note {
                    Index = index, Kind = paper ? Kind.Sleeve : directed ? Kind.Direction : Kind.Plain,
                    Label = label, Unlocked = true,
                    Center = Locations[index % Locations.Length],
                    HitTime = time, HitBeat = beat, AppearsAt = map.TimeAt(beat - 2),
                    Radius = paper ? 135 : directed && index % 8 == 1 ? 132 : 102
                };
                if (directed)
                    note.Direction = Point2.Polar(Directions[arrow++ % Directions.Length] * (float)Math.PI / 4);
                notes.Add(note);
                previous = beat;
                if (paper)
                {
                    note.Inner = new Note {
                        Index = index, Kind = Kind.Inside, Label = label, Center = note.Center, Radius = note.Radius,
                        HitBeat = beat + 1, HitTime = map.TimeAt(beat + 1), AppearsAt = note.AppearsAt
                    };
                    notes.Add(note.Inner);
                    previous = beat + 1;
                }
                ++index;
            }
            // Insert only into an open two-beat gap, after the layout is final.
            // This keeps all later directions, sleeves and inside records in place.
            if (!remix)
            {
                int pickupIndex = index;
                foreach (var pickup in map.NormalPickups)
                {
                    int next = notes.FindIndex(n => n.HitBeat >= pickup.Beat);
                    if (next < 1 || Math.Abs(notes[next - 1].HitBeat - (pickup.Beat - 1)) > .01 ||
                        Math.Abs(notes[next].HitBeat - (pickup.Beat + 1)) > .01) continue;
                    notes.Insert(next, new Note {
                        Index = pickupIndex++, Kind = Kind.Plain, Center = pickup.Center, Radius = 102,
                        Label = (notes[next - 1].Label + 1) % 4, Unlocked = true,
                        HitBeat = pickup.Beat, HitTime = map.TimeAt(pickup.Beat),
                        AppearsAt = map.TimeAt(pickup.Beat - 2)
                    });
                }
            }
            return notes;
        }
    }
}
