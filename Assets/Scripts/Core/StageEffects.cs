using UnityEngine;
using static RhythmCut.Ink;

namespace RhythmCut
{
    public sealed partial class EffectManager
    {
        // The backing and stage run on song time. The wave and the tall
        // equalizer response remain exclusive to a successful gesture.
        float musicBeat, beatPulse, shakerLayer, hatLayer, clapLayer, fullLayer, bass, rotation;
        float cueBeat, accentBeat, waveStart, equalizerCut;
        bool ShowEqualizer { get { return musicBeat >= 0; } }
        int lastHalfBeat;
        const int BandCount = 12;
        static readonly float[] BandEdges = { 28, 65, 105, 160, 250, 400, 650, 1050, 1750, 2800, 4500, 7400, 14500 };
        readonly float[] spectrum = new float[1024];
        readonly float[] bands = new float[BandCount * 2];

        void ResetStage()
        {
            musicBeat = beatPulse = hatLayer = clapLayer = fullLayer = bass = rotation = 0;
            shakerLayer = 0;
            waveStart = equalizerCut = cueBeat = accentBeat = float.NegativeInfinity;
            lastHalfBeat = int.MinValue;
            System.Array.Clear(bands, 0, bands.Length);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        byte[] webBands;
        void SampleBands(float dt)
        {
            if (webBands == null) webBands = Resources.Load<TextAsset>("WebBands").bytes;
            int step = BandCount * 2;
            int frame = Mathf.Clamp((int)(sound.Playback * 30), 0, webBands.Length / step - 1);
            for (int i = 0; i < step; i++)
            {
                float level = sound.MusicLevel > 0 ? webBands[frame * step + i] / 255f : 0;
                float rate = level > bands[i] ? 48 : 10;
                bands[i] = Mathf.Lerp(bands[i], level, 1 - Mathf.Exp(-rate * dt));
            }
            bass = .5f * (Mathf.Max(bands[0], bands[1]) + Mathf.Max(bands[BandCount], bands[BandCount + 1]));
        }
#else
        void SampleBands(float dt)
        {
            float binsPerHz = 2f * spectrum.Length / AudioSettings.outputSampleRate;
            for (int side = 0; side < 2; ++side)
            {
                sound.ReadSpectrum(side, spectrum);
                for (int band = 0; band < BandCount; ++band)
                {
                    int start = Mathf.Clamp(Mathf.RoundToInt(BandEdges[band] * binsPerHz), 1, spectrum.Length - 1);
                    int end = Mathf.Clamp(Mathf.RoundToInt(BandEdges[band + 1] * binsPerHz), start + 1, spectrum.Length);
                    float peak = 0;
                    for (int bin = start; bin < end; ++bin) peak = Mathf.Max(peak, spectrum[bin]);
                    // A logarithmic scale keeps the higher, quieter bands readable.
                    float db = 20 * Mathf.Log10(Mathf.Max(peak, .000001f));
                    float level = Mathf.Clamp01((db + 78 + band * 1.65f) / 65);
                    int slot = side * BandCount + band;
                    float rate = level > bands[slot] ? 48 : 10;
                    bands[slot] = Mathf.Lerp(bands[slot], level, 1 - Mathf.Exp(-rate * dt));
                }
            }
            bass = .5f * (Mathf.Max(bands[0], bands[1]) + Mathf.Max(bands[BandCount], bands[BandCount + 1]));
        }

#endif
        public void StagePulse(RhythmPulse pulse)
        {
            if (!Enabled) return;
            if (pulse.Cue) cueBeat = (float)pulse.Beat;
            if (pulse.Part == Part.Hat || pulse.Part == Part.Shaker) return;
            accentBeat = (float)pulse.Beat;
            if (pulse.Part == Part.Fill)
                effects.RhythmBurst(true, true);
        }

        public void UpdateStage()
        {
            if (!Enabled) return;
            float dt = Time.deltaTime;
            int halfBeat = Mathf.FloorToInt(musicBeat * 2);
            bool newStep = halfBeat != lastHalfBeat;
            lastHalfBeat = halfBeat;
            beatPulse = Mathf.Exp(-6 * Mathf.Repeat(musicBeat, 1));
            RhythmLevels mix = sound.Levels;
            bool claps = mix.Backbeat > 0;
            bool full = mix.Full > 0;
            shakerLayer = Mathf.MoveTowards(shakerLayer, mix.Shaker, dt / .18f);
            hatLayer = Mathf.MoveTowards(hatLayer, mix.Hat, dt / .16f);
            clapLayer = Mathf.MoveTowards(clapLayer, claps ? 1 : 0, dt / (claps ? .16f : .4f));
            fullLayer = Mathf.MoveTowards(fullLayer, full ? 1 : 0, dt / (full ? .32f : .4f));

            if (ShowEqualizer || hatLayer > 0 || clapLayer > 0)
                SampleBands(dt);
            if (clapLayer > 0)
                rotation += dt * (.1f + .13f * fullLayer + .065f * bass);
            if (claps && newStep && musicBeat >= 0)
                effects.RhythmBurst(halfBeat % 4 == 2, full);
        }

        public void PaintStage(StageCanvas target)
        {
            stage = target;
            if (!Enabled) return;
            if (shakerLayer > 0)
            {
                float cue = Mathf.Exp(-7 * Mathf.Max(0, musicBeat - cueBeat));
                stage.Box(800, 450, 1600, 900, Fade(Gold, (.035f + .055f * cue) * shakerLayer));
            }
            if (fullLayer > 0) PaintBackdrop();
            if (clapLayer > 0) PaintGroove();
            if (hatLayer > 0) PaintFrame();
            if (ShowEqualizer) PaintEqualizer();
            if (clapLayer > 0) effects.DrawRhythm(stage, clapLayer);
        }

        void PaintFrame()
        {
            float pulse = beatPulse * (.65f + .35f * bass);
            float accent = Mathf.Exp(-8 * Mathf.Max(0, musicBeat - accentBeat));
            float width = 4 + 7 * pulse + (2 + 4 * accent) * clapLayer;
            float bloom = width + 12 + 19 * pulse * bass;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Color32 color = sign < 0 ? Teal : Coral;
                float x = 800 + sign * 800;
                float y = 450 + sign * 450;
                stage.Box(x, 450, bloom * 2, 900, Fade(color, .08f * hatLayer));
                stage.Box(800, y, 1600, bloom * 2, Fade(color, .08f * hatLayer));
                stage.Box(x, 450, width * 2, 900, Fade(color, .9f * hatLayer));
                stage.Box(800, y, 1600, width * 2, Fade(color, .9f * hatLayer));
                if (clapLayer > 0)
                {
                    float inset = width + 6;
                    Color32 inner = Fade(Gold, .55f * clapLayer);
                    stage.Box(x - sign * inset, 450, 3, 900 - inset * 2, inner);
                    stage.Box(800, y - sign * inset, 1600 - inset * 2, 3, inner);
                }
            }
            int active = Mathf.FloorToInt(Mathf.Repeat(musicBeat, 4));
            for (int i = 0; i < 4; ++i)
            {
                float x = 743 + 38 * i;
                if (active == i) stage.Star(x, 30, 12 + pulse * 6, Fade(Coral, hatLayer), .12f);
                else stage.Dot(x, 30, 4.5f, Fade(Teal, hatLayer * .55f));
            }
        }

