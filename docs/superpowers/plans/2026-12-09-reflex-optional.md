# Reflex 옵셔널화 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reflex가 없는 프로젝트에서도 FoundationDI가 컴파일되게 한다. DI 없는 프로젝트는 서비스를 공개 생성 메서드로 직접 만들어 쓴다.

**Architecture:**
- 등록 메서드 안의 조립 로직을 코어의 공개 `Create(...)`로 옮긴다.
- 그다음 Reflex 등록·리졸버·부트스트랩을 신규 옵셔널 어셈블리 `FoundationDI.Reflex`(`FOUNDATIONDI_REFLEX`)로 옮긴다.
- 씬 컴포넌트는 `IServiceResolverReceiver`를 구현하고, `[Inject]`만 `#if`로 남긴다.

**Tech Stack:** Unity 6000.3, Reflex 14.3.1(옵셔널), NUnit + NSubstitute, UnityMCP(`run_tests`, `read_console`)

**Spec:** `docs/superpowers/specs/2026-12-09-reflex-optional-design.md`

## Global Constraints

- 네임스페이스는 모두 `DarkNaku.FoundationDI`다. 어셈블리를 옮겨도 바꾸지 않는다. 기존 `builder.RegisterXxx(...)` 호출이 수정 없이 컴파일돼야 한다.
- 심볼은 `FOUNDATIONDI_REFLEX` 하나를 두 경로로 켠다.
  - 주 경로: Reflex를 쓰는 asmdef마다 `versionDefines` `{ "name": "com.gustavopsantos.reflex", "expression": "1.0.0", "define": "FOUNDATIONDI_REFLEX" }`.
  - 보조 경로: `SdkDefineTable` 항목.
