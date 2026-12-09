# Reflex 옵셔널화 설계

날짜: 2026-12-09 · 대상 버전: 0.26.0 · 브랜치: `feature/reflex-optional`

## 의도

지금은 코어 어셈블리 `FoundationDI`가 Reflex를 직접 참조한다. 그래서 Reflex가 없는 프로젝트에서는 패키지 전체가 컴파일되지 않는다.
이걸 Firebase·Unity IAP 같은 다른 SDK처럼 **스크립팅 심볼(`FOUNDATIONDI_REFLEX`)로 켜고 끄게** 바꾼다.
그러면 DI 프레임워크를 쓰지 않는 프로젝트도 필요한 서비스만 골라 쓸 수 있다.

**Reflex를 쓰지 않는 프로젝트는 서비스 인스턴스를 직접 만들어 쓴다.** 정적 서비스 로케이터나 자체 컨테이너는 만들지 않는다.

## 목표

- Reflex가 없는 프로젝트에서 코어 `FoundationDI`와 그 위의 옵셔널 어셈블리가 컴파일 에러 없이 들어간다.
- 등록 메서드로 만들던 모든 서비스·매니저를 Reflex 없이 공개 API로 만들 수 있다.
  예: `AdService.Create(settings, ...)`, `UINavigator.Create(settings, resource, ...)`.
- Reflex가 있는 프로젝트에서는 아무것도 바뀌지 않는다. `builder.RegisterXxx(...)` 호출이 같은 네임스페이스에서 그대로 컴파일되고 동작도 같다.
- 심볼은 기존 `SdkDefineTable`·`SdkDefineSynchronizer`가 자동으로 켜고 끈다.

## 비목표

- 다른 DI 프레임워크(VContainer·Zenject) 지원.
- DI 없는 프로젝트를 위한 전역 접근점(싱글턴·정적 로케이터).
- 샘플(`Samples~`)을 DI 없는 버전으로 다시 쓰는 일.

## 안티목표 (기술적으로 돌아가도 실패로 보는 것)

- Reflex 등록과 손 조립이 **서로 다른 조립 로직을 갖는 것.** 두 경로가 갈라지면 한쪽에만 고친 버그가 생긴다.
- Reflex 사용 프로젝트가 업그레이드 후 코드를 고쳐야 하는 것.
  예외는 하나뿐이다. 자기 asmdef에서 `FoundationDI`를 참조하던 프로젝트는 `FoundationDI.Reflex` 참조를 추가해야 하며, 이를 문서에 적는다.
- 서비스가 주입 없이 **조용히 잘못 동작하는 것.** 예를 들어 필수 의존이 null인데 경고 없이 넘어가는 경우다.

## 제약

- Reflex의 `[Inject]`/`[ReflexConstructor]`는 Reflex 어셈블리의 속성이다. Reflex는 자기 속성만 인식한다.
  그래서 씬 컴포넌트의 `[Inject]` 한 줄은 코어 안에 `#if FOUNDATIONDI_REFLEX`로 남을 수밖에 없다.
  코어 asmdef는 Reflex를 계속 참조하되, 없으면 Unity가 무시한다(Input System과 같은 방식).
- 옵셔널 어셈블리는 코어가 참조할 수 없다(순환 참조). IL2CPP 보존은 `SdkDefineTable` 한 줄이 링커 표까지 채운다.
- Reflex는 public 생성자만 본다. 지금 `[ReflexConstructor]`를 붙인 이유도 그것이다.
  등록이 전부 팩토리(`RegisterFactory`)로 바뀌면 이 속성은 필요 없어진다.
- TDD + Tidy First 규칙을 따른다. 파일 이동(구조)과 새 생성 API(행동)는 커밋을 나눈다.

## 접근법

| 안 | 내용 | 트레이드오프 |
|---|---|---|
| **A. 옵셔널 어셈블리 `FoundationDI.Reflex` (채택)** | 코어는 공개 생성 메서드를 갖고, Reflex 등록은 별도 어셈블리의 얇은 껍데기가 된다 | Reflex 쪽이 `internal`에 손댈 수 없다. 그래서 DI 없는 사용자가 쓰는 API와 Reflex 등록이 같은 경로라는 것이 구조로 보장된다. 대신 파일 이동이 많다 |
| B. 한 어셈블리 + `#if` | 등록 파일들을 `#if FOUNDATIONDI_REFLEX`로 감싼다 | 변경량은 적다. 하지만 `#if`가 20여 파일에 흩어지고, 손 조립 API가 갈라져도 컴파일러가 못 잡는다 |

사용자가 A를 골랐다(2026-12-09).

## 설계

### 1. 어셈블리 구성

