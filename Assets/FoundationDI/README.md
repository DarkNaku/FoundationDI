# FoundationDI

![Unity](https://img.shields.io/badge/Unity-6000.3%2B-black?logo=unity)
![Version](https://img.shields.io/badge/version-0.26.0-blue)
![License](https://img.shields.io/badge/license-MIT-green)
![Author](https://img.shields.io/badge/author-DarkNaku-orange)

> **0.26.0** — Reflex가 **선택 의존성**이 되었습니다. Reflex 없이도 패키지가 컴파일되고, 서비스를 `XxxService.Create(...)`로 직접 만들어 쓸 수 있습니다([Reflex 없이 쓰기](#reflex-없이-쓰기)). Reflex 사용 프로젝트는 코드를 고칠 필요가 없습니다 — 단, **자기 asmdef에서 `FoundationDI`를 참조하고 `RegisterXxx`를 부르는 프로젝트는 그 asmdef에 `FoundationDI.Reflex` 참조를 추가**해야 합니다(등록 확장 메서드가 이 어셈블리로 옮겨졌다).

> **0.9.0 BREAKING** — `UIService`가 `UINavigator`로 개명·이동되고, 캔버스가 앱 전역 상주(`DontDestroyOnLoad`)에서 **씬 수명**으로 바뀌었습니다. 등록 위치도 루트 `IInstaller`에서 씬 `IInstaller`로 옮겨야 합니다. 업그레이드 절차는 [UINavigator 마이그레이션](Runtime/Managers/UINavigator/README.md#08x--090-마이그레이션)을 참고하세요.

> **0.4.0 BREAKING** — `UINavigatorSettings.ReferenceResolution`이 제거되고 루트 캔버스 프리팹 참조(`RootPrefab`)로 대체되었습니다. 업그레이드 절차는 [UINavigator 마이그레이션](Runtime/Managers/UINavigator/README.md#마이그레이션-030--040)을 참고하세요. 조치하지 않으면 기준 해상도가 코드 기본값(1920x1080)으로 폴백합니다.

DI(의존성 주입) 기반 Unity 게임 개발 파운데이션 패키지입니다. [Reflex](https://github.com/gustavopsantos/reflex)(선택)를 DI 컨테이너로, Addressables와 Unity `Awaitable`을 조합한 공통 서비스 계층(메시징·리소스·UI·풀·사운드·햅틱·초기화·광고·분석·인앱결제·튜토리얼)을 제공합니다. 각 서비스는 인터페이스(`IXxxService`)로 등록되어 생성자 주입으로 소비되며, 외부 의존(Addressables 등)은 seam으로 분리되어 EditMode 단위 테스트가 가능합니다.

## 주요 기능

- **DI 컴포지션** — Reflex `ContainerScope`에서 서비스를 인터페이스로 등록하고 생성자 주입으로 소비. Reflex가 없으면 서비스를 `Create`로 직접 만들어 쓴다
- **메시징** — 외부 라이브러리 없는 타입 기반 pub-sub. `IDisposable` 구독 토큰(R3를 쓴다면 `AddTo`와도 호환), 발행 스냅샷, 핸들러 예외 격리
- **리소스 로딩** — Addressables 추상화. 키 단위 캐싱 + 참조 카운팅으로 핸들 생명주기를 한 곳에서 관리
- **UI 시스템** — 씬 수명 Canvas(자신을 만든 씬에 속하며 씬 언로드 시 캔버스·풀·프리젠터가 함께 파괴, 렌더 모드/CanvasScaler는 루트 프리팹이 결정·미지정 시 ScreenSpaceOverlay 폴백) 위에 Page/Popup/Overlay 표시·전환, 모달 입력 차단, `Awaitable` 트랜지션 추상화. Page/Popup에 오버레이를 함께 노출하는 `WithOverlay`(동시 전환·`persistent` 연속 유지 옵션) 제공
- **오브젝트 풀 / 사운드** — 키 기반 GameObject 풀링과 태그 기반 오디오. 사운드는 SFX/음악/플레이리스트/다이내믹 뮤직 빌더, AudioSource 풀링, 페이드·루프·콜백, AudioMixer Output 볼륨 영속화, 3D 오클루전, 전용 에디터 창(Audio Creator/Collection/Output Manager)을 제공
- **햅틱** — iOS/Android 촉각 피드백. 시맨틱 프리셋(`Impact`/`Notification`/`Selection`, 옵트인 쿨다운) + `AnimationCurve` 커브·커스텀 패턴 재생(`Awaitable`, 단일 활성)과 플랫폼 케이퍼빌리티 폴백. 에디터/데스크톱은 Noop
- **부트스트랩 초기화** — 초기화 단위를 SO(`InitializeItem`)로 정의하고 카탈로그 순서대로 순차 실행. 세션 내 중복 실행 방지, 실패 지점부터 재개
- **수익화 3종** — 광고(`IAdService`)·분석(`IAnalyticsService`)·인앱결제(`IIAPService`). 세 서비스 모두 SDK를 옵셔널 어셈블리로 격리해 **코어는 어떤 3사 SDK도 참조하지 않으며**, SDK가 없으면 Dummy/Debug provider로 에디터에서 전체 플로우가 돌아갑니다
- **튜토리얼** — 게임 조건에 따라 나뉘어 발동하는 튜토리얼 진행 엔진(`ITutorialManager`). 시퀀스는 순차 리스트가 아니라 각자 `StartTrigger`로 발동하는 조건부 집합이고, 진행도는 인덱스가 아니라 시퀀스 ID로 영속화. 진행 규칙은 순수 C#이라 EditMode에서 전부 테스트되고 씬 오써링은 얇은 MonoBehaviour 어댑터가 담당
- **UI 컴포넌트** — uGUI `Button`을 상속한 `UIButton`(클릭 SFX + 햅틱), 상태별 이미지/텍스트 스왑 `UISwapButton`, 호버 확대·누름 축소 `UIScaleButton`(스케일을 자식에만 걸어 히트 영역이 변하지 않는다). 사운드·햅틱 서비스는 선택적이라 등록하지 않으면 그 기능만 조용히 꺼진다
- **씬 컴포넌트 DI** — 씬에 배치된 MonoBehaviour 주입은 Reflex의 `ContainerScope`가 직접 한다(실행 순서 `-1_000_000_000`, 어떤 `Awake`보다 먼저). `UIButton`/`MusicZone`/`OutputVolumeSlider`/`TutorialTarget` 등 패키지 컴포넌트는 서비스를 `[Inject]` 필드로 직접 받지 않고 `[Inject] Construct(IServiceResolver)` + `TryResolve`로 **선택 주입**한다 — 씬 주입에는 컴포넌트별 격리가 없어, 미등록 서비스를 요구하는 필드 하나가 그 뒤 순번 전체의 주입을 막기 때문이다

## 설치 방법

Unity Package Manager의 **Add package from git URL**로 설치합니다.

```
https://github.com/DarkNaku/FoundationDI.git?path=/Assets/FoundationDI
```

### 의존성

FoundationDI는 다음 패키지를 전제로 합니다. 먼저 설치되어 있어야 합니다.

| 패키지 | Git URL |
| --- | --- |
| Addressables | Unity Package Manager (`com.unity.addressables`) |

DI 컨테이너 Reflex는 **선택**입니다. 설치하면 `FOUNDATIONDI_REFLEX`가 켜지고 `FoundationDI.Reflex` 어셈블리(등록 확장 메서드 `RegisterXxx`·리졸버 자동 등록)가 함께 컴파일됩니다.

| 패키지 | Git URL |
| --- | --- |
| Reflex 14.3.1 | `https://github.com/gustavopsantos/reflex.git?path=/Assets/Reflex/#14.3.1` |

비동기는 Unity 6의 `Awaitable`만 씁니다 — R3나 UniTask를 설치할 필요가 없습니다.

### 선택 의존성 (SDK)

광고·분석·인앱결제 어댑터는 스크립팅 심볼이 정의된 **별도 어셈블리**에만 들어 있습니다. 코어는 이 SDK들을 참조하지 않으므로 쓰지 않는 프로젝트는 설치할 필요가 없습니다.

| 서비스 | 패키지 | 스크립팅 심볼 |
| --- | --- | --- |
| DI 등록(`RegisterXxx`) | Reflex (`com.gustavopsantos.reflex`) | `FOUNDATIONDI_REFLEX` (아래 참고) |
| IAPService | `com.unity.purchasing` (5.4.2+) | `FOUNDATIONDI_UNITYIAP` |
| AnalyticsService | Firebase Analytics SDK | `FOUNDATIONDI_FIREBASE` |
| AnalyticsService | Adjust SDK (`com.adjust.sdk` 5.x) | `FOUNDATIONDI_ADJUST` |
| AdService | AppLovin MAX SDK | `FOUNDATIONDI_APPLOVIN` |
| AdService | Unity LevelPlay (`com.unity.services.levelplay`) | `FOUNDATIONDI_LEVELPLAY` |

**심볼은 직접 정의하지 않아도 됩니다.** SDK를 임포트하면 자동으로 켜지고, 지우면 자동으로 꺼집니다(Android/iOS/Standalone 동시 적용). 감지는 SDK 대표 어셈블리의 존재 여부로 하므로 SDK 폴더를 옮겨도, UPM 패키지로 설치해도 동작합니다.

- 끄고 싶으면 `Tools > FoundationDI > SDK Defines > Auto Manage` 체크를 해제합니다.
- 수동으로 한 번만 맞추려면 `Sync Now`를 실행합니다.
- 관리 대상 심볼만 건드리므로 프로젝트의 다른 심볼은 그대로 보존됩니다.

심볼이 없으면 각각 Dummy/Debug provider로 폴백해 에디터에서 전체 플로우를 그대로 확인할 수 있습니다.

`FOUNDATIONDI_REFLEX`는 위의 자동 관리 대상이 **아닙니다.** UPM으로 설치한 Reflex면 각 asmdef의 versionDefines가 설치·제거와 동시에 켜고 끕니다(어느 빌드 타깃에서도). 전역 심볼로 관리하지 않는 이유는, 이 심볼에는 패키지 코어(씬 컴포넌트의 `[Inject]`)까지 걸려 있어 Reflex를 지울 때 전역 심볼이 남아 있으면 코어와 자동 관리 도구 자신까지 컴파일이 깨져 심볼을 끌 수 없게 되기 때문입니다.

- `Assets/`에 직접 넣은 Reflex(UPM 아님)는 Player Settings의 Scripting Define Symbols에 `FOUNDATIONDI_REFLEX`를 **직접** 넣습니다. 그런 프로젝트가 나중에 Reflex를 지울 때는 이 심볼부터 지웁니다.
- 다른 SDK 심볼이 켜진 채로 SDK를 지우면, 자기 코드가 그 SDK를 참조하는 한 컴파일 에러로 도메인 리로드가 멈춰 자동 관리가 심볼을 끄지 못할 수 있습니다. 그때는 자기 코드의 참조를 먼저 정리하거나 해당 심볼을 직접 지웁니다.

## iOS 빌드 후처리

Xcode 프로젝트가 생성된 뒤 패키지가 자동으로 손보는 것들입니다. **따로 설정할 것은 없습니다.**

| 넣는 것 | 왜 |
| --- | --- |
| `ITSAppUsesNonExemptEncryption = false` | 없으면 TestFlight 업로드마다 App Store Connect가 "수출 규정 관리 문서 누락"을 띄우고, 웹에서 손으로 답하기 전까지 그 빌드를 제출도 외부 테스터 배포도 할 수 없습니다. |
| `NSUserTrackingUsageDescription` | 없으면 iOS가 ATT 다이얼로그를 아예 띄우지 않습니다(심사 리젝 사유). `FOUNDATIONDI_IOSSUPPORT`가 켜졌을 때만. |
| `GADDelayAppMeasurementInit = true` | AdMob이 ATT 다이얼로그가 떠 있는 동안 App Measurement를 자동 초기화하는 것을 막습니다. |
| `CoreHaptics` / `AppTrackingTransparency` weak-link | iOS 13/14 미만에서 실행 시 죽지 않게. |

### 수출 규정 신고를 끄려면

`false`는 **"면제 대상 외 암호화를 쓰지 않는다"**는 신고입니다. HTTPS와 OS가 제공하는 암호화만 쓰는 앱에 해당하며 대부분의 게임이 여기 속합니다. 세이브 파일 AES 암호화처럼 **자체 암호화를 넣었다면 이 신고는 거짓**이므로 꺼야 합니다.

```csharp
using DarkNaku.FoundationDI.Editor;

IosExportCompliance.Enabled = false;   // BuildPipeline.BuildPlayer 앞에서
```

정적 프로퍼티라 빌드 스크립트가 그대로 제어 지점이 됩니다. 끄면 이 키를 건드리지 않으므로, `true`와 애플이 발급한 `ITSEncryptionExportComplianceCode`는 프로젝트가 자기 후처리로 넣습니다. 이미 `Info.plist`에 이 키가 있으면 값과 무관하게 덮어쓰지 않습니다.

## 빠른 시작

앱 수명 서비스는 프로젝트 루트 `IInstaller`에서 등록합니다. **UINavigator는 씬 수명이므로 씬 `IInstaller`에 따로 등록합니다** — 등록한 스코프가 그대로 캔버스·풀·프리젠터의 수명이 되기 때문입니다(씬이 언로드되면 함께 파괴). 등록 순서에도 주의합니다 — UINavigator는 프리팹 로드를 `IResourceService`에 위임하므로, `RegisterUINavigator`가 호출되는 시점에는 `IResourceService`가 (부모 스코프에서라도) 이미 등록되어 있어야 합니다.

```csharp
using UnityEngine;
using Reflex;
using Reflex.Unity;
using DarkNaku.FoundationDI;

// ContainerScope와 함께 프리팹에 붙이고 Resources/ReflexSettings.asset 의 RootScopes 에 넣는다.
public class RootInstaller : MonoBehaviour, IInstaller
{
    public void InstallBindings(ContainerBuilder builder)
    {
        builder.RegisterType(typeof(ResourcesProvider), new[] { typeof(IResourceProvider) }, Lifetime.Singleton, Resolution.Lazy);
        builder.RegisterType(typeof(ResourceService), new[] { typeof(IResourceService) }, Lifetime.Singleton, Resolution.Lazy);
        builder.RegisterInitializeService();

        // 필요한 서비스를 같은 방식으로 추가 등록한다.
        // builder.RegisterMessageService();
        // builder.RegisterSoundService(_soundSettings);
        // builder.RegisterHapticService();
        // builder.RegisterAdService(_adSettings);
        // builder.RegisterAnalyticsService(_analyticsSettings);
        // builder.RegisterIAPService(_iapSettings);
    }
}

// 씬에 배치되는 스코프. UINavigator는 여기서 등록해 씬 수명을 갖게 한다.
public class SceneInstaller : MonoBehaviour, IInstaller
{
    [SerializeField] private UINavigatorSettings _uiSettings;

    public void InstallBindings(ContainerBuilder builder)
    {
        // IResourceService는 부모(루트 컨테이너)에서 해결된다.
        builder.RegisterUINavigator(_uiSettings);
    }
}
```

소비 측은 인터페이스를 생성자로 주입받습니다.

```csharp
public class TitleFlow
{
    private readonly IUINavigator _ui;
    public TitleFlow(IUINavigator ui) => _ui = ui;

    public void Open() => _ui.Page<TitlePresenter>();
}
```

## Reflex 없이 쓰기

Reflex를 설치하지 않은 프로젝트는 필요한 서비스만 골라 **직접 만들어** 씁니다. 등록 메서드(`RegisterXxx`)가 하던 조립은 각 서비스의 공개 `Create`가 그대로 하므로 동작이 같습니다 — Reflex 등록도 내부에서 같은 `Create`를 부릅니다.

```csharp
using DarkNaku.FoundationDI;
using UnityEngine;

public class GameBootstrap : MonoBehaviour
{
    [SerializeField] private SoundServiceSettings _soundSettings;
    [SerializeField] private AdServiceSettings _adSettings;
    [SerializeField] private UINavigatorSettings _uiSettings;

    private UINavigator _ui;

    private void Awake()
    {
        // 생성자로 충분한 서비스는 new, 조립이 필요한 서비스는 Create.
        var resource = ResourceService.Create(ResourceBackend.Resources);
        var sound = new SoundService(_soundSettings);
        var haptic = new HapticService();
        var ads = AdService.Create(_adSettings);      // 동의 서비스를 넘기지 않으면 ATT만 묻는다(경고)

        // 씬 컴포넌트(UIButton·MusicZone·OutputVolumeSlider·TutorialTarget 등)와 프레젠터에 넘길 리졸버.
        var resolver = new ServiceCollectionResolver()
            .Add<IResourceService>(resource)
            .Add<ISoundService>(sound)
            .Add<IHapticService>(haptic)
            .Add<IAdService>(ads);

        _ui = UINavigator.Create(_uiSettings, resource, resolver);
        resolver.Add<IUINavigator>(_ui);

        // 씬에 미리 배치된 컴포넌트에 서비스를 넘긴다. Awake·Start 뒤에 불러도 컴포넌트가 그 시점에 시작한다.
        foreach (var root in gameObject.scene.GetRootGameObjects()) resolver.InjectGameObject(root);
    }

    // UINavigator는 씬 수명이다. 씬을 떠날 때 정리한다.
    private void OnDestroy() => _ui?.Dispose();
}
```

- **서비스마다 하나씩만 만든다.** `Create`는 매번 새 인스턴스를 만든다. 게임이 들고 다닐 자리(정적 필드, 부트스트랩 등)는 게임이 정한다.
- **디스패처**: 광고·동의·리뷰·업데이트·인앱결제는 메인 스레드 디스패처를 쓴다. 넘기지 않으면 `SharedMainThreadDispatcher.Instance` 하나를 함께 쓴다(러너 GameObject 하나). 플레이 중에만 만들 수 있다.
- **서로 엮인 서비스는 인자로 잇는다**: `ConsentService.Create(settings, prerequisites: new[] { initializer })` + `AnalyticsService.Create(settings, initializer, consent)` + `AdService.Create(settings, consent, analytics)`. 분석 초기화기는 `AnalyticsService.CreateProviderInitializer(settings)` **하나를** 양쪽에 넘긴다.
- **프레젠터가 서비스를 받으려면** `IServiceResolverReceiver`를 구현한다. `UINavigator.Create`에 넘긴 리졸버로 `Construct(resolver)`가 불린다. (`[Inject]` 속성은 Reflex 전용이다.)
- **Reflex 유무와 무관하게 쓸 컴포넌트를 직접 만든다면**, receiver를 구현하고 `Construct`에 `#if FOUNDATIONDI_REFLEX [Inject] #endif`를 붙인다. 프레젠터와 런타임 생성물은 Reflex 리졸버도 receiver에 `Construct`를 불러 주지만, **씬에 미리 배치된 컴포넌트는 Reflex `ContainerScope`가 직접 주입하므로 `[Inject]`가 있어야 받는다.** `Construct`는 두 번(또는 Awake·Start 뒤에) 올 수 있으니 해석에 성공한 서비스만 대입한다.
- `Add`는 타입 인자를 생략해 구체 타입으로 넣어도 그 인스턴스가 구현한 패키지 인터페이스로 해석된다(`Add(new SoundService(s))` → `ISoundService`). 게임이 정의한 인터페이스로 꺼내려면 `Add<IMyService>(...)`처럼 계약을 명시한다.
- **런타임에 생성한 오브젝트**는 `PoolManager`(생성자에 리졸버를 넘긴 경우)와 `UINavigator`가 알아서 리졸버를 넘긴다. 직접 `Instantiate`한 것은 `resolver.InjectGameObject(go)`를 부른다.

| 서비스 | 만드는 법 |
| --- | --- |
| Message / Haptic / Sound / Initialize | `new MessageService()` · `new HapticService()` · `new SoundService(settings)` · `new InitializeService(resolver)` |
| Resource | `ResourceService.Create(ResourceBackend)` |
| Ad / Analytics / Consent | `AdService.Create` · `AnalyticsService.Create` · `ConsentService.Create` |
| LocalNotification / Review / AppUpdate | `LocalNotificationService.Create` · `ReviewService.Create` · `AppUpdateService.Create` |
| IAP / OneStore | `IAPService.Create` · `OneStoreIAPService.Create(licenseKey)` |
| UINavigator / PoolManager | `UINavigator.Create(settings, resource, resolver)` · `new PoolManager(resource, resolver, root)` |
| TutorialManager | `new TutorialManager(message, new TutorialTargetRegistry(clock), new PlayerPrefsTutorialProgressStorage(saveKey), clock)` (`clock = new TutorialClock()`) |

샘플(`Samples~`)은 Reflex 설치를 전제로 한다. Reflex가 없으면 샘플의 DI 스크립트는 컴파일에서 빠진다.

## 마이그레이션 (0.9.x → 0.10.x)

DI 컨테이너가 **VContainer에서 Reflex 14.3.1로 바뀌었습니다.** 파괴적 변경입니다.

1. `Packages/manifest.json`에서 VContainer를 빼고 Reflex를 넣습니다.
   ```
   "com.gustavopsantos.reflex": "https://github.com/gustavopsantos/reflex.git?path=/Assets/Reflex/#14.3.1"
   ```
2. `Assets/Resources/ReflexSettings.asset`을 만듭니다(`Create > Reflex > Settings`). 루트 스코프 프리팹(`ContainerScope` + 인스톨러)을 만들어 `RootScopes`에 넣습니다.
3. `LifetimeScope` 서브클래스를 `MonoBehaviour, IInstaller`로 바꾸고 `Configure(IContainerBuilder)` → `InstallBindings(ContainerBuilder)`.
4. 씬 스코프가 있던 GameObject에 `ContainerScope` 컴포넌트를 붙입니다. 부모 연결은 자동입니다(씬 컨테이너는 항상 루트의 자식).
5. **`InjectableBehaviour`와 `InjectorService`가 삭제됐습니다.** 상속을 `MonoBehaviour`로 내리고 `builder.RegisterInjector()` 호출을 지웁니다. 씬 주입은 `ContainerScope`가 어떤 `Awake`보다도 먼저 자동으로 합니다.

   ⚠️ **자가 주입은 사라졌습니다.** `InjectableBehaviour`는 런타임에 `Instantiate`된 오브젝트도 스스로 주입을 요청했습니다. Reflex에는 그 경로가 없으므로 **씬에 미리 배치되지 않은 오브젝트는 생성한 쪽이 직접 주입해야 합니다.**

   ```csharp
   var go = Instantiate(prefab);
   GameObjectInjector.InjectRecursive(go, gameObject.scene.GetSceneContainer());
   ```

   패키지 안에서는 `PoolManager`와 `UINavigator`가 이 일을 대신하므로, 그 경로로 만들어지는 View·풀 오브젝트는 그대로 동작합니다. 직접 `Instantiate` 하는 코드만 확인하세요 — 빠뜨리면 `[Inject]` 대상이 **에러 없이 null로 남습니다**. `DontDestroyOnLoad`로 옮긴 오브젝트는 소속 씬에 컨테이너가 없어 `GetSceneContainer()`가 예외를 던지므로, 필요한 참조는 이동 전에 주입받아 두세요.
6. **`[Inject]` 필드로 서비스를 직접 받던 씬 컴포넌트는 리졸버 주입으로 바꾸는 것을 권합니다.**
   ```csharp
   private ISoundService _sound;

   [Inject]
   public void Construct(IServiceResolver resolver) => resolver?.TryResolve(out _sound);
   ```
   Reflex의 씬 주입에는 **컴포넌트별 격리가 없어**, 미등록 서비스를 요구하는 `[Inject]` 필드 하나가 그 뒤 순번 전체의 주입을 막습니다. `IServiceResolver`는 패키지가 항상 등록하므로 이 경로는 던지지 않습니다.
7. `InitializeItem` 서브클래스의 `InitializeAsync(IObjectResolver)` → `InitializeAsync(IServiceResolver)`.
8. `IStartable` 엔트리포인트는 Reflex에 없습니다. `MonoBehaviour`로 바꿔 씬에 배치하고 `Start()`를 쓰세요. (MonoBehaviour는 **클래스명과 파일명이 같아야** 합니다.)
9. `using VContainer;` → 속성은 `using Reflex.Attributes;`, 빌더는 `using Reflex.Core;` + `using Reflex.Enums;`. `UnityEngine`과 함께 쓰면 `Resolution`이 모호하므로 `using Resolution = Reflex.Enums.Resolution;` 별칭을 넣으세요.

**알아 둘 Reflex의 성질 둘:**

- **public 생성자만 봅니다.** `internal` 생성자만 있는 타입을 `RegisterType`으로 등록하면 폴백 활성자가 `null`을 돌려주고, 그 `null`이 주입기로 넘어가 `NullReferenceException`이 납니다. `RegisterFactory`로 직접 생성하세요.
- **파라미터 오버라이드(`WithParameter`)가 없습니다.** 생성자 인자 일부만 넘기려면 `RegisterFactory`를 쓰세요.

## 구성 요소

각 구성 요소의 개요와, 상세 문서가 있는 경우 해당 README 링크입니다.

| 구성 요소 | 설명 | 상세 문서 |
| --- | --- | --- |
| **UINavigator** | uGUI 기반 UI 표시/전환 시스템. Presenter 타입으로 Page(단일 교체)/Popup(LIFO·모달)/Overlay(상주 Above/Below) 모드를 고정. **씬 수명 Canvas**(씬 `IInstaller`가 소유, 렌더 모드/CanvasScaler는 `UINavigatorSettings.RootPrefab`이 결정·미지정 시 ScreenSpaceOverlay/1920x1080 폴백, 씬 언로드 시 캔버스·풀·프리젠터가 함께 파괴), Presenter 매 표시 재생성 + **View 풀링**, `Awaitable` 트랜지션, 모달 입력 차단(`CanvasGroup.interactable`). Page/Popup에 `WithOverlay`(오버레이 동시 노출·`persistent` 연속 유지)와 자동-show 빌더 API 제공(빌더는 확장 메서드라 콜백·체인이 구체 Presenter 타입 유지). 프리팹 로딩은 `IResourceService`(Resources/Addressables)에 위임. | [README](Runtime/Managers/UINavigator/README.md) |
| **Components** | 씬 저작용 uGUI 위젯. `UIButton`(클릭 시 SFX 재생 + 햅틱 `Impact`, 두 서비스 모두 선택적)과, 상태(Normal/Highlighted/Pressed/Selected/Disabled)별로 여러 `Image`/텍스트를 동시에 스왑하는 `UISwapButton`. 스왑은 `그 상태 → Normal → 기준값 → 안 씀` 4단으로 해석되어 상태를 벗어나면 원래 값으로 돌아온다. 여기에 호버하면 커지고 누르면 작아지는 `UIScaleButton`이 더해진다 — 스케일은 지정한 **자식**에만 걸려 버튼의 레이캐스트 영역이 변하지 않으므로, 축소될 때 커서가 영역을 벗어난 것으로 판정되어 확대/축소가 반복되는 진동이 생기지 않는다. `SoundButton`을 대체한다. | [README](Runtime/Components/README.md) |
| **ResourceService** | Addressables 추상화. `LoadAsync`/`Load`/`Release`/`Dispose` API로 키 단위 캐싱 + 참조 카운팅. 에셋 로딩이 필요한 모든 서비스의 위임 대상. | [README](Runtime/Services/ResourceService/README.md) |
| **MessageService** | 외부 라이브러리 없는 인-메모리 pub-sub. 타입을 채널로 삼아 `Publish<T>`/`Subscribe<T>`만 제공하며, 구독 토큰은 `IDisposable`(R3를 쓴다면 `AddTo`로 MonoBehaviour 수명에 바인딩 가능). 발행은 스냅샷으로 완주하고 핸들러 예외는 격리한다. 메인 스레드 전제. | [README](Runtime/Services/MessageService/README.md) |
| **PoolManager** | 키 기반 GameObject 오브젝트 풀. 프리팹 로드는 `IResourceService`에 위임하고, 풀 루트를 씬 스코프에 귀속시켜 씬 언로드 시 함께 정리된다. 풀 항목 생명주기 콜백과 지연 반환(`Release(delay)`)을 지원하며, 생성 시 계층 전체에 DI를 주입한다(주입 실패는 인스턴스 단위로 격리되어 다른 컴포넌트와 풀 자체에 번지지 않는다). | [README](Runtime/Managers/PoolManager/README.md) |
| **SoundService** | 태그 기반 오디오 시스템. `Sound`/`Music`/`Playlist`/`DynamicMusic` 빌더, AudioSource 풀링, 페이드 인·아웃, 루프/트랙 콜백, id 기반 일괄 제어, AudioMixer Output 볼륨(`PlayerPrefs` 영속, `ISoundVolumeStorage`로 교체 가능), 레이캐스트 3D 오클루전. Audio Creator/Collection/Output Manager/Settings 에디터 창과 `MusicZone`/`OutputVolumeSlider`/`VolumeSlider` 컴포넌트 포함(버튼 클릭음은 `UIButton` 참고). | [README](Runtime/Services/SoundService/README.md) |
| **HapticService** | iOS/Android 통합 햅틱. 시맨틱 프리셋(`Impact`/`Notification`/`Selection`, 옵트인 쿨다운) + `AnimationCurve` 커브·커스텀 패턴 재생(`Play`, `Awaitable`, 단일 활성)·케이퍼빌리티 폴백. 에디터/데스크톱은 Noop, `Enabled`는 `PlayerPrefs`에 영속. | [README](Runtime/Services/HapticService/README.md) |
| **InitializeService** | 게임 부트스트랩 순차 초기화. 초기화 단위를 `InitializeItem`(SO)로 정의하고 `InitializeCatalog`에 묶어 리스트 순서대로 직렬 실행. 세션 내 중복 실행 방지, 예외는 즉시 전파하고 실패 지점부터 재개. | [README](Runtime/Services/InitializeService/README.md) |
| **AdService** | 광고 네트워크 중립 서비스. `IAdService` 하나로 전면·보상·배너를 다루고, 정책 계층(재시도 백오프·보상 래치·자동 재로드·전면 쿨다운·광고제거 게이트)과 SDK 어댑터를 분리. `ShowAsync`는 `Awaitable<AdShowResult>`. 광고제거는 포맷별로 다르게 게이트한다(전면·배너 차단, 보상형은 계속 동작). | [README](Runtime/Services/AdService/README.md) |
| **AnalyticsService** | 다중 분석/MMP 팬아웃. 게임이 `IAnalyticsService` API를 한 번 호출하면 등록된 모든 provider로 브로드캐스트된다. 라우팅 규칙 없음(무엇을 무시할지는 어댑터가 결정), 초기화 전 이벤트는 순서 보존 버퍼링·유저 상태는 latest-wins, provider 예외는 격리. | [README](Runtime/Services/AnalyticsService/README.md) |
| **IAPService** | 모바일 인앱 구매(Google Play/App Store). 소모성·비소모성을 `IIAPService` 하나로 구매·복원. **지급을 저장한 뒤에만 확정**하는 규율을 `IIAPFulfillment` seam 하나로 접어, 신규 구매·재전달·복원이 전부 같은 메서드로 들어온다. 로컬 영수증 검증(Google Play)·상품 상수 생성기 포함. | [README](Runtime/Services/IAPService/README.md) |
| **TutorialManager** | 조건 기반 튜토리얼 진행 엔진. 시퀀스는 순차 리스트가 아니라 각자 `StartTrigger`(Auto/Manual/ButtonClick/`MessageTrigger<T>`)로 발동하는 **조건부 후보 집합**이고, 진행도는 인덱스가 아닌 **시퀀스 ID**로 영속화해 시퀀스를 추가·삭제해도 기존 유저 진행도가 어긋나지 않는다. 진행 규칙은 순수 C#(EditMode 테스트 가능) + 얇은 씬 오써링 어댑터로 분리. 타깃은 씬 오브젝트 직접 참조 또는 키(`TutorialTarget`)로 지정해 **UINavigator가 런타임 생성한 UI도 하이라이트**할 수 있다. 연출은 `ITutorialModule` seam + 기본 2종. | [README](Runtime/Managers/TutorialManager/README.md) |

> 상세 문서가 아직 없는 구성 요소는 소스(`Runtime/Services/<이름>/`)와 인터페이스(`IXxxService`)를 참고하세요.

## 샘플

Package Manager의 **Samples** 탭에서 예제를 import할 수 있습니다.

| 샘플 | 내용 |
| --- | --- |
| 01 Basic Usage | Page/Popup/Overlay 기본 표시와 모달 입력 차단 |
| 02 Page Navigation | 다단계 Page 전환, 파라미터 전달, 라이프사이클 콜백 |
| 03 Popup Modal | 모달 입력 차단과 결과 반환 |
| 04 Overlay | Above/Below 오버레이와 HUD 갱신 |
| 05 Sound | SFX/Music/Playlist/DynamicMusic 재생, 페이드·볼륨 보간, 전체 제어 |

각 샘플은 자체 데이터를 들고 있어 import 후 별도 준비 없이 바로 실행됩니다.

## 라이선스

MIT License