- 코어 `FoundationDI` 어셈블리에서 `#if FOUNDATIONDI_REFLEX` 밖에 Reflex 타입이 남으면 안 된다.
- 생성 메서드의 반환 형식은 인터페이스다. 선택 의존은 null 허용 인자로 받는다. 기존 등록이 하던 폴백과 경고·에러 로그 문구는 그대로 옮긴다.
- 설정이 null이면 기존 에러 로그를 남기고 null을 반환한다. 등록은 null이면 바인딩하지 않는다.
- TDD로 진행한다. 테스트 이름은 한국어 의도의 `should~` 형식이다. 커밋 제목은 `[STRUCTURAL]`/`[BEHAVIORAL]`로 시작하고, 둘을 섞지 않는다. 커밋 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`를 붙인다.
- 컴파일과 테스트는 UnityMCP로만 한다. 스크립트를 고친 뒤에는 `read_console`로 에러를 먼저 보고, `isCompiling == false`를 확인한 뒤 `run_tests`를 돌린다. 매 단계 EditMode 전체를 돌리고, PlayMode는 해당 태스크에서 돌린다.
- 테스트 파일은 Write로 통째로 고친다(메모리 규칙).
- 패키지 버전은 0.26.0이다.

## Review Focus

1. **Reflex 사용자 업그레이드**: 호스트 `Assets/Scripts/Installers/RootInstaller.cs`·`SceneInstaller.cs`가 한 줄도 고치지 않은 채 컴파일되고, Play 모드에서 UI·사운드·광고가 이전처럼 뜬다. 이것은 Task 6 Step 5에서 확인한다.
2. **Reflex 없는 프로젝트의 컴파일**: 심볼이 꺼진 상태에서 `FoundationDI`·`FoundationDI.Editor`·코어 테스트 어셈블리에 에러가 없어야 한다. 이것은 Task 7에서 확인한다.
3. **같은 리졸버로 두 번 오는 `Construct`**: Reflex 씬 주입 뒤 사용자가 다시 `InjectGameObject`를 불러도, MusicZone은 음악을 두 번 시작하지 않고 Tutorial 계열은 두 번 등록하지 않는다. 이것은 Task 4의 테스트로 확인한다.
4. **`ServiceCollectionResolver.Add`의 같은 타입 재등록**: 마지막 값으로 교체된다. 예외가 나지 않는다. 이것은 Task 1의 테스트로 확인한다.
5. **디스패처 펌프 중복**: 손 조립에서 서비스 여러 개가 디스패처를 생략해도 러너 GameObject가 하나뿐이어야 한다. 이것은 Task 1(`Shared` 동일 인스턴스)에서 확인한다.

---

### Task 1: DI 없는 리졸버·receiver·공유 디스패처 [BEHAVIORAL]

**Files:**
- Create: `Runtime/DI/IServiceResolverReceiver.cs`
- Create: `Runtime/DI/ServiceCollectionResolver.cs`
- Create: `Runtime/Common/SharedMainThreadDispatcher.cs`
- Modify: `Runtime/DI/IServiceResolver.cs`. 문서 주석의 "구현은 ReflexServiceResolver 하나뿐" 문장을 두 구현(Reflex / ServiceCollectionResolver)으로 고친다.
- Test: `Tests/ServiceCollectionResolverTest.cs`, `Tests/SharedMainThreadDispatcherTest.cs`

(아래 경로는 모두 `Assets/FoundationDI/` 기준이다.)

**Interfaces:**
- Produces:
  - `public interface IServiceResolverReceiver { void Construct(IServiceResolver resolver); }`
  - `public sealed class ServiceCollectionResolver : IServiceResolver`
    - `public ServiceCollectionResolver Add<T>(T instance)`: 체이닝한다. null이면 `ArgumentNullException`을 던진다. 같은 `T`를 다시 넣으면 교체한다.
    - `Resolve<T>()`: 없으면 `InvalidOperationException`을 던지고, 메시지에 `typeof(T).Name`을 넣는다.
    - `TryResolve<T>(out T)`
    - `Inject(object target)`: receiver면 `Construct(this)`, 아니면 아무것도 하지 않는다.
    - `InjectGameObject(GameObject target)`: `GetComponentsInChildren<IServiceResolverReceiver>(true)` 각각에 `Construct(this)`를 부른다. null이면 무시한다.
  - `public static class SharedMainThreadDispatcher`
    - `public static IAdDispatcher Instance { get; }`: 처음 접근할 때 `Factory()`로 만들고 이후 같은 인스턴스를 돌려준다.
    - `internal static Func<IAdDispatcher> Factory = () => new UnityAdDispatcher();`
    - `internal static void ResetForTests()`

- [ ] **Step 1: 실패하는 테스트 작성** (`ServiceCollectionResolverTest`)
  - `shouldResolveAddedInstance`: `Add<IMessageService>(m)` 뒤 `Resolve<IMessageService>()`가 `m`과 Same이다.
  - `shouldThrowWithTypeNameWhenResolvingMissing`: `InvalidOperationException`이 나고 메시지에 "IMessageService"가 들어 있다.
  - `shouldReturnFalseFromTryResolveWhenMissing`
  - `shouldReplaceWhenAddingSameTypeTwice`: 두 번째 값이 해석된다.
  - `shouldThrowWhenAddingNull`
  - `shouldCallConstructOnReceiverWhenInjecting`: NSubstitute `IServiceResolverReceiver`로 `Received(1).Construct(resolver)`를 확인한다.
  - `shouldIgnoreNonReceiverWhenInjecting`: `Inject(new object())`가 던지지 않는다.
  - `shouldConstructInactiveChildReceiversWhenInjectingGameObject`: 비활성 자식에 붙인 테스트용 `MonoBehaviour, IServiceResolverReceiver`가 리졸버를 받는다. 테스트 파일 안에 private 클래스를 둔다.
- [ ] **Step 2: EditMode 실행 → 컴파일 실패(타입 없음) 확인**
- [ ] **Step 3: 세 타입 구현**
- [ ] **Step 4: 실패하는 테스트 작성** (`SharedMainThreadDispatcherTest`, SetUp/TearDown에서 `ResetForTests`, `Factory`를 대역으로 교체)
  - `shouldReturnSameInstanceOnRepeatedAccess`
  - `shouldCreateWithFactoryOnlyOnce`: 호출 횟수가 1이다.
- [ ] **Step 5: 구현 → EditMode 전체 통과 확인**
- [ ] **Step 6: 커밋** `[BEHAVIORAL] DI 없이 쓸 리졸버·receiver·공유 디스패처를 추가한다`

---

### Task 2: 설정 기반 서비스의 공개 생성 메서드 [BEHAVIORAL]

등록 메서드의 조립 로직을 `Create`로 옮기고, 등록은 `Create`를 부르게 바꾼다. 등록 파일은 아직 코어에 둔다. 옮기는 일은 Task 5에서 한다.

**Files:**
- Modify (`Create` 추가):
  - `Runtime/Services/AdService/AdService.cs`
  - `Runtime/Services/AnalyticsService/AnalyticsService.cs`
  - `Runtime/Services/ConsentService/ConsentService.cs`
  - `Runtime/Services/LocalNotificationService/LocalNotificationService.cs`
  - `Runtime/Services/ReviewService/ReviewService.cs`
  - `Runtime/Services/AppUpdateService/AppUpdateService.cs`
  - `Runtime/Services/ResourceService/ResourceService.cs`
- Create: `Runtime/Services/ResourceService/ResourceBackend.cs`. 등록 파일의 enum을 그대로 옮긴다.
- Modify (위 서비스들의 `*Registration.cs`): 각 팩토리 람다를 컨테이너에서 꺼낸 값으로 `Create`를 부르는 한 줄로 줄인다.
  - `AttachStateReporter`/`ResolveConsent`/`CreatePrompt`/`CreateOptions`는 `Create` 쪽으로 옮긴다.
  - 컨테이너 조회는 `HasBinding ? Resolve : null`만 남긴다.
- Test: `Tests/ServiceFactoryTest.cs`(신규). 기존 `*RegistrationTest`는 그대로 통과해야 한다.

**Interfaces:**
- Consumes: `SharedMainThreadDispatcher.Instance`(Task 1)
- Produces (모두 `public static`):
  - `AdService.Create(AdServiceSettings settings, IConsentService consent = null, IAnalyticsService analytics = null, IAdDispatcher dispatcher = null, IAdRemovalStorage removalStorage = null) : IAdService`
    - dispatcher가 null이면 `SharedMainThreadDispatcher.Instance`, storage가 null이면 `new PlayerPrefsAdRemovalStorage()`, provider는 `new AdProviderFactory(dispatcher).Create(...)`.
    - consent가 null이면 기존 경고와 함께 `ConsentService.CreateTrackingOnly`.
    - `ReportStateToAnalytics`인데 analytics가 null이면 기존 경고.
  - `AnalyticsService.CreateProviderInitializer(AnalyticsServiceSettings settings) : AnalyticsProviderInitializer`
  - `AnalyticsService.Create(AnalyticsServiceSettings settings, AnalyticsProviderInitializer initializer = null, IConsentService consent = null) : IAnalyticsService`
    - initializer가 null이면 `CreateProviderInitializer(settings)`.
    - `WaitForConsent`인데 consent가 null이면 기존 경고. `WaitForConsent`가 꺼져 있으면 consent를 넘기지 않는다.
  - `ConsentService.Create(ConsentServiceSettings settings, IReadOnlyList<IConsentPrerequisite> prerequisites = null, IPolicyAgreementPrompt prompt = null, IMainThreadDispatcher dispatcher = null, IPolicyAgreementStorage storage = null) : IConsentService`
  - `LocalNotificationService.Create(LocalNotificationServiceSettings settings, IReadOnlyList<ILocalNotificationPlanner> planners = null, ILocalNotificationStorage storage = null, Func<LocalNotificationOptions, LocalNotificationOptions> configureOptions = null) : ILocalNotificationService`
  - `ReviewService.Create(ReviewServiceSettings settings, Func<IMainThreadDispatcher> dispatcher = null) : IReviewService`
    - dispatcher가 null이면 `() => SharedMainThreadDispatcher.Instance`. 지연 해석을 유지한다.
  - `AppUpdateService.Create(AppUpdateServiceSettings settings, Func<IMainThreadDispatcher> dispatcher = null) : IAppUpdateService`: 규칙은 Review와 같다.
  - `ResourceService.Create(ResourceBackend backend = ResourceBackend.Resources) : IResourceService`

- [ ] **Step 1: 실패하는 테스트 작성** (`ServiceFactoryTest`)
  - 설정은 `ScriptableObject.CreateInstance`로 만든다. `LogAssert.Expect`로 로그 문구를 고정한다.
  - `shouldReturnNullAndLogErrorWhenAdSettingsNull`: Ad·Analytics·Consent·LocalNotification·Review·AppUpdate 여섯에 같은 형태로 하나씩 둔다. 기존 에러 문구를 그대로 쓴다.
  - `shouldWarnAndFallBackToTrackingOnlyWhenConsentMissing`: `AdService.Create(settings(ForceDummyInEditor=true), dispatcher: 대역)`에서 경고 문구를 고정하고, 반환값이 null이 아님을 확인한다.
  - `shouldWarnWhenReportStateRequestedWithoutAnalytics`
  - `shouldNotWarnWhenAnalyticsDoesNotWaitForConsent`
  - `shouldPassPrerequisitesToConsentService`: 대역 prerequisite을 넘기고 `RequestAsync` 중에 대기됐는지 본다. 기존 `ConsentServiceRegistrationTest`의 확인 방식을 따른다.
  - `shouldUseGivenPlannersForLocalNotification`
  - `shouldNotResolveDispatcherUntilReviewStoreCreated`: 넘긴 `Func`의 호출 횟수가 `Create` 직후에는 0이다.
  - `shouldCreateResourceServiceForEachBackend`: Resources와 Addressables 모두 null이 아니다.
  - 디스패처를 넘기지 않는 경로는 EditMode에서 러너가 던지므로, 모든 테스트가 대역 디스패처를 넘긴다.
- [ ] **Step 2: EditMode 실행 → 컴파일 실패 확인**
- [ ] **Step 3: `Create` 구현 후 등록을 `Create` 호출로 교체**
- [ ] **Step 4: EditMode 전체 통과 확인.** `AdServiceRegistrationTest`·`AnalyticsServiceRegistrationTest`·`ConsentServiceRegistrationTest`·`LocalNotificationServiceRegistrationTest`·`ReviewServiceTest`·`AppUpdateServiceRegistrationTest`·`ResourceServiceRegistrationTest` 포함.
- [ ] **Step 5: 커밋** `[BEHAVIORAL] 설정 기반 서비스를 등록 없이 만들 수 있는 Create를 연다`

---

### Task 3: UINavigator·IAP·OneStore 생성 메서드 [BEHAVIORAL]

**Files:**
- Modify: `Runtime/Managers/UINavigator/UINavigator.cs`(`Create` 추가, 등록이 `Create` 호출), `Runtime/Managers/UINavigator/Controllers/UIInstanceFactory.cs`
- Modify: `Runtime/Services/IAPService/IAPService.cs`, `Runtime/Services/IAPService/IAPServiceRegistration.cs`
- Modify: `Runtime/Services/IAPService/OneStore/OneStoreIAPService.cs`, `Runtime/Services/IAPService/OneStore/OneStoreIAPServiceRegistration.cs`
- Test:
  - `Tests/Editor/UINavigator/UIInstanceFactoryTests.cs`(추가)
  - `Tests/Runtime/UINavigator/UINavigatorFactoryTests.cs`(신규)
  - `Tests/UnityIAP/IAPServiceRegistrationTest.cs`·`Tests/OneStore/OneStoreIAPServiceRegistrationTest.cs`: seam 이름을 바꾼다.
  - `Tests/UnityIAP/IAPServiceFactoryTest.cs`(신규)

**Interfaces:**
- Produces:
  - `UINavigator.Create(UINavigatorSettings settings, IResourceService resource, IServiceResolver resolver = null) : IUINavigator`
    - resource가 null이면 `ArgumentNullException`을 던진다. 생성자는 `internal`로 유지한다.
  - `UIInstanceFactory`: `_resolver`가 null이면 `CreatePresenter`가 `Inject`를 건너뛴다.
  - `IAPService.Create(IAPServiceOptions options = null, IIAPFulfillment fulfillment = null, IReceiptValidator validator = null, IAsyncReceiptValidator asyncValidator = null, IEntitlementStorage entitlements = null, Func<IMainThreadDispatcher> dispatcher = null) : IIAPService`
    - 테스트 seam `IAPServiceRegistration.ServiceFactory`를 `IAPService.Factory`(`internal static Func<IAPServiceDependencies, IIAPService>`)로 옮긴다.
    - dispatcher가 null이면 `() => SharedMainThreadDispatcher.Instance`. 나머지 null 폴백은 기존 생성자가 이미 한다.
  - `OneStoreIAPService.Create(string licenseKey, IAPServiceOptions options = null, IIAPFulfillment fulfillment = null, IReceiptValidator validator = null, IAsyncReceiptValidator asyncValidator = null, IEntitlementStorage entitlements = null, Func<IMainThreadDispatcher> dispatcher = null) : IIAPService`
    - seam은 `OneStoreIAPService.Factory`(`internal static Func<string, IAPServiceDependencies, IIAPService>`)다.
    - validator 기본값은 `OneStoreReceiptValidator`다. 빈 licenseKey 에러 로그도 `Create`로 옮긴다.

- [ ] **Step 1: 실패하는 테스트 작성**
  - `UIInstanceFactoryTests.shouldCreatePresenterWithoutResolver`: `new UIInstanceFactory(null)`로 프레젠터를 만들 때 던지지 않는다.
  - `UINavigatorFactoryTests.shouldShowPageWithoutDIContainer`(PlayMode, `AwaitableTest.Run`)
    - `UINavigator.Create(settings, resource)`로 만든다. 기존 `UINavigatorFlowTests`의 설정·프리팹 준비 방식을 따른다.
    - `Page<T>()` 뒤 페이지가 표시되는지 확인한다.
  - `UINavigatorFactoryTests.shouldConstructReceiverPresenterWithGivenResolver`: receiver를 구현한 테스트 프레젠터가 `ServiceCollectionResolver`를 받는다.
  - `IAPServiceFactoryTest.shouldPassGivenDependenciesToFactory`: `IAPService.Factory`를 대역으로 바꾸고, 넘긴 fulfillment/options가 그대로 실려 오는지 확인한다.
  - OneStore도 같은 형태로 하나 둔다(`Tests/OneStore/`).
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: 구현, 등록 교체, 기존 등록 테스트의 seam 참조를 새 이름으로 교체**
- [ ] **Step 4: EditMode 전체 + PlayMode `FoundationDI.Tests.Runtime` 통과 확인**
- [ ] **Step 5: 커밋** `[BEHAVIORAL] UINavigator·IAP·원스토어를 등록 없이 만들 수 있는 Create를 연다`

---

### Task 4: 씬 컴포넌트를 receiver로, 늦은·중복 Construct 처리 [BEHAVIORAL]

**Files:**
- Modify:
  - `Runtime/Components/UIButton.cs`
  - `Runtime/Services/SoundService/Components/MusicZone.cs`
  - `Runtime/Services/SoundService/Components/OutputVolumeSlider.cs`
  - `Runtime/Managers/TutorialManager/Targets/TutorialTarget.cs`
  - `Runtime/Managers/TutorialManager/Authoring/TutorialSequenceBehaviour.cs`
- Test:
  - `Tests/MusicZoneLateConstructTest.cs`(신규)
  - `Tests/OutputVolumeSliderLateConstructTest.cs`(신규)
  - `Tests/TutorialTargetConstructTest.cs`(신규, 두 Tutorial 컴포넌트)

**Interfaces:**
- Consumes: `IServiceResolverReceiver`, `ServiceCollectionResolver`(Task 1)
- Produces: 다섯 컴포넌트 모두 `IServiceResolverReceiver`를 구현한다. `Construct` 시그니처는 그대로다.

현재 동작은 이렇다.
- TutorialTarget·TutorialSequenceBehaviour는 이미 `Update` 폴링으로 늦은 주입을 견딘다. 이 둘은 receiver 구현 + 중복 등록 없음 테스트만 추가한다.
- MusicZone은 `Start`에서 서비스가 없으면 에러를 찍고 `enabled = false`로 끝난다.
- OutputVolumeSlider는 `Start`에서 에러 후 반환한다.

바꿀 동작은 이렇다.
- 두 컴포넌트는 `Start`를 이미 지났다는 플래그(`_hasStarted`)를 둔다.
- `Start` 시점에 서비스가 없으면 **경고**로 낮춰 "Construct를 기다린다"고 남긴다. MusicZone은 `enabled = false`를 유지한다.
- 그 뒤 `Construct`가 서비스를 주면 시작 로직(`BeginPlayback()` / `ApplySavedVolume()`로 추출)을 실행하고, MusicZone은 `enabled = true`로 되돌린다.
- 이미 시작 로직을 실행한 뒤 다시 오는 `Construct`는 서비스 참조만 갱신하고 시작 로직을 다시 돌리지 않는다.
- 로직은 `internal` 메서드로 열어, 프레임 펌프 없이 EditMode에서 `Start` 대신 부를 수 있게 한다. UIScaleButton의 `Tick`과 같은 방식이다(예: `internal void RunStartForTests()`, 이름은 구현자가 정한다).

- [ ] **Step 1: 실패하는 테스트 작성**
  - `shouldStartMusicWhenConstructedAfterStart`: Start 대역 실행 → `Construct(new ServiceCollectionResolver().Add<ISoundService>(sub))` → `sub.Received(1).CreateMusic(...)`(재생 모드는 Music), `enabled == true`.
  - `shouldNotStartMusicTwiceWhenConstructedTwice`: Construct를 두 번 → `Received(1)`.
  - `shouldApplySavedVolumeWhenConstructedAfterStart`(OutputVolumeSlider): 기존 `SetLastSavedVolume`이 부르는 `ISoundService` 메서드가 1회 호출된다.
  - `shouldRegisterTargetOnceWhenConstructedTwice`(TutorialTarget): `ITutorialTargetRegistry.Received(1).Register(key, transform)`.
  - `shouldRegisterSequenceOnceWhenConstructedTwice`(TutorialSequenceBehaviour)
  - `shouldBeServiceResolverReceiver`: 다섯 타입 모두 `IServiceResolverReceiver`인지 확인한다(TestCase 다섯).
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: 구현**
- [ ] **Step 4: EditMode 전체 통과 확인**
- [ ] **Step 5: 커밋** `[BEHAVIORAL] 씬 컴포넌트가 늦게 오거나 두 번 오는 Construct를 견딘다`

---

### Task 5: Reflex 연결부를 `FoundationDI.Reflex`로 분리 [STRUCTURAL]

동작은 바꾸지 않는다. 파일 이동, asmdef 구성, `#if`만 한다.

