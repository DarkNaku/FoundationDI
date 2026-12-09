using System;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public sealed partial class AppUpdateService
    {
        /// <summary>
        /// DI 없이 앱 업데이트 서비스를 만든다. Reflex 등록도 이 메서드를 거친다.
        /// </summary>
        /// <param name="settings">업데이트 설정. null이면 에러를 남기고 null을 돌려준다.</param>
        /// <param name="dispatcher">Android 창구를 만들 때만 불린다(러너 GameObject를 iOS·에디터에서 만들지 않게).
        /// null이면 <see cref="SharedMainThreadDispatcher"/>를 쓴다.</param>
        public static IAppUpdateService Create(AppUpdateServiceSettings settings, Func<IMainThreadDispatcher> dispatcher = null)
        {
            if (settings == null)
            {
                Debug.LogError("[AppUpdateService] AppUpdateServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return null;
            }

            dispatcher ??= () => SharedMainThreadDispatcher.Instance;

            return new AppUpdateService(() => AppUpdateStoreFactory.Create(settings, dispatcher));
        }
    }
}
