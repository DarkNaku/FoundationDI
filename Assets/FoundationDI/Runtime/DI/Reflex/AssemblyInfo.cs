using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

// 게임 코드가 등록 확장 메서드를 부르면 참조로 닿지만, ServiceResolverBootstrap의
// [RuntimeInitializeOnLoadMethod]만 쓰는 경우를 위해 링커가 걷어내지 않게 한다(2차 방어선).
[assembly: AlwaysLinkAssembly]

[assembly: InternalsVisibleTo("FoundationDI.Tests")]
[assembly: InternalsVisibleTo("FoundationDI.Tests.Editor")]
[assembly: InternalsVisibleTo("FoundationDI.Tests.Runtime")]
[assembly: InternalsVisibleTo("FoundationDI.Reflex.Tests")]
[assembly: InternalsVisibleTo("FoundationDI.Reflex.Tests.Runtime")]