**Files:**
- Create: `Runtime/DI/Reflex/FoundationDI.Reflex.asmdef`
  - `references: ["FoundationDI", "Reflex"]`, `defineConstraints: ["FOUNDATIONDI_REFLEX"]`, `autoReferenced: true`, versionDefines(Global Constraints).
- Create: `Runtime/DI/Reflex/AssemblyInfo.cs`: `[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]`, `InternalsVisibleTo("FoundationDI.Reflex.Tests")`.
- Move (`git mv`, `.meta` 포함) → `Runtime/DI/Reflex/`:
  - `ReflexServiceResolver.cs`, `ServiceResolverBootstrap.cs`, `MainThreadDispatcherRegistration.cs`
  - Ad·Analytics·AppUpdate·Consent·LocalNotification·Message·Resource·Review·Sound `*Registration.cs`
  - `TutorialManagerRegistration.cs`
- Extract & move: 다음 클래스를 같은 이름의 새 파일로 떼어 `Runtime/DI/Reflex/`에 둔다.
  - `HapticServiceRegistration`(`HapticService.cs` 안), `InitializeServiceRegistration`(`InitializeService.cs` 안)
  - `UINavigatorRegistration`(`UINavigator.cs` 안), `PoolManagerRegistration`(`PoolManager.cs` 안)
  - Haptic 등록은 `RegisterFactory<IHapticService>(_ => new HapticService(), Lifetime.Singleton, Resolution.Lazy)`로 바꾼다.
  - MainThreadDispatcher 등록은 `RegisterFactory(_ => new UnityAdDispatcher(), new[] { typeof(IAdDispatcher), typeof(IMainThreadDispatcher) }, ...)`로 바꾼다.