        void PaintEqualizer()
        {
            // A cut overrides the beat envelope, even on an offbeat. Extra
            // combo layers fill gaps across the same stereo frequency range.
            float cutPulse = Mathf.SmoothStep(1, 0, (musicBeat - equalizerCut) / .8f);
            float cue = Mathf.Exp(-7 * Mathf.Max(0, musicBeat - cueBeat));
            float height = Mathf.Lerp(7 + 8 * Mathf.Max(beatPulse, cue * .8f), 27, cutPulse);
            for (int channel = 0; channel < 2; channel++)
            {
                for (int i = 0; i < BandCount; ++i)
                {
                    float alpha = 1;
                    if (i % 4 == 1) alpha = hatLayer;
                    if (i % 4 == 3) alpha = clapLayer;
                    if (alpha <= 0) continue;
                    float level = bands[channel * BandCount + i];
                    float x = 32 + i * 9;
                    if (channel == 1) x = 1600 - x;
                    Color32 color = i < 4 ? Teal : i < 8 ? Coral : Hex(0x8660C3);
                    int steps = Mathf.RoundToInt(height * (.25f + .75f * level));
                    for (int j = 0; j < steps; ++j)
                    {
                        float opacity = (.44f + .51f * j / steps) * alpha;
                        stage.Box(x, 604 - j * 11, 6.5f, 8, Fade(color, opacity));
                    }
                    stage.Box(x, 601 - steps * 11, 6.5f, 5, Fade(color, alpha));
                }
            }
        }

        void PaintGroove()
        {
            const float x = 800, y = 450;
            stage.Image("Mint", x, y, 1114, 1114, rotation, .047f * clapLayer);
            for (int i = 0; i < 10; ++i)
            {
                float r = 192 + i * 35;
                float opacity = clapLayer * (i % 3 == 0 ? .12f : .067f);
                stage.Ring(x, y, r, 1.8f, Fade(Teal, opacity));
                if (fullLayer > 0) stage.Ring(x, y, r + 9, 1.5f, Fade(Teal, .075f * fullLayer));
                float start = rotation + .026f * i;
                stage.Ring(x, y, r, 4, Fade(Teal, opacity * 1.27f), .086f, start);
                stage.Ring(x, y, r, 4, Fade(Teal, opacity * 1.27f), .086f, start + Mathf.PI);
            }
            float travel = (musicBeat - waveStart) / 1.35f;
            if (travel < 0 || travel > 1) return;
            float radius = 170 + 626 * travel;
            float alpha = (1 - travel) * clapLayer;
            stage.Ring(x, y, radius, 27, Fade(Mint, .27f * alpha));
            stage.Ring(x, y, radius + 14, 3, Fade(Teal, .34f * alpha));
        }

        void PaintBackdrop()
        {
            float swing = Mathf.Sin(musicBeat * Mathf.PI / 2);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 800 + side * (756 + 28 * swing);
                float y = side == -1 ? 968 : -68;
                Color32 fill = side == -1 ? Mint : Accents[0];
                float r = 316 + 23 * beatPulse;
                stage.Dot(x, y, r, Fade(fill, .53f * fullLayer));
                stage.Ring(x, y, r + 19, 8, Fade(fill, .65f * fullLayer));
                stage.Ring(x, y, r + 34, 3, Fade(fill, .65f * fullLayer));
                // Small offset-print accents stay outside the playable lanes.
                float starX = 800 + side * (439 + swing * 8);
                float starY = 450 + side * 376;
                Color32 ink = side < 0 ? Teal : Coral;
                stage.Star(starX, starY, 23 + 7 * beatPulse, Fade(ink, .74f * fullLayer), swing * .2f);
                stage.Star(starX + side * 35, starY - side * 18, 10, Fade(Gold, fullLayer));
                for (int row = 0; row < 5; ++row)
                    for (int col = 0; col < 6 - row; ++col)
                        stage.Dot(800 + side * (392 - 19 * col), 450 + side * (393 - 16 * row),
                                  3.75f - row * .52f, Fade(ink, .34f * fullLayer));
            }
        }
    }
}
