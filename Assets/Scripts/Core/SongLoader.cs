using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace RhythmCut
{
    public sealed partial class AudioManager
    {
        public string TrackTitle { get; private set; } = "Rhythm Cut";
        public string TrackArtist { get; private set; } = "";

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
            StartCoroutine(PrepareTrack(chart, practice, ready));
        }

        IEnumerator PrepareTrack(TextAsset chart, bool practice, Action<Beatmap, bool> ready)
        {
            // Web Audio decodes asynchronously, even when the asset is preloaded.
            var clip = music.clip;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            double timeout = Time.realtimeSinceStartupAsDouble + 45;
            while (clip.loadState != AudioDataLoadState.Loaded || !(clip.length > 0))
            {
                if (clip.loadState == AudioDataLoadState.Failed || Time.realtimeSinceStartupAsDouble >= timeout)
                {
                    Debug.LogError("Audio decoding failed for " + TrackTitle);
                    yield break;
                }
                yield return null;
            }
            map = new Beatmap(chart.text, clip.length);
#if !UNITY_WEBGL || UNITY_EDITOR
            if (!practice)
            {
                map.Shift(BeatAlignment.Measure(map, clip.frequency, clip.channels,
                    (data, start) => clip.GetData(data, start)));
            }
#endif
            Debug.Log($"Track ready: {TrackTitle} / {TrackArtist} ({map.Length:F2}s)");
            ready(map, practice);
        }
    }
}
