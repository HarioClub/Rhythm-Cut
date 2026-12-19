using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RhythmCut.EditorTools
{
    public static class WebBuilder
    {
        const string Scene = "Assets/Scenes/RhythmCut.unity";
        const string BandPath = "Assets/Resources/WebBands.bytes";

        [MenuItem("Rhythm Cut/Build Web")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException("Install Web Build Support in Unity Hub.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                Debug.Log("Switching platforms. Run Rhythm Cut > Build Web again after the switch.");
                EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                return;
            }
            var compression = PlayerSettings.WebGL.compressionFormat;
            string template = PlayerSettings.WebGL.template;
            bool cache = PlayerSettings.WebGL.dataCaching;
            if (File.Exists(BandPath)) throw new BuildFailedException("Reserved build asset already exists: " + BandPath);
            try
            {
                BakeBands();
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.template = "PROJECT:RhythmCut";
                PlayerSettings.WebGL.dataCaching = false;
                var result = BuildPipeline.BuildPlayer(new[] { Scene }, "Build/Web", BuildTarget.WebGL, BuildOptions.None);
                if (result.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Web build failed ({result.summary.totalErrors} errors).");
                Debug.Log("Rhythm Cut web build complete. Bytes " + result.summary.totalSize);
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.template = template;
                PlayerSettings.WebGL.dataCaching = cache;
                if (File.Exists(BandPath)) AssetDatabase.DeleteAsset(BandPath);
            }
        }

        // Precompute a stereo equalizer from the same clip as the note clock.
        // Browser builds can then animate it without a realtime mixer FFT.
        static void BakeBands()
        {
            var clip = Resources.Load<AudioClip>("Music/Track");
            var sheet = Resources.Load<TextAsset>("CueSheet");
            if (!clip || !sheet || clip.loadType != AudioClipLoadType.DecompressOnLoad)
                throw new BuildFailedException("A decoded Track clip and CueSheet are required.");
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            float[] pcm = new float[clip.samples * clip.channels];
            if (!clip.GetData(pcm, 0)) throw new BuildFailedException("Could not read audio samples.");
            var map = new Beatmap(sheet.text, clip.length);
            Debug.Log("Web source: " + clip.name + " duration " + clip.length + " / " +
                Setlist.Arrange(map).Count + " NORMAL / " + Setlist.Arrange(map, true).Count + " REMIX");
            const int size = 1024;
            int[] edge = { 28, 65, 105, 160, 250, 400, 650, 1050, 1750, 2800, 4500, 7400, 14500 };
            var window = new float[size];
            for (int i = 0; i < size; i++) window[i] = .5f - .5f * Mathf.Cos(2 * Mathf.PI * i / size);
            int frames = Mathf.CeilToInt(clip.length * 30f);
            var bytes = new byte[frames * 24];
            for (int band = 0; band < 12; band++)
            {
                for (int tap = 0; tap < 3; tap++)
                {
                    double hz = edge[band] * Math.Pow((double)edge[band + 1] / edge[band], (tap + .5) / 3);
                    double coefficient = 2 * Math.Cos(2 * Math.PI * hz / clip.frequency);
                    for (int frame = 0; frame < frames; frame++)
                    for (int side = 0; side < 2; side++)
                    {
                        int start = Math.Clamp(frame * clip.frequency / 30 - size / 2, 0, clip.samples - size);
                        int offset = start * clip.channels + Math.Min(side, clip.channels - 1);
                        double a = 0, b = 0;
                        for (int i = 0; i < size; i++, offset += clip.channels)
                        {
                            double sample = pcm[offset] * window[i] + coefficient * a - b;
                            b = a;
                            a = sample;
                        }
                        double power = Math.Max(1e-12, (a * a + b * b - coefficient * a * b) / (size * size));
                        double level = (10 * Math.Log10(power) + 78 + band * 1.65) / 65;
                        int index = frame * 24 + side * 12 + band;
                        bytes[index] = Math.Max(bytes[index], (byte)Math.Clamp(level * 255, 0, 255));
                    }
                }
            }
            File.WriteAllBytes(BandPath, bytes);
            AssetDatabase.ImportAsset(BandPath, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
