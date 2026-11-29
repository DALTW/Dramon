using System.IO;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// Assets/Dramon/Audio 에 소리 파일이 처음 들어올 때 Import 설정을 정한다 (이미 들어온 파일을 다시 Import할 때는 손대지 않음).
    /// - 효과음: Force To Mono, Decompress On Load
    /// - 배경음악·징글·환경음 (BGM_ / Jingle_ / AMB_ 로 시작하거나 BGM 폴더): Streaming
    /// 반복 재생은 BgmPlayer·AmbientPlayer의 AudioSource가 맡는다.
    /// </summary>
    public class DramonAudioImportRules : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(SoundInstaller.AudioFolder + "/")) return;
            if (!assetImporter.importSettingsMissing) return; // 처음 들어올 때만 (사용자가 바꾼 설정은 그대로)
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            if (IsMusic(assetPath))
            {
                settings.loadType = AudioClipLoadType.Streaming;
            }
            else
            {
                importer.forceToMono = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
            }
            importer.defaultSampleSettings = settings;
        }

        static bool IsMusic(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            return path.Replace('\\', '/').Contains("/BGM/") || name.StartsWith("BGM_") || name.StartsWith("Jingle_") || name.StartsWith("AMB_");
        }
    }
}
