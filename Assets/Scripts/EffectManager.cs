using System.Collections.Generic;
using UnityEngine;

namespace RhythmCut
{
    [RequireComponent(typeof(CutEffects))]
    public sealed partial class EffectManager : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float particleAmount = 1;
        const string StageKey = "stageEffects";
        AudioManager sound;
        CutEffects effects;
        StageCanvas stage;
        public bool Enabled { get; private set; }
        public void Initialize(AudioManager audio)
        {
            sound = audio;
            effects = GetComponent<CutEffects>();
            Enabled = PlayerPrefs.GetInt(StageKey, 1) != 0;
        }

        public void SaveSettings() => PlayerPrefs.SetInt(StageKey, Enabled ? 1 : 0);

        public void SetStageEffects(bool enabled)
        {
            if (Enabled == enabled) return;
            Enabled = enabled;
            ResetAll();
        }

        public void ResetAll()
        {
            effects.ResetBursts();
            ResetStage();
        }

        public void SetBeat(float beat) => musicBeat = beat;
        public void Rain(List<Note> pieces) => effects.Rain(pieces);
        public void DrawRain(StageCanvas target, List<Note> pieces, string[] art) =>
            effects.DrawRain(target, pieces, art);

        public void OnCut(Judgement hit)
        {
            if (!hit.Success || !Enabled) return;
            equalizerCut = musicBeat;
            if (hit.Combo >= 16)
            {
                waveStart = musicBeat;
                effects.RhythmBurst(true, fullLayer > .5f);
            }
            effects.Burst(hit, particleAmount);
        }
    }
}
