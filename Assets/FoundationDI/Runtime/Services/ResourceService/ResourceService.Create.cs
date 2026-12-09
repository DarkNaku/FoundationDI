using System;

namespace DarkNaku.FoundationDI
{
    public partial class ResourceService
    {
        /// <summary>DI 없이 리소스 서비스를 만든다. Reflex 등록도 이 메서드를 거친다.</summary>
        public static IResourceService Create(ResourceBackend backend = ResourceBackend.Resources)
        {
            IResourceProvider provider = backend switch
            {
                ResourceBackend.Resources => new ResourcesProvider(),
                ResourceBackend.Addressables => new AddressablesProvider(),
                _ => throw new ArgumentOutOfRangeException(nameof(backend), backend, null)
            };

            return new ResourceService(provider);
        }
    }
}