- Modify:
  - `UnityAdDispatcher.cs`·`HapticService.cs`: `[ReflexConstructor]`와 `using Reflex.*`를 제거한다.
  - `ReflexServiceResolver`가 코어 `internal`을 쓰면 컴파일 에러로 드러난다. 그때는 해당 멤버를 공개 API로 대체한다. 코어에 `InternalsVisibleTo("FoundationDI.Reflex")`를 **추가하지 않는다**(설계상 같은 경로 보장).
  - 컴포넌트 5종: `using Reflex.Attributes;`와 `[Inject]`를 `#if FOUNDATIONDI_REFLEX`로 감싼다.
  - `Runtime/FoundationDI.asmdef`: Reflex 참조는 유지하고 versionDefines에 `FOUNDATIONDI_REFLEX` 항목을 추가한다.
  - `IAPServiceRegistration.cs`·`OneStoreIAPServiceRegistration.cs`: 파일 전체를 `#if FOUNDATIONDI_REFLEX`로 감싼다. `FoundationDI.UnityIAP.asmdef`·`FoundationDI.OneStore.asmdef`에 versionDefines를 추가한다.
  - `Editor/SdkDefines/SdkDefineTable.cs`: 맨 앞에 `new SdkDefineEntry("FOUNDATIONDI_REFLEX", "Reflex", "Reflex", "FoundationDI.Reflex", new[] { "Reflex" })`를 추가하고, 이유 주석을 단다(Assets 직접 설치 + link.xml).

