using System;

namespace Dramon
{
    /// <summary>
    /// 소리가 실제로 재생될 때 알려 주는 확인용 알림판.
    /// SfxPlayer·BgmPlayer·AmbientPlayer가 재생 직후 Report(클립 이름)를 부른다.
    /// 에디터의 SoundPlayCheck가 이 알림으로 이번 플레이에서 들린 소리를 모은다. 게임 동작에는 영향 없음.
    /// </summary>
    public static class SoundPlayLog
    {
        public static event Action<string> Played;

        public static void Report(string clipName) => Played?.Invoke(clipName);
    }
}
