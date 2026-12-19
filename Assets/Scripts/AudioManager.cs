using System;
using UnityEngine;

namespace RhythmCut
{
    [RequireComponent(typeof(AudioSource))]
    public sealed partial class AudioManager : MonoBehaviour
    {
        [SerializeField] AudioSource effectsBus;
        [SerializeField] AudioSource clickBus;
        [SerializeField, Range(0, 1)] float musicLevel = .7f;
        [SerializeField, Range(0, 1)] float hitLevel = .7f;
        [SerializeField, Range(0, .4f)] float clickLevel = .12f;
        AudioSource music;
        AudioClip cut, good, tear, miss, confirm;
        Beatmap map;
        double scheduled, nextClick;
        public float MusicLevel { get => musicLevel; set => musicLevel = Mathf.Clamp01(value); }
        public float HitLevel { get => hitLevel; set => hitLevel = Mathf.Clamp01(value); }
        public float ClickLevel { get => clickLevel; set => clickLevel = Mathf.Clamp(value, 0, .4f); }
        public double Playback => AudioSettings.dspTime - scheduled;
        public float MusicBeat { get; private set; }
        public bool IsPlaying => music.isPlaying;
        public event Action<RhythmPulse> Pulse;
        public RhythmLevels Levels => arrangement.Dynamics.At(MusicBeat);

        public void Initialize()
        {
            #if !UNITY_EDITOR && !UNITY_WEBGL
            var output = AudioSettings.GetConfiguration();
            if (output.dspBufferSize > 256)
            {
                output.dspBufferSize = 256;
                AudioSettings.Reset(output);
            }
            #endif
            musicLevel = Mathf.Clamp01(PlayerPrefs.GetFloat("musicLevel", musicLevel));
            hitLevel = Mathf.Clamp01(PlayerPrefs.GetFloat("hitLevel", hitLevel));
            clickLevel = Mathf.Clamp(PlayerPrefs.GetFloat("clickLevel", clickLevel), 0, .4f);
            music = GetComponent<AudioSource>();
            music.volume = musicLevel;
            effectsBus.volume = hitLevel;
            clickBus.clip = Clip("Tick");
            clickBus.volume = clickLevel;
            cut = Clip("Perfect");
            good = Clip("Good");
            tear = Clip("Tear");
            miss = Clip("Miss");
            confirm = Clip("Confirm");
            PrepareRhythmAudio();
        }
        static AudioClip Clip(string name) { return Resources.Load<AudioClip>("Music/" + name); }


        public void SaveSettings()
        {
            PlayerPrefs.SetFloat("musicLevel", musicLevel);
            PlayerPrefs.SetFloat("hitLevel", hitLevel);
            PlayerPrefs.SetFloat("clickLevel", clickLevel);
        }

        public void ApplyVolumes(bool paused)
        {
            music.volume = paused ? musicLevel : musicLevel * .36f;
            effectsBus.volume = hitLevel;
        }

        public void Preview()
        {
            if (!music.clip) return;
            music.volume = musicLevel * .36f;
            music.loop = true;
            music.time = Mathf.Min(8f, music.clip.length * .15f);
            music.Play();
        }

        public void TogglePreview()
        {
            if (music.isPlaying) music.Pause();
            else music.UnPause();
        }

        public void Confirm(float volume) => effectsBus.PlayOneShot(confirm, volume);
        public void SetPaused(bool paused) => AudioListener.pause = paused;
        void OnDestroy() => AudioListener.pause = false;

        public void StopSound()
        {
            SetPaused(false);
            music.Stop();
            clickBus.Stop();
            effectsBus.Stop();
            StopRhythmAudio();
            MusicBeat = 0;
        }

        public void OnCut(Judgement hit)
        {
            arrangement.Dynamics.Observe(hit.Combo, MusicBeat);
            if (hit.Success) PlayCutSound(hit);
            else effectsBus.PlayOneShot(miss, .29f);
        }

        public void ReadSpectrum(int side, float[] spectrum)
        {
            music.GetSpectrumData(spectrum, Mathf.Min(side, music.clip.channels - 1), FFTWindow.BlackmanHarris);
        }

        public void Begin(Performance run)
        {
            arrangement = new RhythmArrangement(run);
            nextClick = map.StartBeat - 4;
            scheduled = AudioSettings.dspTime + .18 - map.TimeAt(nextClick);
            music.volume = musicLevel;
            music.loop = false;
            music.time = 0f;
            music.PlayScheduled(scheduled);
            Confirm(.6f);
            ScheduleTick();
        }

        public void SyncClock(double playback)
        {
            MusicBeat = (float)map.BeatAt(playback);
            ScheduleTick();
        }

        void ScheduleTick()
        {
            double target = map.TimeAt(nextClick);
            double now = AudioSettings.dspTime - scheduled;
            while (target < now - .02)
                target = map.TimeAt(++nextClick);
            if (target < map.Length && target <= now + .20)
            {
                clickBus.volume = nextClick < map.StartBeat ? Mathf.Min(1f, clickLevel * (.38f / .12f)) : clickLevel * .48f;
                clickBus.PlayScheduled(scheduled + target);
                ++nextClick;
            }
        }
    }
}