- [ ] **Step 1: 이동·asmdef·`#if` 적용**
- [ ] **Step 2: `read_console`로 에러 0 확인** (호스트 `Assets/Scripts` 포함)
- [ ] **Step 3: Reflex 의존 확인**: `grep -rn "using Reflex" Assets/FoundationDI/Runtime | grep -v "Runtime/DI/Reflex/"`의 결과가 컴포넌트 5종(전부 `#if` 안)과 IAP·OneStore 등록 둘뿐이다.
- [ ] **Step 4: EditMode 전체 통과 확인** (`FoundationDILinkXmlTest`가 새 항목을 asmdef와 대조한다)
- [ ] **Step 5: 커밋** `[STRUCTURAL] Reflex 연결부를 옵셔널 어셈블리 FoundationDI.Reflex로 옮긴다`

---

### Task 6: 테스트 어셈블리 분리 [STRUCTURAL]

**Files:**
- Create: `Tests/Reflex/FoundationDI.Reflex.Tests.asmdef`
  - EditMode, `includePlatforms: ["Editor"]`
  - references: `FoundationDI`, `FoundationDI.Reflex`, `FoundationDI.TestSupport`, `Reflex`, TestRunner 둘. `FoundationDI.Tests`와 같은 GUID 참조도 넣는다.
  - `overrideReferences: true`, precompiled 셋, `defineConstraints: ["UNITY_INCLUDE_TESTS", "FOUNDATIONDI_REFLEX"]`, versionDefines.
