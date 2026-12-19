using UnityEngine;

namespace RhythmCut
{
    public enum Page { Menu, Playing, Paused, Results, Help, Options }

    // One session, independent of scene objects and UI lifetimes.
    public sealed class RhythmCutGame
    {
        public Page Page { get; internal set; }
        public bool Remix { get; private set; } = PlayerPrefs.GetInt("difficulty") == 1;
        public int OffsetMilliseconds = Mathf.Clamp(PlayerPrefs.GetInt("offsetMilliseconds", 0), -200, 200);
        public int NormalBest { get; private set; }
        public int RemixBest { get; private set; }
        public int Best => Remix ? RemixBest : NormalBest;
        public bool Practice { get; private set; }
        public Beatmap Map { get; private set; }
        public int Bpm => Map == null ? 135 : Mathf.RoundToInt((float)(60 / Map.FirstInterval));
        string RecordKey(bool alternate) =>
            (Practice ? "practice." : "performance.") + (alternate ? "remix" : "normal");

        public void SelectTrack(Beatmap map, bool practice)
        {
            Map = map;
            Practice = practice;
            NormalBest = PlayerPrefs.GetInt(RecordKey(false));
            RemixBest = PlayerPrefs.GetInt(RecordKey(true));
        }

        public void ToggleMode() => Remix = !Remix;

        public void SaveBest(int score)
        {
            if (score <= Best) return;
            if (Remix) RemixBest = score;
            else NormalBest = score;
            PlayerPrefs.SetInt(RecordKey(Remix), score);
            PlayerPrefs.Save();
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetInt("offsetMilliseconds", OffsetMilliseconds);
            PlayerPrefs.SetInt("difficulty", Remix ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
