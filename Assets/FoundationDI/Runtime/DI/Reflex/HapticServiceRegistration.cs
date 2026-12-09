using Reflex.Core;
using Reflex.Enums;

namespace DarkNaku.FoundationDI
{
    public static class HapticServiceRegistration
    {
        /// <summary>HapticService를 컨테이너에 등록한다. 외부 리소스 의존이 없어 추가 인자는 불필요하다.</summary>
        public static ContainerBuilder RegisterHapticService(
            this ContainerBuilder builder)
        {
            // 팩토리로 기본 생성자를 직접 부른다. RegisterType이면 Reflex가 인자가 가장 많은
            // (IHapticProvider, Func<float>) 생성자를 골라 해석에 실패한다.
            return builder.RegisterFactory<IHapticService>(
                _ => new HapticService(), Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
