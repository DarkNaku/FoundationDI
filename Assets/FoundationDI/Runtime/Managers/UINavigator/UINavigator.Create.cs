using System;

namespace DarkNaku.FoundationDI
{
    public sealed partial class UINavigator
    {
        /// <summary>
        /// DI 없이 내비게이터를 만든다. Reflex 등록도 이 메서드를 거친다.
        /// 씬 수명이므로 씬을 떠날 때 <see cref="Dispose"/>를 부른다 — 그래서 IDisposable이 아닌 IUINavigator 대신
        /// 구체 타입을 돌려준다.
        /// </summary>
        /// <param name="settings">루트 프리팹 등 UI 설정.</param>
        /// <param name="resource">View 프리팹을 불러올 리소스 서비스.</param>
        /// <param name="resolver">프레젠터와 런타임 생성 View 계층에 넘길 리졸버. null이면 주입하지 않는다.
        /// DI 없는 프로젝트는 <see cref="ServiceCollectionResolver"/>를 넘기면 프레젠터가
        /// <see cref="IServiceResolverReceiver"/>로 서비스를 받는다.</param>
        public static UINavigator Create(UINavigatorSettings settings, IResourceService resource,
                                          IServiceResolver resolver = null)
        {
            if (resource == null) throw new ArgumentNullException(nameof(resource));

            return new UINavigator(settings, new UIInstanceFactory(resolver), resource);
        }
    }
}
