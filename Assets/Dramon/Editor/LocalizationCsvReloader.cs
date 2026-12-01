using UnityEditor;

namespace Dramon.EditorTools
{
    /// <summary>번역 표 CSV를 저장(다시 가져오기)하면 Loc이 표를 다시 읽게 한다.</summary>
    public class LocalizationCsvReloader : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (!path.EndsWith(".csv")) continue;
                Loc.ReloadTable();
                return;
            }
        }
    }
}
