using System;
using System.IO;
using UnityEngine;

namespace RhythmCut
{
    public sealed partial class AudioManager
    {
        public string TrackTitle { get; private set; }
        public string TrackArtist { get; private set; }

        public void LoadSong(Action<Beatmap, bool> ready)
        {
            // Load the bundled chart and clip together, including in the browser.
            var chart = Resources.Load<TextAsset>("CueSheet");
            music.clip = Clip("Track");
            if (!chart || !music.clip)
                throw new InvalidDataException("The track or its cue sheet is missing.");

            bool practice = false;
            using (var reader = new StringReader(chart.text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Trim() == "[TimingPoints]") break;
                    if (line.StartsWith("Title:")) TrackTitle = line.Substring(6).Trim();
                    if (line.StartsWith("Artist:")) TrackArtist = line.Substring(7).Trim();
                    if (line.Trim() == "Version:Practice") practice = true;
                }
            }
            map = new Beatmap(chart.text, (double)music.clip.samples / music.clip.frequency);
            if (!practice && music.clip.loadState == AudioDataLoadState.Loaded)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                var clip = music.clip;
                map.Shift(BeatAlignment.Measure(map, clip.frequency, clip.channels,
                    (data, start) => clip.GetData(data, start)));
#endif
            }
            Debug.Log($"Track ready: {TrackTitle} / {TrackArtist} ({map.Length:F2}s)");
            ready(map, practice);
        }
    }
}
