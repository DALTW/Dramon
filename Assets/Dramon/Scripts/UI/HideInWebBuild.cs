using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 웹(WebGL) 빌드에서 이 오브젝트를 꺼요. 브라우저 게임은 스스로 꺼질 수 없어서 ESC 메뉴의 [게임 종료] 버튼에 붙여 둬요.
    /// 에디터와 Windows 빌드에서는 그대로 보여요. (처음 켜질 때 한 번 확인)
    /// </summary>
    public class HideInWebBuild : MonoBehaviour
    {
        [Tooltip("켜면 웹(WebGL) 빌드에서 이 오브젝트를 꺼요. 에디터와 Windows 빌드에서는 그대로 보여요")]
        [SerializeField] bool hideInWeb = true;

        void Awake()
        {
            if (hideInWeb && Application.platform == RuntimePlatform.WebGLPlayer) gameObject.SetActive(false);
        }
    }
}
