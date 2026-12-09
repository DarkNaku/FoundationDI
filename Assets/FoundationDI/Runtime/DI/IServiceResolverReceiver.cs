namespace DarkNaku.FoundationDI
{
    /// <summary>
    /// 리졸버를 받아 필요한 서비스를 스스로 고르는 대상. 씬 컴포넌트와 UI 프레젠터가 구현한다.
    /// </summary>
    /// <remarks>
    /// Reflex는 [Inject] 속성으로 이 메서드를 부르고, Reflex 없는 프로젝트는
    /// <see cref="ServiceCollectionResolver"/>의 Inject/InjectGameObject가 부른다.
    /// 주입 시점이 Awake·Start 뒤일 수 있고 두 번 올 수도 있으므로 구현은 둘 다 견뎌야 한다.
    /// </remarks>
    public interface IServiceResolverReceiver
    {
        void Construct(IServiceResolver resolver);
    }
}