- Create: `Tests/Reflex/Runtime/FoundationDI.Reflex.Tests.Runtime.asmdef`(PlayMode, 같은 구성)
- Modify: `Runtime/AssemblyInfo.cs`에 `InternalsVisibleTo("FoundationDI.Reflex.Tests")`·`("FoundationDI.Reflex.Tests.Runtime")`를 추가한다. 테스트 접근용이다.
- **옮긴다** (Reflex 동작 자체를 검증하는 파일, `git mv`):
  - `Tests/ServiceResolverTest.cs`, `Tests/ServiceResolverBootstrapTests.cs`, `Tests/MainThreadDispatcherRegistrationTest.cs`
  - 모든 `Tests/*RegistrationTest.cs`(Ad, Analytics, AppUpdate, Consent, LocalNotification, Resource, Sound, TutorialManager)
  - `Tests/Editor/UINavigator/DIRegistrationTests.cs`, `Tests/Runtime/TutorialManagerSmokeTests.cs`
  - `Tests/UnityIAP/IAPServiceRegistrationTest.cs`, `Tests/OneStore/OneStoreIAPServiceRegistrationTest.cs`
    - 이 둘은 각자 어셈블리에 두고 파일 전체를 `#if FOUNDATIONDI_REFLEX`로 감싼다. 해당 test asmdef에 versionDefines를 추가한다.
