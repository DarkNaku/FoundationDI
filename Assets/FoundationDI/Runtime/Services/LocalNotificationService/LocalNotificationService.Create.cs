using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public sealed partial class LocalNotificationService
    {
        /// <summary>
        /// DI 없이 로컬 알림 서비스를 만든다. Reflex 등록도 이 메서드를 거친다.
        /// </summary>
        /// <param name="settings">알림 설정. null이면 에러를 남기고 null을 돌려준다.</param>
        /// <param name="planners">알림 일정을 공급할 게임 planner들.</param>
        /// <param name="storage">null이면 PlayerPrefs에 켜기/끄기·권한 물음·연 알림을 기록한다.</param>
        /// <param name="configureOptions">알림 창구를 처음 만들 때 한 번 불린다 — 채널 이름 현지화 자리.</param>
        public static ILocalNotificationService Create(LocalNotificationServiceSettings settings,
                                                       IReadOnlyList<ILocalNotificationPlanner> planners = null,
                                                       ILocalNotificationStorage storage = null,
                                                       Func<LocalNotificationOptions, LocalNotificationOptions> configureOptions = null)
        {
            if (settings == null)
            {
                Debug.LogError("[LocalNotificationService] LocalNotificationServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return null;
            }

            return new LocalNotificationService(() => LocalNotifierRegistry.Create(CreateOptions(settings, configureOptions)),
                                                new List<ILocalNotificationPlanner>(planners ?? new ILocalNotificationPlanner[0]),
                                                storage ?? new PlayerPrefsLocalNotificationStorage(),
                                                new UnityApplicationFocusSource());
        }

        private static LocalNotificationOptions CreateOptions(LocalNotificationServiceSettings settings,
                                                              Func<LocalNotificationOptions, LocalNotificationOptions> configure)
        {
            var options = settings.ToOptions();
            return configure != null ? configure(options) : options;
        }
    }
}