- **`FoundationDI`(코어)**: Reflex 타입을 쓰는 코드는 씬 컴포넌트 5종의 `[Inject]` 속성뿐이며, 모두 `#if FOUNDATIONDI_REFLEX` 안에 있다.
  `using Reflex.*`를 쓰는 다른 파일은 없다.
- **`FoundationDI.Reflex`(신규)**: 경로는 `Runtime/DI/Reflex/`다.
  - 설정: `defineConstraints: [FOUNDATIONDI_REFLEX]`, `autoReferenced: true`, 참조는 `FoundationDI`·`Reflex`.
  - 내용: `ReflexServiceResolver`, `ServiceResolverBootstrap`, 그리고 코어 서비스의 `XxxRegistration` 확장 메서드 전부. 대상은 Message, Sound, Ad, Analytics, Consent, LocalNotification, Review, AppUpdate, Resource, Haptic, Initialize, MainThreadDispatcher, PoolManager, TutorialManager, UINavigator다.
  - 네임스페이스는 `DarkNaku.FoundationDI` 그대로 둔다.
- **`FoundationDI.UnityIAP`·`FoundationDI.OneStore`**: 등록 메서드를 그 어셈블리 안에 `#if FOUNDATIONDI_REFLEX`로 남기고, 각 asmdef에 Reflex 참조를 추가한다(없으면 무시된다).
  `FoundationDI.Reflex`는 이 옵셔널 어셈블리들을 참조할 수 없기 때문이다. 어셈블리를 더 쪼개지 않는다(빌더 판단).
- **심볼은 두 경로로 켠다(빌더 판단, 검토 반영).**
  1. **주 경로는 asmdef `versionDefines`다.** `com.gustavopsantos.reflex` → `FOUNDATIONDI_REFLEX`를 Reflex를 쓰는 모든 asmdef에 넣는다. 대상은 코어, `FoundationDI.Reflex`, UnityIAP, OneStore, Reflex 테스트 어셈블리다.
     - 이유가 둘이다. 첫째, `SdkDefineSynchronizer`는 Android·iOS·Standalone만 관리해 WebGL 등에서 빠진다.
     - 둘째, **업그레이드 교착**을 피해야 한다. 업그레이드 직후 심볼이 없으면 사용자 `RootInstaller`가 컴파일 에러를 내고, 컴파일 에러가 있으면 도메인 리로드가 없어 동기화기가 끝내 돌지 않을 수 있다.
     - versionDefines는 패키지 존재만으로 즉시 켜진다. defineConstraints는 같은 asmdef의 versionDefines 심볼을 본다.
  2. **보조로 `SdkDefineTable`에도 한 줄을 넣는다.**
     - 내용: `FOUNDATIONDI_REFLEX` / 마커 `Reflex` / `"Reflex"` / 어댑터 `FoundationDI.Reflex` / 보존 `{ "Reflex" }`.
     - link.xml 보존을 채우고, `Assets/`에 직접 설치한 Reflex(UPM이 아니라 versionDefines가 못 잡는 경우)도 전역 심볼로 켠다. 두 경로가 같은 심볼을 정의해도 무해하다.
     - Reflex는 생성자를 리플렉션으로 찾으므로 어셈블리를 통째로 보존한다.

### 2. 손 조립 API (코어)

등록 메서드 안에 있던 조립 로직을 코어의 **공개 정적 생성 메서드**로 옮긴다. Reflex 등록은 컨테이너에서 의존을 꺼내 이 메서드에 넘기기만 한다.

규칙은 다음과 같다.

- 이름은 `XxxService.Create(...)`이고, 반환 형식은 인터페이스(`IXxxService`)다.
  이미 public 생성자만으로 충분한 서비스(Message, Haptic, Sound, Tutorial 계열)는 새 메서드를 만들지 않고 생성자를 그대로 쓴다.
- **선택 의존은 null 허용 인자로 받는다.** 등록에서 `HasBinding`으로 고르던 폴백은 생성 메서드 안으로 옮긴다.
  지금의 폴백과 경고 로그도 같이 옮긴다. 예: AdService는 consent가 null이면 ATT만 묻고 경고한다.
- **설정 null 처리도 같다.** 지금 등록은 에러 로그 후 등록을 건너뛴다. 생성 메서드는 같은 에러 로그를 남기고 null을 돌려주며, 등록은 null이면 바인딩하지 않는다.
- **메인 스레드 디스패처**: 디스패처가 필요한 생성 메서드는 `IMainThreadDispatcher dispatcher = null`을 받는다.
  null이면 `MainThreadDispatcher.Shared`를 쓴다. 이것은 처음 접근할 때 만드는 프로세스 단위 기본 인스턴스이고, 러너 GameObject는 하나다.
  Reflex 등록은 자기 싱글턴을 넘기므로 두 펌프가 섞이지 않는다(빌더 판단). 지연 해석이 필요한 곳(Review·AppUpdate·IAP)은 `Func<IMainThreadDispatcher>` 형태를 유지한다.