- **나눈다** (일부 테스트만 컨테이너를 쓰는 파일): `MessageServiceTest`·`HapticServiceTest`·`ReviewServiceTest`·`AnalyticsProviderSettingsTest`·`AnalyticsProviderInitializerTest`의 컨테이너 사용 테스트를 `Tests/Reflex/<원래이름>ReflexTest.cs`로 옮긴다. 이름은 그대로 둔다.
- **손 조립으로 바꾼다** (Reflex가 테스트 편의일 뿐인 파일):
  - `UIButtonTest`: `new ReflexServiceResolver(container)` → `new ServiceCollectionResolver()`
  - `PoolManagerTest`, `UIScaleButtonTest`, `UISwapButtonTest`
  - `Tests/Runtime/UINavigator/*.cs`(using만 있는 파일은 using 제거)
  - `UINavigatorViewInjectionTests`가 실제로 Reflex 주입을 검증하면 Reflex.Tests.Runtime으로 옮긴다. 구현자가 파일을 열어 판단한다.
- Modify: `Tests/FoundationDI.Tests.asmdef`, `Tests/Runtime/FoundationDI.Tests.Runtime.asmdef`, `Tests/Editor/FoundationDI.Tests.Editor.asmdef`에서 `"Reflex"` 참조를 제거한다.

