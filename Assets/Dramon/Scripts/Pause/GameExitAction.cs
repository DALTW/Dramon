using UnityEngine;

namespace Dramon
{
    /// <summary>게임 종료: 빌드에서는 게임을 끄고, 에디터에서는 플레이 모드를 멈춘다.</summary>
    public class GameExitAction : MonoBehaviour
    {
        /// <summary>게임 끄기</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
