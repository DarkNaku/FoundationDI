using UnityEngine;
using Reflex.Core;
using Reflex.Enums;
using Resolution = Reflex.Enums.Resolution;

namespace DarkNaku.FoundationDI
{
    public static class PoolManagerRegistration
    {
        /// <summary>
        /// PoolManager를 컨테이너에 등록한다.
        /// 씬 IInstaller에서 호출하면 풀이 씬과 수명을 함께하여, 씬 언로드 시
        /// 컨테이너 Dispose로 풀과 로드한 에셋(IResourceService.Release)이 자동 정리된다.
        /// <paramref name="root"/>(보통 ContainerScope의 transform)를 넘기면 풀 루트가
        /// 활성 씬이 아니라 그 transform이 속한 씬에 확실히 귀속된다(additive 로드 안전).
        /// 전제: 부모(루트) 컨테이너에 <see cref="IResourceService"/>가 이미 등록되어 있어야 한다
        /// (PoolManager가 프리팹 로드를 IResourceService에 위임함).
        /// </summary>
        public static ContainerBuilder RegisterPoolManager(this ContainerBuilder builder,
                                                           Transform root = null)
        {
            // Reflex에는 VContainer의 WithParameter(파라미터 오버라이드)가 없다.
            // root를 넘기는 길은 팩토리뿐이다. root가 null이면 PoolManager 생성자가
            // 이미 '부모 없이 생성'으로 처리하므로 분기가 필요 없다.
            return builder.RegisterFactory<IPoolManager>(
                c => new PoolManager(c.Resolve<IResourceService>(), c.Resolve<IServiceResolver>(), root),
                Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