- [ ] **Step 1: 이동·분할·치환**
- [ ] **Step 2: `read_console` 에러 0 확인**
- [ ] **Step 3: 테스트 수 대조**: 작업 전 EditMode+PlayMode 전체 테스트 수를 기록해 두고, 작업 후 합이 같은지 확인한다.
- [ ] **Step 4: EditMode + PlayMode 전체 통과 확인**
- [ ] **Step 5: 호스트 Play 확인**: `Assets/Scenes`의 테스트 허브 씬을 Play한다. 콘솔에 에러가 없고 UI 페이지가 뜨는지 본다(Review Focus 1).
- [ ] **Step 6: 커밋** `[STRUCTURAL] Reflex를 쓰는 테스트를 FoundationDI.Reflex.Tests로 분리한다`

---

### Task 7: Reflex 없는 컴파일 검증 (커밋 없음)

- [ ] **Step 1: Reflex를 임시로 제거한다.** `Packages/manifest.json`에서 `com.gustavopsantos.reflex` 줄을 지우고 `refresh_unity`를 실행한다.
- [ ] **Step 2: `read_console` 확인.** 에러는 `Assets/Scripts/`(호스트 인스톨러·스모크 테스트)에서만 나야 한다. `Assets/FoundationDI/` 아래 파일에서 에러가 나면 원인을 고치고, 해당 태스크 성격에 맞는 커밋으로 남긴다.
  - `Assets/Scripts/`·`Assets/Prefabs/RootScope.prefab`의 Reflex 의존은 호스트 몫이라 고치지 않는다.
- [ ] **Step 3: manifest를 `git checkout Packages/manifest.json Packages/packages-lock.json`으로 되돌리고 `refresh_unity` → 에러 0 확인**

---

### Task 8: 샘플·문서·버전 [STRUCTURAL]

**Files:**
- Modify: `Samples~` 아래에서 Reflex 타입을 쓰는 `.cs`를 찾고(`grep -rl Reflex Samples~`), 그 파일과 그 타입에 의존하는 같은 샘플의 스크립트 전체를 `#if FOUNDATIONDI_REFLEX` … `#endif`로 감싼다.
- Modify: `Assets/FoundationDI/README.md`
  - 설치 절: Reflex가 선택 사항이 됐다는 점.
  - 신규 "Reflex 없이 쓰기" 절: `ServiceCollectionResolver` 예시, `InjectGameObject` 호출 위치, 디스패처 공유.
  - 마이그레이션: 자기 asmdef에서 `FoundationDI`를 참조하는 프로젝트는 `FoundationDI.Reflex`를 추가한다.
- Modify: 각 서비스 README(`Runtime/Services/*/README.md`, `Runtime/Managers/*/README.md`)에 `Create` 한 줄 예시를 추가한다.
- Modify: `CLAUDE.md`
  - 프로젝트 개요의 "Reflex를 코어로"를 "Reflex는 옵셔널"로 고친다.
  - DI 절에 `FoundationDI.Reflex` 어셈블리, versionDefines 이유(업그레이드 교착·WebGL), `Create` 규칙, receiver를 적는다.
  - 서비스 작성 규약의 등록 위치를 `Runtime/DI/Reflex/`로 고친다.
- Modify: `Assets/FoundationDI/package.json`의 version을 `0.26.0`으로 올린다.
- [ ] **Step 1: 수정**
- [ ] **Step 2: `read_console` 에러 0, EditMode 전체 통과 확인**
- [ ] **Step 3: 커밋** `[STRUCTURAL] 0.26.0 문서를 갱신하고 버전을 올린다`
