using System;
using System.Collections.Generic;

namespace RhythmCut
{
    // Gameplay decides how much of the arrangement is audible. Its clock
    // always stays on the decoded song, independently of judgement offsets.
    public struct RhythmLevels
    {
        public float Shaker, Hat, Backbeat, Full;
    }

    public sealed class RhythmDynamics
    {
        double sustainedFrom = double.PositiveInfinity;
        double tailStart = double.NegativeInfinity;
        float tailHat, tailShaker;
        int combo;

        public RhythmLevels At(double beat)
        {
            float tail = (float)Math.Max(0, Math.Min(1, 1 - (beat - tailStart) / 4));
            return new RhythmLevels {
                Shaker = combo >= 4 ? 1 : tail * tailShaker,
                Hat = combo >= 8 ? 1 : tail * tailHat,
                Backbeat = combo >= 16 ? 1 : 0,
                Full = beat >= sustainedFrom + 4 ? 1 : 0
            };
        }

        public void Observe(int newCombo, double beat)
        {
            if (newCombo == 0)
            {
                RhythmLevels before = At(beat);
                // A second consecutive miss clears the tail. Score and
                // streak are owned only by Performance, never by the mix.
                tailShaker = combo == 0 ? 0 : before.Shaker;
                tailHat = combo == 0 ? 0 : before.Hat;
                tailStart = beat;
            }
            else if (newCombo == 1 && beat < tailStart + 4)
            {
                // Restore some presence for the next bar after a quick save.
                tailShaker *= .9f;
                tailHat *= .8f;
                tailStart = beat;
            }
            if (newCombo >= 16 && combo < 16) sustainedFrom = beat;
            if (newCombo < 16) sustainedFrom = double.PositiveInfinity;
            combo = newCombo;
        }
    }

    public enum Part { Shaker, Hat, Snap, Clap, Fill }

    public struct RhythmPulse
    {
        public double Beat, Time;
        public Part Part;
        public float Level, Pitch;
        public bool Cue;

        public float Gain(RhythmLevels mix)
        {
            // Keep the saved backing slider intact. Short snaps need more
            // lift than the longer clap, especially underneath a shaker cue.
            switch (Part)
            {
                case Part.Shaker: return Level * mix.Shaker * 1.16f;
                case Part.Hat: return Level * mix.Hat * 1.25f;
                case Part.Snap: return Level * mix.Backbeat * 1.40f;
                case Part.Clap: return Level * mix.Backbeat * 1.22f;
                case Part.Fill: return Level * mix.Full * 1.40f;
                default: return 0;
            }
        }
    }

    // Build once per run, from the final NORMAL/REMIX notes including
    // inner records. No rounding of offbeat cuts to the nearest whole beat.
    public sealed class RhythmArrangement
    {
        public readonly RhythmDynamics Dynamics = new RhythmDynamics();
        public readonly List<RhythmPulse> Pulses = new List<RhythmPulse>();
        int next;

        public RhythmArrangement(Performance run)
        {
            var map = run.Map;
            var notes = run.Notes;
            int i = 0;
            for (int step = 0; step * .25 < map.BeatAt(map.Length); ++step)
            {
                double beat = step * .25;
                double time = map.TimeAt(beat);
                while (i < notes.Count && notes[i].HitBeat <= beat + .01) ++i;
                if (i == notes.Count) break;
                if (i == 0 || time < 0) continue;
                Note previous = notes[i - 1], target = notes[i];
                double ahead = target.HitBeat - beat;
                double gap = target.HitBeat - previous.HitBeat;
                // The player owns the attack on every target. Leave space
                // on either side, also for charts with non-grid timings.
                if (time - previous.HitTime < .145 || target.HitTime - time < .145) continue;
                bool slow = map.TimeAt(beat + .25) - time >= .18;
                int slot = step % 16;
                bool cue = Math.Abs(ahead - 1) < .015 || Math.Abs(ahead - 2) < .015;
                bool rest = gap > 5;
                if (rest && !cue) continue;
                if (cue)
                {
                    // Two matching pickups, then the cut completes the figure.
                    Add(Part.Shaker, beat, time, ahead > 1.5 ? .145f : .19f,
                        ahead > 1.5 ? .93f : 1.04f, true);
                    if (rest) continue;
                }
                else if (slot == 2 || slot == 10)
                    Add(Part.Shaker, beat, time, slow ? .065f : .088f, slot == 2 ? .90f : 1f);

                if (slow)
                {
                    // The half-time outro has room for a low, sparse response.
                    if (slot == 6 || slot == 14) Add(Part.Hat, beat, time, .105f, .78f);
                    if (slot == 8 || (slot == 10 && ahead > .6))
                        Add(Part.Snap, beat, time, .14f, .84f);
                    if (step % 64 == 60) Add(Part.Fill, beat, time, .11f, .82f);
                    continue;
                }
                if (slot % 4 == 2)
                    Add(Part.Hat, beat, time, cue ? .095f : slot == 6 || slot == 14 ? .17f : .12f,
                        slot < 8 ? .97f : 1.025f);
                // Leave beats 2 and 4 to the player when charted. In a dense
                // bar use a light syncopated snap just before the occupied 4.
                if (slot == 4) Add(Part.Snap, beat, time, cue ? .105f : .16f, .99f);
                if (slot == 12) Add(Part.Clap, beat, time, cue ? .10f : .145f, .96f);
                if (slot == 10 && Math.Abs(ahead - .5) < .015)
                    Add(Part.Snap, beat, time, .115f, 1.025f);
                // When the cut takes beat four, answer on the next offbeat
                // every other bar. Leave pickup cues and the slow outro alone.
                if (step % 32 == 30 && !cue && Math.Abs(beat - previous.HitBeat - .5) < .015)
                    Add(Part.Fill, beat, time, .105f, .96f);
                // A quiet sixteenth pickup every four bars when the chart permits.
                if (step % 64 == 61 || step % 64 == 63)
                    Add(Part.Fill, beat, time, slot == 13 ? .11f : .155f, slot == 13 ? .85f : 1.08f);
            }
        }

        void Add(Part part, double beat, double time, float gain, float pitch, bool cue = false)
        {
            Pulses.Add(new RhythmPulse { Part = part, Beat = beat, Time = time,
                                         Level = gain, Pitch = pitch, Cue = cue });
        }

        // Don't fire a cluster of stale notes after a slow frame. The
        // caller supplies uncalibrated playback seconds, including count-in.
        public bool Take(double now, double lookAhead, out RhythmPulse pulse)
        {
            while (next < Pulses.Count && Pulses[next].Time < now + .010) ++next;
            if (next < Pulses.Count && Pulses[next].Time <= now + lookAhead)
            {
                pulse = Pulses[next++];
                return true;
            }
            pulse = default;
            return false;
        }
    }
}