- **ConsentService 선행 작업**: Reflex는 `container.All<IConsentPrerequisite>()`로 모았다. 손 조립에서는 `prerequisites` 인자로 받는다.
  AnalyticsService를 같이 쓰면 `AnalyticsService.CreateProviderInitializer(settings)`의 결과를 양쪽에 넘긴다.
- **LocalNotificationService planner**도 같다. Reflex는 `All<ILocalNotificationPlanner>()`로 모았고, 손 조립은 인자로 받는다.
- **UINavigator**: 생성자는 `internal`로 둔다. 대신 `UINavigator.Create(settings, resource, resolver = null)`를 연다.
  `UIInstanceFactory`는 resolver가 null이면 프레젠터 주입을 건너뛴다.
- **PoolManager**: 생성자가 이미 public이다. resolver가 null일 때 지금도 `?.`로 건너뛰므로 그대로 둔다.
- **InitializeService**: 생성자가 `IServiceResolver`를 받으므로 그대로 둔다. DI 없는 사용자는 아래 `ServiceCollectionResolver`를 넘긴다.
- **ResourceService**: `ResourceService.Create(ResourceBackend)`를 추가한다. 생성자 `new ResourceService(provider)`도 그대로 둔다.
- **IAP·OneStore**: 지금 등록 안의 `IAPServiceDependencies` 조립과 `ServiceFactory` 테스트 seam을 `IAPService.Create(options, fulfillment, validator, asyncValidator, entitlements, dispatcher)`와 `OneStoreIAPService.Create(licenseKey, ...)`로 옮긴다.
  테스트 seam의 위치도 생성 메서드 쪽으로 옮긴다.

### 3. DI 없는 프로젝트의 리졸버와 씬 컴포넌트

- 코어에 `ServiceCollectionResolver : IServiceResolver`를 추가한다. 이름은 빌더 판단이다.
  - `Add<T>(T instance)`로 직접 만든 인스턴스를 담는다.
  - `Resolve`·`TryResolve`는 담긴 것에서 찾는다.
  - `Inject(object)`는 대상이 `IServiceResolverReceiver`면 `Construct(this)`를 부르고, 아니면 아무것도 하지 않는다. `[Inject]` 멤버는 Reflex 개념이라 다루지 않는다.
    - 이 동작 덕분에 **UINavigator 프레젠터**도 DI 없이 서비스를 받는다. `UIInstanceFactory`가 프레젠터마다 `Inject`를 부르므로, 프레젠터가 receiver를 구현하면 리졸버를 받는다(검토 반영, 빌더 판단).
    - 이것이 없으면 DI 없는 프로젝트의 프레젠터는 `IUINavigator`조차 얻을 수 없다.
  - `InjectGameObject(go)`는 계층(비활성 포함)의 `IServiceResolverReceiver`를 찾아 `Construct(this)`를 부른다.
- 씬 컴포넌트 5종(`UIButton`, `MusicZone`, `OutputVolumeSlider`, `TutorialTarget`, `TutorialSequenceBehaviour`)은 공개 인터페이스 `IServiceResolverReceiver { void Construct(IServiceResolver resolver); }`를 구현한다.
  `[Inject]`는 `#if FOUNDATIONDI_REFLEX` 안에서만 붙는다.
- 결과적으로 이렇게 동작한다.
  - DI 없는 프로젝트가 `resolver.InjectGameObject(씬 루트)`를 부르면 씬 배치 컴포넌트가 서비스를 받는다.
  - PoolManager·UINavigator가 만드는 인스턴스는 그 resolver를 넘겼을 때 자동으로 받는다.
  - 아무것도 넘기지 않으면 지금처럼 서비스 없이 동작한다. 예를 들어 클릭음이 나지 않는다.
- **늦은 `Construct`를 견딘다(검토 반영, 빌더 판단).**
  - Reflex는 모든 `Awake`보다 먼저 주입한다. 반면 손 조립은 대개 부트스트랩의 `Awake`/`Start`에서 `InjectGameObject`를 부르므로, 컴포넌트의 `OnEnable`/`Start`가 이미 지난 뒤에 `Construct`가 온다.
  - 예를 들어 `TutorialTarget`(OnEnable 등록)과 `TutorialSequenceBehaviour`(Start 등록)는 그대로 두면 **경고 없이 등록이 빠진다.** 이것은 안티목표에 해당한다.
  - 그래서 컴포넌트 5종은 `Construct`가 활성화·시작 이후에 와도 그 시점에 등록과 구독을 수행한다. 컴포넌트마다 행동 테스트를 추가한다.
  - 두 번 오는 `Construct`(Reflex 주입 뒤 다시 손 주입)는 중복 등록 없이 처리한다.
