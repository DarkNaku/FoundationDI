using System;

namespace DarkNaku.FoundationDI
{
    /// <summary>
    /// 서비스를 직접 만들 때 디스패처를 넘기지 않으면 쓰는 프로세스 단위 기본 디스패처.
    /// </summary>
    /// <remarks>
    /// 펌프(러너 GameObject)가 하나여야 지연·프레임 계산이 한 시계로 돈다. 서비스마다 디스패처를
    /// 새로 만들면 러너가 여럿 생긴다. Reflex 등록은 컨테이너의 싱글턴을 넘기므로 이것을 쓰지 않는다.
    /// 첫 접근에서 러너를 만든다 — 에디트 모드에서는 DontDestroyOnLoad가 던지므로 플레이 중에만 접근한다.
    /// </remarks>
    public static class SharedMainThreadDispatcher
    {
        private static IAdDispatcher _instance;

        internal static Func<IAdDispatcher> Factory = CreateDefault;

        public static IAdDispatcher Instance => _instance ??= Factory();

        internal static void ResetForTests()
        {
            _instance = null;
            Factory = CreateDefault;
        }

        private static IAdDispatcher CreateDefault() => new UnityAdDispatcher();
    }
}
