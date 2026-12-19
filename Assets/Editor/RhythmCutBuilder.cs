using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RhythmCut.EditorTools
{
    public class PrintSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(assetPath!="Assets/Resources/Print.png")return;
            var texture=(TextureImporter)assetImporter;
            texture.textureType=TextureImporterType.Default;
            texture.maxTextureSize=4096;
            texture.textureCompression=TextureImporterCompression.Uncompressed;
            texture.mipmapEnabled=false;
            texture.alphaIsTransparency=true;
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Bilinear;
        }
        void OnPreprocessAudio()
        {
            if(!assetPath.StartsWith("Assets/Resources/Music/"))return;
            var importer=(AudioImporter)assetImporter;
            string key = Path.GetFileNameWithoutExtension(assetPath);
            bool song = key == "Track";
            var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=song ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality=.84f;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=true;
            importer.defaultSampleSettings=settings;
            importer.forceToMono=!song;
            importer.loadInBackground=false;
        }
    }

    public static class RhythmCutBuilder
    {
        const string ScenePath = "Assets/Scenes/RhythmCut.unity";

        [MenuItem("Rhythm Cut/Build Windows")]
        public static void Build()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new FileNotFoundException(ScenePath);
            Directory.CreateDirectory("Build");
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/RhythmCut.exe",
                                                   BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new UnityEditor.Build.BuildFailedException("Build failed. Errors " + report.summary.totalErrors);
            if (File.Exists("README.txt")) File.Copy("README.txt", "Build/README.txt", true);
            Debug.Log("Rhythm Cut build complete. Bytes " + report.summary.totalSize);
        }
    }
}
