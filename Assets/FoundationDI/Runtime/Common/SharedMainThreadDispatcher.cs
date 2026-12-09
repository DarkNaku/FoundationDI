using System;
using UnityEngine;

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

        // 도메인 리로드를 끈 프로젝트(Enter Play Mode Options)는 정적 필드가 Play 사이에 남는다.
        // 러너 GameObject는 Play 종료와 함께 파괴되므로, 비우지 않으면 다음 세션은 러너 없는 디스패처를
        // 받아 Post·Delay·NextFrames가 조용히 영원히 돌지 않는다. 씬 로드보다 먼저 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() => _instance = null;

        internal static void ResetForTests()
        {
            _instance = null;
            Factory = CreateDefault;
        }

        private static IAdDispatcher CreateDefault() => new UnityAdDispatcher();
    }
}