- `IServiceResolver` 문서 주석에서 "구현은 ReflexServiceResolver 하나뿐"이라는 문장을 고친다.

### 4. 정리되는 것

- `UnityAdDispatcher`·`HapticService`의 `[ReflexConstructor]`를 제거한다. 등록이 팩토리라 필요 없다.
  HapticService 등록은 `RegisterFactory(_ => new HapticService())`로 바뀐다.

### 5. 테스트

- 코어 테스트 어셈블리(`FoundationDI.Tests`, `FoundationDI.Tests.Runtime`, `FoundationDI.Tests.Editor`)에서 Reflex 참조를 뺀다.
- Reflex 컨테이너를 쓰는 테스트는 신규 **`FoundationDI.Reflex.Tests`**(EditMode, `defineConstraints: [UNITY_INCLUDE_TESTS, FOUNDATIONDI_REFLEX]`)로 옮긴다.
  - 대상: 등록 테스트, `ServiceResolverTest`, `ServiceResolverBootstrapTests`, 뷰 주입 테스트 등.
  - PlayMode 테스트 중 Reflex가 필요한 것은 `FoundationDI.Reflex.Tests.Runtime`으로 옮긴다.
- Reflex를 단지 테스트 편의로 쓰던 테스트는 손 조립 API로 바꿔 코어에 남긴다. 예: `UIButtonTest`가 리졸버를 만들려고 컨테이너를 세우던 경우, UINavigator 흐름 테스트 등.
  옮길지 바꿀지는 파일마다 빌더가 판단한다. 기준은 "Reflex의 동작 자체를 검증하는가"다.
- 새 행동 테스트(한국어 `should~`)는 다음과 같다.
  - 생성 메서드마다: 기존 등록 테스트가 검증하던 배선·폴백을 손 조립으로 같은 수준까지 검증한다.
  - `ServiceCollectionResolver`: Resolve·TryResolve·InjectGameObject가 receiver를 부른다.
  - 등록 메서드: 생성 메서드에 같은 의존을 넘긴다. 기존 등록 테스트가 그대로 통과하면 충족된다.
  - `SdkDefineTable`에 Reflex 항목이 있다. `FoundationDILinkXmlTest`가 asmdef와 대조한다.
- **Reflex 없는 컴파일 검증**: Reflex를 제거한 상태로 코어가 컴파일되는지 실제로 한 번 확인한다.
  방법은 빌더 판단이다. 예: Auto Manage를 끄고 심볼을 뺀 뒤 컴파일만 확인하고 되돌린다.
  심볼만 빼도 `#if`와 defineConstraints 경로는 검증된다.

### 6. 호스트·샘플·문서

- 호스트(`Assets/Scripts/`)는 Reflex를 계속 쓴다. 변경은 없고, 컴파일되는지만 확인한다.
- 샘플 스크립트(asmdef 없음)는 전부 `#if FOUNDATIONDI_REFLEX`로 감싼다. Reflex 없는 프로젝트에 샘플을 가져와도 컴파일이 깨지지 않게 하기 위해서다(빌더 판단).
- 문서:
  - `CLAUDE.md`와 각 서비스 README에 "Reflex 없이 쓰기" 절을 추가한다. 생성 메서드 예시와 `ServiceCollectionResolver` 사용법을 넣는다.
  - 패키지 README에 설치 요구사항이 바뀐 점을 적는다(Reflex는 선택).
  - asmdef 사용자를 위한 마이그레이션 한 줄을 적는다.
- 버전은 0.26.0이다(공개 API 추가 + 어셈블리 구성 변경).

## 빌더에게 맡기는 것

- 생성 메서드의 정확한 시그니처와 인자 순서. 단, 위 규칙(선택 의존 null 허용, 반환 형식은 인터페이스)을 지킨다.
- 테스트 파일별로 옮길지 바꿀지.
- 커밋 순서. 단, 구조와 행동은 섞지 않는다. 권장 순서는 다음과 같다.
  1. 행동: 생성 메서드를 추가하고 등록이 그것을 부르게 한다.
  2. 구조: 등록을 새 어셈블리로 옮긴다.
  3. 행동: 리졸버와 receiver를 추가한다.
  4. 구조: 문서를 갱신한다.
