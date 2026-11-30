using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>ClearTokenWallet Inspector 아래 테스트 버튼 (Play 중에만)</summary>
    [CustomEditor(typeof(ClearTokenWallet))]
    public class ClearTokenWalletEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("테스트 버튼 (Play 중)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            using (new EditorGUILayout.HorizontalScope())
            {
                var w = (ClearTokenWallet)target;
                if (GUILayout.Button("증표 +1")) w.TestAdd(1);
                if (GUILayout.Button("증표 +3")) w.TestAdd(3);
                if (GUILayout.Button("증표 0개로")) w.TestClear();
            }
        }
    }
}
