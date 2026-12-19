using UnityEngine;

namespace RhythmCut
{
    public sealed partial class AudioManager
    {
        RhythmArrangement arrangement;
        [SerializeField, Range(0, 1)] float rhythmLevel = .75f;
        AudioClip shaker, hat, snap, clap;
        readonly AudioSource[] strokes = new AudioSource[4];
        int strokeIndex;

        // Each reserved slot can be revoiced until its actual DSP deadline.
        // This keeps a pre-scheduled clap from surviving a missed cut.
        sealed class Voice
        {
            public AudioSource Source;
            public RhythmPulse Pulse;
            public bool Pending;
            public float Gain;
        }
        readonly Voice[] band = new Voice[12];
        int voiceIndex;

        static AudioSource MakeVoice(AudioSource bus)
        {
            AudioSource voice = bus.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0;
            voice.outputAudioMixerGroup = bus.outputAudioMixerGroup;
            return voice;
        }

        void PrepareRhythmAudio()
        {
            shaker = Clip("Shaker");
            hat = Clip("HiHat");
            snap = Clip("Snap");
            clap = Clip("Clap");
            for (int i = 0; i < strokes.Length; ++i) strokes[i] = MakeVoice(effectsBus);
            for (int i = 0; i < band.Length; ++i) band[i] = new Voice { Source = MakeVoice(music) };
        }

        void StopRhythmAudio()
        {
            foreach (AudioSource source in strokes) source.Stop();
            foreach (Voice v in band)
            {
                v.Source.Stop();
                v.Pending = false;
                v.Gain = 0;
            }
            voiceIndex = strokeIndex = 0;
            arrangement = null;
        }

        void PlayCutSound(Judgement hit)
        {
            // Keep the tactile response immediate. Speed sets brightness and
            // friction, while an off-centre contact has less low-end weight.
            AudioSource voice = strokes[strokeIndex++ % strokes.Length];
            float speed = Mathf.SmoothStep(0, 1, (hit.Speed - 7) / 38);
            float centre = hit.Centrality;
            bool paper = hit.Note.Paper;
            bool perfect = hit.Grade == Verdict.Perfect;
            voice.pitch = .91f + .15f * speed + .035f * (1 - centre);
            voice.volume = hitLevel;
            float level = (.73f + .27f * centre) * (.91f + .09f * speed);
            if (paper) voice.PlayOneShot(tear, .61f * level);
            else
            {
                voice.PlayOneShot(perfect ? cut : good, (perfect ? .54f : .47f) * level);
                if (centre > .55f)
                    voice.PlayOneShot(perfect ? good : cut, (centre - .55f) * .25f);
                if (speed < .75f)
                    voice.PlayOneShot(tear, (.75f - speed) * .14f);
            }
        }

        AudioClip Instrument(Part part)
        {
            switch (part)
            {
                case Part.Shaker: return shaker;
                case Part.Hat: return hat;
                case Part.Clap: return clap;
                default: return snap;
            }
        }

        public void UpdateRhythmAudio()
        {
            double now = AudioSettings.dspTime - scheduled;
            while (arrangement.Take(now, .115, out RhythmPulse pulse))
            {
                Voice v = band[voiceIndex++ % band.Length];
                v.Pulse = pulse;
                v.Pending = true;
                v.Gain = 0;
            }
            foreach (Voice v in band)
            {
                if (!v.Pending) continue;
                RhythmPulse pulse = v.Pulse;
                if (pulse.Time <= now)
                {
                    if (v.Gain > 0) Pulse?.Invoke(pulse);
                    v.Pending = false;
                    continue;
                }
                float gain = pulse.Gain(arrangement.Dynamics.At(pulse.Beat));
                if (gain == v.Gain) continue;
                if (gain <= 0 || rhythmLevel == 0 || musicLevel == 0) v.Source.Stop();
                else
                {
                    v.Source.volume = musicLevel * rhythmLevel * gain * 1.33f;
                    if (v.Gain <= 0)
                    {
                        // If the threshold was reached too late, join the
                        // next empty slot. Never replay an attack in arrears.
                        if (pulse.Time < now + .009) continue;
                        v.Source.clip = Instrument(pulse.Part);
                        v.Source.pitch = pulse.Pitch;
                        v.Source.PlayScheduled(scheduled + pulse.Time);
                    }
                }
                v.Gain = gain;
            }
        }
    }
}
