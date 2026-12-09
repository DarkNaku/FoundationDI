# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 개요

FoundationDI는 DarkNaku의 DI(의존성 주입) 기반 Unity 게임 개발 파운데이션 패키지입니다. Reflex(선택)를 DI 컨테이너로, Addressables와 Unity `Awaitable`을 조합한 공통 서비스 계층을 제공합니다. **Reflex는 0.26부터 옵셔널이다** — 없으면 서비스를 `XxxService.Create(...)`/생성자로 직접 만든다. **R3와 UniTask 의존은 제거됐다** — 런타임·테스트 모두 `Awaitable`만 쓴다.

- **Unity 버전**: 6000.3.17f1 (`ProjectSettings/ProjectVersion.txt`)
- **배포 형태**: UPM 패키지 (`Assets/FoundationDI/` = `com.darknaku.foundationdi`). 즉 이 리포지토리는 패키지 개발용 호스트 프로젝트이며, 재사용 코드는 모두 `Assets/FoundationDI/` 안에 있어야 한다. `Assets/Scripts/`는 패키지를 시험하는 호스트 프로젝트 전용 코드다.

## 개발 워크플로 (중요)

이 리포지토리는 **Kent Beck의 TDD + Tidy First 원칙**을 엄격히 따른다. `plan.md`가 작업의 단일 소스이며, `.claude/commands/`의 커스텀 슬래시 명령으로 사이클을 진행한다.

- `plan.md`: `[ ]` 미완료 / `[x]` 완료 테스트 목록. 다음 작업은 항상 첫 번째 미완료 항목이다.
- `/go` (RED): plan.md의 다음 미완료 테스트에 대한 **실패하는 테스트만** 작성. 프로덕션 코드는 건드리지 않는다.
- `/green` (GREEN): 테스트를 통과시키는 **최소 코드만** 작성. 하드코딩도 허용, 리팩토링 금지.
- `/refactor` (REFACTOR): 테스트가 통과하는 상태에서 한 번에 하나씩 구조 개선.
- `/commit`: 모든 테스트 통과 시에만 커밋.
- `/status`, `/help`: 진행 상황 / 명령어 도움말.

규칙:
- **테스트 함수 이름은 한국어로**, `should~` 형식 (예: `shouldReturnNullWhenGameObjectDestroyed`는 한국어 의도로 작성).
- **구조적 변경(STRUCTURAL)과 행동적 변경(BEHAVIORAL)을 절대 같은 커밋에 섞지 않는다.** 둘 다 필요하면 구조 변경을 먼저, 별도 커밋으로. 커밋 메시지 제목에 `[STRUCTURAL]` 또는 `[BEHAVIORAL]` 접두어를 단다 (`.claude/commands/commit.md` 참고).
- 한 번에 하나의 테스트만 작성하고, 매번 (장시간 테스트 제외) 전체 테스트를 돌린다.

## 빌드 / 컴파일 / 테스트

Unity 프로젝트이므로 CLI 빌드 명령은 없다. **모든 컴파일·테스트는 UnityMCP(MCP 서버)를 통해 수행한다.** Unity Editor가 떠 있고 `.mcp.json`의 `http://127.0.0.1:8086/mcp`에 연결되어 있어야 한다.

- 스크립트 생성/수정 후에는 `read_console`로 **컴파일 에러를 먼저 확인**한다. 컴파일이 끝나야(`editor_state.isCompiling == false`) 새 타입을 쓸 수 있다.
- 테스트는 Unity Test Framework로 실행한다: UnityMCP의 `run_tests` 사용 (EditMode/PlayMode).
- 모킹은 **NSubstitute 5.3.0** (`Assets/Packages/`, NuGetForUnity로 관리)을 사용한다.
- **async 테스트는 `AwaitableTest`(`Tests/Support/`, asmdef `FoundationDI.TestSupport`)를 쓴다.** `AwaitableTest.Run(async () => {...})`이 async 본문을 `[UnityTest]`의 `IEnumerator`로 잇고, 프레임 대기는 `NextFrame`/`Delay`/`WaitUntil`로 한다. **EditMode에서 `Awaitable.NextFrameAsync()`와 `WaitForSecondsAsync()`는 영원히 완료되지 않는다**(플레이어 루프가 돌지 않음) — 그래서 `AwaitableTest`가 EditMode에서는 `EditorApplication.update`로 완료 소스를 깨운다. 이 헬퍼를 우회해 `Awaitable`의 프레임 대기를 직접 쓰면 EditMode 테스트가 멈춘다.
- 테스트는 `Assets/FoundationDI/Tests/`의 `FoundationDI.Tests`(EditMode) asmdef에 있다. `FoundationDI` 런타임 asmdef와 NSubstitute/NUnit을 참조한다.

NuGet 의존성은 **NuGetForUnity**(`Assets/NuGet/`)가 `Assets/packages.config`로 관리하며, `Assets/Packages/`에 풀린다. UPM 의존성은 `Packages/manifest.json`에 있다 (Reflex, Director 등은 git URL로 참조).

## 아키텍처

### DI 컴포지션 루트
DI 컨테이너는 **Reflex 14.3.1**이고 **옵셔널**이다(아래 "Reflex 옵셔널화"). `Assets/Scripts/Installers/RootInstaller.cs`가 `MonoBehaviour, IInstaller`로 앱 수명 서비스를 등록한다. `Assets/Prefabs/RootScope.prefab`(= `ContainerScope` + `RootInstaller`)이 `Assets/Resources/ReflexSettings.asset`의 `RootScopes`에 등록돼 있어 Reflex가 루트 컨테이너를 만들 때 이 인스톨러를 부른다. 프리팹은 씬에 배치하지 않는다.

씬 수명 컴포넌트는 `Assets/Scripts/Installers/SceneInstaller.cs`에 등록한다. 씬의 GameObject 하나에 `ContainerScope` + `SceneInstaller`를 붙이면 그 씬의 자식 컨테이너가 생긴다. `UINavigator`가 대표 사례다 — 씬 컨테이너에 등록해야 캔버스·풀·프리젠터가 그 씬의 수명을 갖는다. `IResourceService` 등 앱 수명 서비스는 부모(루트 컨테이너)에서 해결된다.

**Reflex 옵셔널화(0.26)**: Reflex를 아는 코드는 옵셔널 어셈블리 `FoundationDI.Reflex`(`Runtime/DI/Reflex/`, `FOUNDATIONDI_REFLEX`)에 모았다 — 등록 확장 메서드 `RegisterXxx` 전부, `ReflexServiceResolver`, `ServiceResolverBootstrap`. 코어에 남은 Reflex 흔적은 씬 컴포넌트 5종의 `[Inject]` 한 줄(`#if FOUNDATIONDI_REFLEX`)뿐이고, IAP·OneStore 등록은 각자 어셈블리 안에 `#if`로 있다(`FoundationDI.Reflex`가 옵셔널 어셈블리를 참조할 수 없어서).
- **조립 로직은 코어의 공개 `XxxService.Create(...)`에 있다**(`XxxService.Create.cs`, 클래스는 `partial`). 등록은 컨테이너에서 꺼낸 값을 `Create`에 넘기기만 한다. `FoundationDI.Reflex`에 `InternalsVisibleTo`를 **주지 않는다** — 그래야 DI 없는 사용자가 쓰는 API와 Reflex 등록이 같은 경로라는 것이 구조로 보장된다. 새 서비스도 `Create`를 먼저 만들고 등록은 그것을 부르게 한다. 선택 의존은 null 허용 인자, 설정 null이면 에러 로그 후 null, 반환은 인터페이스(예외: `UINavigator.Create`는 `IUINavigator`가 `IDisposable`이 아니라 구체 타입).
- **심볼은 asmdef `versionDefines`로만 켠다**(Reflex를 쓰는 asmdef마다 `com.gustavopsantos.reflex` → `FOUNDATIONDI_REFLEX`). 업그레이드 직후 심볼이 없어 사용자 인스톨러가 깨지고 그 에러로 도메인 리로드가 막혀 `SdkDefineSynchronizer`가 끝내 돌지 않는 교착, 동기화기가 다루지 않는 WebGL 등을 피한다. `SdkDefineTable`에도 항목이 있지만 **`managesSymbol: false`(link.xml 보존 전용)** 다 — 이 심볼에는 코어(씬 컴포넌트 `[Inject]`)까지 걸려 있어, 전역 심볼로 켜 두면 Reflex를 지울 때 코어와 동기화기 자신까지 깨져 심볼을 영영 못 지운다(최종 리뷰에서 잡혔다). `Assets/`에 직접 넣은 Reflex는 사용자가 심볼을 손으로 넣는다.
- **DI 없는 리졸버 `ServiceCollectionResolver`**: `Add<T>`로 직접 만든 인스턴스를 담는다. `Inject`/`InjectGameObject`는 `IServiceResolverReceiver`에 `Construct(this)`를 부른다(`[Inject]` 멤버는 다루지 않는다). 씬 컴포넌트 5종과 프레젠터가 receiver다.
- **씬 컴포넌트는 늦은·중복 `Construct`를 견딘다** — DI 없는 프로젝트는 Awake·Start 뒤에 주입한다. `MusicZone`/`OutputVolumeSlider`는 Start 뒤에 오면 그때 시작하고, Tutorial 두 컴포넌트는 활성화/Start 뒤에 오면 그때 등록한다(그 전에 오면 기존처럼 OnEnable/Start가 등록 — Reflex의 Awake 전 주입 순서를 바꾸지 않는다). 생명주기 로직은 `internal Handle*()`로 열려 EditMode에서 검증된다.
- **디스패처를 생략하면 `SharedMainThreadDispatcher.Instance`**(러너 하나)를 쓴다. Reflex 등록은 컨테이너 싱글턴을 넘긴다. `SubsystemRegistration`에서 인스턴스를 비운다 — 이 호스트처럼 도메인 리로드를 끈 프로젝트는 정적 필드가 Play 사이에 남아, 비우지 않으면 두 번째 Play부터 러너 없는 디스패처가 조용히 아무것도 돌리지 않는다.
- `ServiceCollectionResolver.Add`는 구체 타입으로 넣어도 인스턴스가 구현한 `DarkNaku.FoundationDI` 인터페이스로 해석된다(명시 계약이 우선). `ReflexServiceResolver.Inject`/`InjectGameObject`도 `[Inject]` 뒤에 receiver의 `Construct`를 부른다. 씬 컴포넌트의 `Construct`는 해석에 성공한 서비스만 대입하고, Tutorial 둘은 등록된 뒤에는 레지스트리를 바꾸지 않는다.
- 테스트: Reflex 컨테이너를 쓰는 테스트는 `Tests/Reflex/`(`FoundationDI.Reflex.Tests`, `.Runtime`)에 있고 `FoundationDI.Tests`를 참조해 대역을 공유한다. 코어 테스트 asmdef는 Reflex를 참조하지 않는다. Reflex 없는 컴파일은 manifest에서 Reflex를 빼고 전역 심볼도 지운 뒤 에러가 `Assets/Scripts/`(호스트)에만 나는지로 확인했다(0.26).

**리졸버는 패키지 자체 seam `IServiceResolver`로 감싼다**(`Runtime/DI/`). Reflex의 `Container`는 `sealed`라 모킹할 수 없고, 컨테이너 타입이 공개 시그니처에 새면 DI 교체가 곧 공개 API 파괴가 되기 때문이다. `ServiceResolverBootstrap`이 `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`에서 루트·씬 컨테이너 양쪽에 자동 등록한다 — **`BeforeSceneLoad`여야 한다.** Reflex의 `UnityInjector`가 `AfterAssembliesLoaded`에서 `ContainerScope.OnRootContainerBuilding`/`OnSceneContainerBuilding`을 null로 지우므로 그보다 이른 단계에서 구독하면 지워진다.

**씬 배치 컴포넌트 주입은 Reflex가 직접 한다.** `ContainerScope`가 실행 순서 `-1_000_000_000`으로 돌면서 씬 전체를 어떤 `Awake`보다도 먼저 재귀 주입한다. 별도 주입 인프라는 없다.

⚠️ **씬 주입에는 컴포넌트별 격리가 없다.** `GameObjectInjector.InjectRecursive`에 try/catch가 없고 `FieldInjector`는 해석 실패를 다시 던지므로, **미등록 서비스를 요구하는 `[Inject]` 필드 하나가 그 뒤 순번 전체의 씬 주입을 막는다.** 그래서 패키지의 씬 컴포넌트는 서비스를 `[Inject]` 필드로 직접 받지 않고 `[Inject] Construct(IServiceResolver)` + `TryResolve`로 선택 주입한다.

⚠️ **자가 주입이 없다.** 씬 주입은 씬에 **미리 배치된** 오브젝트만 덮는다. 런타임에 `Instantiate`한 것은 생성한 쪽이 `InjectGameObject`를 불러야 한다 — `PoolManager`(`PoolManager.cs:157`)와 `UINavigator.CreateRoot`(`UINavigator.cs:86`)가 그렇게 한다. 새로 `Instantiate`하는 코드를 추가하면 같이 넣어야 하고, 빠뜨리면 `[Inject]` 대상이 **에러 없이 null로 남는다**.

⚠️ **Reflex는 public 생성자만 본다.** `TypeConstructionInfoCache`가 `type.GetConstructors()`를 쓰므로 `internal` 생성자만 있는 타입은 `RegisterType`으로 등록하면 폴백 활성자가 **null을 돌려준다**(`UINavigator`가 그 경우다). 그런 타입은 `RegisterFactory`로 직접 생성한다. `WithParameter` 같은 파라미터 오버라이드도 없어 `RegisterPoolManager`도 팩토리다.

### 핵심 서비스 (`Assets/FoundationDI/Runtime/`)
모든 런타임 코드는 단일 asmdef `FoundationDI`(`Runtime/FoundationDI.asmdef`)에 들어간다.

- **MessageService** (`Services/MessageService/`): 외부 라이브러리 없는 인-메모리 pub-sub. 타입을 채널로 삼는 `Dictionary<Type, Channel<T>>` 하나가 전부다. 공개 API는 `Publish<T>`/`Subscribe<T>`/`Dispose` 셋뿐이며 메시지 타입에 제약이 없다.
  - `Subscribe`는 `IDisposable`을 반환한다. R3를 쓰는 프로젝트라면 `AddTo(this)`로 MonoBehaviour 수명에 묶을 수 있다(패키지 자체는 R3에 의존하지 않는다).
  - 구독자 배열은 copy-on-write(구독/해제 때만 새 배열)라 발행은 그 배열을 그대로 돈다 — 핸들러 안에서 구독/해제해도 안전하고 **발행마다 GC 할당이 없다(0.24)**. 핸들러별 try/catch로 예외를 격리한다. 같은 핸들러 중복 구독의 해제는 마지막 하나만 뺀다(델리게이트 `-`와 같은 규칙).
  - 메인 스레드 전제(잠금 없음). DI 등록은 `builder.RegisterMessageService()`.
  - 상세: `Assets/FoundationDI/Runtime/Services/MessageService/README.md`.
- **SoundService** (`Services/SoundService/`): 태그 기반 오디오 시스템.
  - 공개 API는 `ISoundService` 하나. `CreateSound/CreateMusic/CreatePlaylist/CreateDynamicMusic` 팩토리로 빌더를 만들고 체이닝 후 `Play()`. 빌더가 쓰는 내부 seam은 `ISoundEngine`(internal).
  - `SoundSource`(MonoBehaviour)를 `[SoundService] Sources Pool` 아래에 풀링. 페이드·루프·플레이리스트 진행·오클루전을 담당.
  - 데이터는 `SoundServiceSettings`(SO) 하나가 `SoundDataCollection`/`MusicDataCollection`/`OutputDataCollection`/`AudioMixer`/`DefaultOutput`을 들고 있고 DI로 주입된다.
  - **`Output`을 지정하지 않으면 `DefaultOutput`으로 해석된다**(`SoundService.ResolveOutput`). 둘 다 비면 `outputAudioMixerGroup`이 `null`로 남아 믹서를 통째로 우회하므로 볼륨 설정이 안 먹는다 — 조용히 잘못되기 쉬운 조합이라, **Create Settings가 `Master`/`BGM`/`SFX` 믹서를 만들고 `DefaultOutput`을 `SFX`로 채워** 처음부터 그 상태가 안 되게 한다(`SoundServiceAssetLocator.TryCreateDefaultMixer`, 설정을 새로 만들 때만). **런타임 Resources 의존 없음** — 에디터 도구만 `AssetDatabase`로 이 에셋을 찾는다.
  - **Output 노출 파라미터는 `Reload Outputs`가 자동으로 설정한다**(`MixerExposureTool`). 손으로 `Expose to script` 하고 파라미터 이름을 그룹명과 맞출 필요가 없다 — 이름이 한 글자만 달라도 `SetFloat`이 조용히 실패하던 자리다. 유니티가 공개 API를 주지 않아 `UnityEditor.Audio` 내부 타입을 리플렉션으로 쓰며, **파라미터 이름은 그룹명을 직접 써야 한다**(`ResolveExposedParameterPath`는 `" (of BGM)"` 같은 값을 돌려줘 쓸 수 없다). 바인딩이 깨지면 `IsAvailable`이 false가 되고 수동 안내로 폴백한다 — `MixerExposureToolTest`가 EditMode에서 잡는다.
  - `SFX`/`Track`/`Output`은 `[SerializeField] string`을 감싼 `partial struct`. 에디터가 `<DataRoot>/Generated/`에 상수를 생성하고 같은 폴더의 `.asmref`로 `FoundationDI` 어셈블리에 합류시킨다.
  - **논루프 `Sound.Play()`는 이전 재생을 멈추지 않고 겹쳐 재생한다** — 매번 `GetSource()`로 새 소스를 받고 `_source`가 마지막 것만 가리키므로 앞선 재생은 고아가 된다(`Stop()`이 마지막 하나만 멈춘다). 그래서 **2D는 같은 프레임에 같은 클립을 두 번 재생하지 않는다**: 2D는 `spatialBlend = 0`이라 감쇠·패닝이 없어 두 신호가 샘플 단위로 일치하고 진폭이 정확히 2배가 되어 출력에서 클램프되며 왜곡된다. 판정은 `ISoundEngine.TryReserveClipThisFrame`이 **클립 단위로 전역** 수행한다(서로 다른 빌더가 같은 클립을 내는 경우도 막아야 한다). **3D와 루프는 제외** — 3D는 그대로 겹치지 않고, 루프는 `Play()`가 이미 이전 재생을 `Stop()`한 뒤라 여기서 막으면 소리가 통째로 사라진다.
  - 프레임 판정은 `ISoundFrameClock` seam이다 — `Time.frameCount`는 EditMode에서 테스트가 제어할 수 없다(에디터 틱에 따라 임의로 증가).
  - Output 볼륨 영속화는 `ISoundVolumeStorage` seam(기본 `PlayerPrefsVolumeStorage`).
  - 에디터 도구는 `Assets/FoundationDI/Editor/SoundService/`(IMGUI): Audio Creator / Audio Collection / Output Manager / Settings 창 + 유사 enum PropertyDrawer + MusicZone 인스펙터.
  - 상세: `Assets/FoundationDI/Runtime/Services/SoundService/README.md`.
- **AdService** (`Services/AdService/`): 광고 네트워크 중립 서비스. AdMob/LevelPlay/AppLovin 중 무엇을 붙이더라도 게임 코드는 `IAdService` 하나로 전면·보상·배너를 다룬다.
  - **3계층**: `Providers/`(SDK seam, `IAdProvider`/`IFullScreenAdapter`/`IBannerAdapter`) → `Ads/`(정책 계층, `FullScreenAdUnit`/`BannerAdUnit` — 재시도 백오프·보상 래치·자동 재로드·광고제거 게이트) → `AdService`(조립 + 이벤트 합류). 어댑터를 추가해도 정책 계층은 건드리지 않는 것이 설계 원칙.
  - **`ShowAsync`는 `Awaitable<AdShowResult>`**. `UnityAdDispatcher`가 `[AdService] Runner`(`HideAndDontSave`)를 통해 지연·프레임 대기를 펌프한다. `IAdDispatcher.Post`(메인스레드 마샬링)는 서비스 어디서도 쓰지 않는다 — **SDK 콜백을 메인 스레드로 마샬링하는 책임은 3사 어댑터 구현체에 있다.**
  - **`AdsRemoved`는 포맷별로 다르게 게이트한다**: 전면·배너는 차단, 보상형은 계속 동작. `IAdRemovalStorage`(기본 `PlayerPrefsAdRemovalStorage`)로 영속화된다.
  - **구현된 provider는 Dummy / AppLovin MAX / LevelPlay 셋** — AdMob 어댑터만 아직 없다. 3사 어댑터는 각각 `FoundationDI.AppLovin` / `FoundationDI.LevelPlay` 옵셔널 어셈블리이며 `[RuntimeInitializeOnLoadMethod]`에서 `AdProviderRegistry`에 스스로를 등록한다(코어는 역참조 불가).
  - **동의는 ConsentService가 맡는다(0.12).** `InitializeAsync`가 `IConsentService.RequestAsync()`를 먼저 await하고 **`PolicyAccepted && CanRequestAds`일 때만** provider를 초기화한다(아니면 경고 후 `false`, 재호출 시 재판정). `IConsentService`가 등록되지 않았으면 `ConsentService.CreateTrackingOnly`로 ATT만 묻는다(0.11 동작 보존). `IAdConsent`/`IAdProvider.Consent`/`IAdService.TrackingAuthorization`은 제거됐다. ATT 상세는 ConsentService 항목에 있다. **판정 미완료 옵션(0.19)**: `InitializeWhenConsentUndetermined`(기본 꺼짐)를 켜면 `ConsentResult.IsAdConsentUndetermined`(약관 수락 + UMP `Unknown` + GDPR 신호 없음 — 첫 실행 UMP 갱신 실패)인 경우만 `AdProviderContext.IsPersonalizationRestricted`를 실어 초기화한다. 답변 필요(`Required`)·GDPR 지역은 그대로 막는다. provider는 `IsPrivacyRestricted`(추적 거부 ∪ 개인 맞춤 제한)로 프라이버시 세터를 고른다 — BlockAway 1.1.4 캐나다 신규 유저가 LevelPlay에 거의 잡히지 않은 일(2026-11)이 계기다.
  - **초기화 상태 `InitState`/`InitStateChanged`(0.21)**: `Pending`/`WaitingConsent`/`Ready`/`ReadyRestricted`(판정 미완료로 개인 맞춤 끈 초기화)/`Failed`, 바뀔 때만 알린다. 설정 `Report State To Analytics`(기본 꺼짐)를 켜면 `RegisterAdService`가 `AdService`를 해석하는 시점에 `AdStateReporter`를 붙여 사용자 속성 `ad_state`로 남긴다 — 붙는 즉시 현재 값으로 덮어 지난 세션 값이 남지 않게 한다(분석 서비스가 사용자 속성을 버퍼 이벤트보다 먼저 내보낸다). AdService는 분석을 모르고, 분석 서비스가 없으면 경고만 남긴다. 리포터는 서비스 이벤트에 붙어 수명을 같이 한다(따로 Dispose하지 않는다).
  - **광고 형식별 사용 여부(0.22)**: 설정 `Use Banner`·`Use Interstitial`·`Use Rewarded`(기본 모두 켜짐). 끈 형식은 초기화 때 로드하지 않고, 표시를 요청하면 `Failed(-3)`, 배너는 그리지 않는다(`FullScreenAdUnit`·`BannerAdUnit`의 `isEnabled`가 로드 요청까지 막는다). 리워드만 쓰는 게임은 전면·배너를 끈다.
  - **LevelPlay 어댑터의 임프레션은 어댑터별 `Paid`로만 흘린다.** 9.5.1은 각 광고 객체에 `OnAdImpressionDataReady`가 있고 전역 `LevelPlay.OnImpressionDataReady`는 `[Obsolete]`다 — 둘 다 구독하면 수익이 이중 계상된다. 이 콜백은 **메인 스레드 보장이 없어**(Android는 `ThreadUtil`을 거치지 않는다) `IAdDispatcher.Post`로 마샬링한다. 나머지 수명주기 콜백은 SDK가 이미 메인 스레드로 넘겨 준다.
  - **배너 높이는 요청 크기가 아니라 그려진 뷰에서 읽는다**(0.13). 적응형 배너는 `adSize`로 컨테이너 최대 높이(120dp)를 알려 50dp 소재 위로 UI가 떴다. `BannerHeightTracker`(코어, `IBannerViewMetrics` seam)가 정하며, LevelPlay Android는 `android.R.id.content` 아래 `LevelPlayBannerAdView`를 JNI로 찾아 `getHeight()`를 읽고(레이아웃 전이면 0.1→0.3→1초 재측정, 기다리는 동안 요청 크기를 먼저 알리지 않는다), dp 환산은 `Screen.dpi`(xdpi) 대신 `DisplayMetrics.density`다. iOS·에디터는 기존 근사. Android 구현은 `#if` 없이 `Application.platform`으로 고른다(어느 빌드 타깃에서도 컴파일 확인). **실기 검증은 아직 안 됐다.** Dummy는 캔버스 스케일이 반영된 화면 높이를 보낸다 — 캔버스를 비활성으로 구성한 뒤 켜야 `CanvasScaler`가 생성 직후부터 스케일을 반영한다.
  - **Dummy 캔버스는 플레이 모드에서 `DontDestroyOnLoad`만, 에디트 모드에서만 `HideAndDontSave`다.** DontSave 계열 플래그가 붙으면 플레이 모드를 끝내도 Unity가 지우지 않아 에디트 모드 Game 뷰에 남았다.
  - 상세: `Assets/FoundationDI/Runtime/Services/AdService/README.md`.
- **ConsentService** (`Services/ConsentService/`): 약관·개인정보처리방침 수락 → Google UMP(GDPR/TCF) → iOS ATT를 한 흐름으로 묻는 앱 수명 서비스. AdService·AnalyticsService가 초기화 앞에서 이 결과를 기다린다.
  - **약관은 수락해야 진행되고(거절 경로 없음), UMP·ATT는 거부해도 게임이 진행된다** — GDPR은 서비스 이용을 데이터 처리 동의의 조건으로 거는 것을 유효한 동의로 보지 않고, Apple은 추적 허용을 기능의 조건으로 걸거나 보상하는 것을 금지한다. 약관 수락은 버전(int)으로 저장해 `Policy Version`을 올리면 다시 묻는다(0이면 약관 단계 없음). 기존 유저는 게임이 `AcceptPolicy()`로 넘긴다.
  - **UMP는 GMA Unity 플러그인 없이 네이티브 SDK를 직접 부른다**(Android JNI `AndroidUmpConsent`, iOS `FDI_Ump.mm`). GMA 플러그인은 광고 SDK를 함께 끌고 와 LevelPlay AdMob 어댑터와 충돌한다 — 어댑터는 Android에서 Next-Gen `ads-mobile-sdk`, 플러그인은 기존 `play-services-ads`라 중복 클래스가 나고, iOS는 어댑터가 `Google-Mobile-Ads-SDK`를 정확히 고정한다. **Android 브리지에 Java 소스를 두지 않는다** — UMP 클래스를 참조하는 `.java`는 UMP를 끈 프로젝트의 Gradle 컴파일을 깨뜨린다. iOS `.mm`은 `__has_include`로 포드가 없으면 스텁이 된다. 네이티브 enum은 캐스팅하지 않고 `UmpStatusMapper`로 번역한다(Android·iOS의 REQUIRED/NOT_REQUIRED 순서가 반대다).
  - **UMP 의존성 XML은 설정의 `Use UMP`로 생성·삭제한다**(`Assets/FoundationDI.Data/Editor/FoundationDIUmpDependencies.xml`). 패키지 안에 고정으로 두면 EDM4U가 패키지 폴더도 스캔해 UMP를 안 쓰는 프로젝트에 의존성이 강제로 들어간다. AdMob 앱 ID는 `UmpPostProcess`가 **없을 때만** 넣고(LevelPlay 어댑터가 넣은 값을 덮지 않는다), Use UMP인데 어디에도 없으면 빌드를 멈춘다. **iOS는 포드와 Swift Package를 함께 선언한다**(0.17.1) — EDM4U 1.2.187+가 SPM 모드면 LevelPlay AdMob 어댑터가 Google Mobile Ads를 SPM으로 끌고 오고 그 SPM이 UMP 3.x를 가져오므로, 같은 패키지(`swift-package-manager-google-user-messaging-platform`, upToNextMajor)를 `replacesPod`로 선언해야 한 벌로 합쳐진다. 포드로만 두면 두 벌이 된다.
  - **LevelPlay는 UMP의 TCF·AC 문자열을 스스로 읽는다**(SDK 7.7.0+) — 번역하지 않는다. AdMob 콘솔의 Additional Consent에 미디에이션 네트워크를 넣어야 전달된다.
  - **UMP 시작 전에 `IConsentPrerequisite`들을 기다린다.** Google이 "UMP 전에 Firebase를 초기화하라"고 요구해서다. `RegisterAnalyticsService`가 `AnalyticsProviderInitializer`를 이 계약으로도 등록하고 `RegisterConsentService`가 `container.All<IConsentPrerequisite>()`로 모은다. 선행 작업은 SDK 초기화까지만 기다려 교착이 없다.
  - **실패해도 게임을 막지 않는다.** UMP 갱신(네트워크)에만 타임아웃(기본 10초)이 있다 — 폼 표시 중에는 걸지 않는다(Android는 폼이 떠 있어도 플레이어 루프가 돈다). 직전 결과가 확정(`PolicyAccepted && CanRequestAds && AnalyticsConsent != Unknown`)이면 `RequestAsync`는 즉시 돌려주고, 아니면 UMP만 재판정한다. 재판정 결과가 바뀌거나 옵션 폼이 닫히면 `ConsentChanged`.
  - **기본 약관 창은 UINavigator를 쓰지 않는다** — 씬 수명이고 첫 씬 UI보다 먼저 떠야 할 수 있어서다. `DummyAdCanvas`처럼 자체 캔버스를 열고, EventSystem이 없으면 표시 중에만 만든다. 프리팹은 `ConsentServiceSettings.PromptPrefab`이 직접 참조한다(런타임 Resources 없음).
  - **`Use Native Prompt`를 켜면 약관 창이 OS 네이티브 창이다**(`Policy/Native/`). UIAlertController는 본문 링크 공개 API가 없어 iOS는 같은 모양의 커스텀 뷰 컨트롤러(`FDI_PolicyDialog.mm`, iOS 26+ `UIGlassEffect`)를, Android는 `AlertDialog` + `LinkMovementMethod`(`FoundationDIPolicyDialog.androidlib`, R8 keep 규칙 포함)를 띄운다. 링크 위치는 `PolicyMessageFormatter`가 C#에서 UTF-16 범위로 계산해 넘긴다 — `{terms}`/`{privacy}` 자리표시자 → 본문 속 라벨 첫 위치 → 끝에 덧붙이기 순. 네이티브를 못 띄우면(에디터·플러그인 누락) 프리팹 창으로 대신한다.
  - **약관 문구는 `Localized Texts`에서 기기 언어로 고른다**(`PolicyContentSelector`). 정확한 언어 → 중국어 간체/번체↔통합 → 기본 문구 순이고, 항목의 빈 칸은 기본 문구로 채운다. 런타임 `SetPolicyContent`가 우선한다. 기본 문구가 영어인 이유는 TMP 기본 폰트에 CJK가 없어서다. 프리팹이 없으면 조용히 수락하지 않고 예외 → `PolicyAccepted = false`.
  - **ATT는 UMP 다음, 광고 provider 초기화 앞에서 한 번 요청한다**(`Tracking/`, 0.12에서 AdService에서 옮겨 왔다). 광고 SDK가 초기화 시점의 ATT 상태로 IDFA 사용 여부를 정하므로 뒤에 물으면 그 세션의 첫 요청들이 비타게팅으로 나간다. 바인딩은 `com.unity.ads.ios-support`(iOS 14 Advertising Support)의 `ATTrackingStatusBinding`이며, 코어는 이 패키지를 참조하지 않는다 — `ITrackingAuthorization` seam + `TrackingAuthorizationRegistry`만 갖고 `FOUNDATIONDI_IOSSUPPORT` 심볼이 걸린 `FoundationDI.iOSSupport` 옵셔널 어셈블리가 자신을 등록한다(심볼은 `SdkDefineTable`이 자동 관리). 패키지가 없으면 `UnsupportedTrackingAuthorization`으로 떨어져 초기화가 그대로 진행된다. **`NSUserTrackingUsageDescription`은 `AttIosPostProcess`가 Xcode 후처리로 넣는다** — 유니티 플레이어 설정에 필드가 없고, 문구가 없으면 iOS가 다이얼로그를 아예 띄우지 않는다. **완료 콜백을 쓰지 않고 상태를 폴링한다** — `RequestAuthorizationTracking(콜백)` 오버로드는 1.2.0에만 있고 레지스트리가 `latest`로 가리키는 쪽은 1.0.1이다(1.2.0보다 뒤에 게시됐다). 두 버전의 asmdef 이름이 같아 심볼은 어느 쪽이든 켜지므로, 콜백을 쓰면 그냥 설치한 사람은 컴파일조차 되지 않는다. **요청은 앱이 Active일 때만 보낸다** — iOS 15+는 `UIApplicationStateActive`가 아닐 때의 요청을 팝업 없이 버리는데, Unity 6.3 UIScene 트램펄린은 첫 씬을 `sceneDidBecomeActive`보다 먼저 로드해 첫 씬 Awake가 Inactive 구간이다(App Review 2.1로 실제로 리젝됐다, 2026-10). 그래서 네이티브 헬퍼 `FDI_Att.mm`(`IAppActivity` seam)으로 Active를 기다려 0.5초 안정화 후 요청하고, 팝업 없이(ResignActive 카운트 불변) 1.5초 동안 NotDetermined거나 Inactive를 거쳐 돌아왔는데도 NotDetermined면 1→2→4초 간격으로 최대 3회 재요청한다. **`Application.isFocused`는 근거가 될 수 없다** — `UnitySetPlayerFocus(1)`이 `sceneDidBecomeActive`보다 먼저 불린다. 60초 전체 타임아웃은 그대로 두며, 팝업 중에는 트램펄린이 플레이어 루프를 멈춰(`UnityPause(1)`) 디스패처 시간이 흐르지 않는다. 테스트는 심볼 게이트 어셈블리 `FoundationDI.iOSSupport.Tests`에 있고 호스트에 ios-support 1.0.1이 설치돼 있다. **응답은 `AdProviderContext.TrackingStatus`/`IsTrackingRestricted`로 provider까지 흘러간다** — `AdService`가 `ConsentResult.TrackingStatus`를 `WithTrackingStatus`로 실어 넘기고, `LevelPlayAdProvider.ApplyPrivacy`가 `SetGDPRConsent(false)`/`SetCCPA(true)`/`SetMetaData("do_not_sell","true")`로 번역한다(`LevelPlay.Init` 이전이어야 해서 `ApplyContext` 첫 줄에 있다). 제한 방향으로만 통보하고 허용일 때 동의를 긍정하지는 않는다 — ATT 허용은 GDPR 동의가 아니다. `NotDetermined`를 제한으로 보지 않는 것이 중요하다(안드로이드가 항상 그 값이다). **이걸 하지 않으면 ATT를 거부해도 미디에이션 네트워크들이 쿠키로 추적을 이어가 App Store 5.1.1(iv)로 리젝된다** — 실제로 겪었다(2026-09-18). `AttIosPostProcess`가 `GADDelayAppMeasurementInit = true`도 함께 넣는다. 없으면 AdMob이 앱 런치 시점(ATT 다이얼로그가 떠 있는 동안)에 App Measurement를 자동 초기화한다.
  - 상세: `Assets/FoundationDI/Runtime/Services/ConsentService/README.md`.
- **AnalyticsService** (`Services/AnalyticsService/`): 다중 분석/MMP 팬아웃 서비스. Firebase Analytics를 기본으로 하되 AppsFlyer/Adjust/Singular/Airbridge를 몇 개 붙이든 게임 코드는 `IAnalyticsService` API를 **한 번만** 호출하면 등록된 모든 provider로 브로드캐스트된다.
  - **라우팅 규칙 없음** — 무엇을 무시할지는 각 어댑터가 결정한다. 정책(버퍼·예외 격리·수집 게이트)은 `AnalyticsService`가 혼자 갖고, 어댑터는 번역만 한다.
  - **시맨틱 메서드는 최소 세트**: `LogEvent`(자유형) + `SetUserId` + `SetUserProperty` + `LogPurchase` + `LogAdImpression` + `CollectionEnabled`. 5사 전부가 예약 이름이나 전용 API를 가진 것만 시맨틱으로 둔다(Adjust는 이벤트 이름이 아니라 대시보드 발급 토큰을 요구하므로 자유형 문자열로는 매핑 불가).
  - **`AnalyticsParams`는 컬렉션 초기화 구문**: `new AnalyticsParams { { "level", 12L } }`. `Add` 오버로드가 string/long/double 셋뿐이라 Firebase가 런타임에 조용히 버리는 타입이 컴파일 타임에 걸린다.
  - **버퍼**: `InitializeAsync` 완료 전 이벤트는 순서 보존 큐(상한 없음), 유저 상태는 latest-wins 슬롯. flush 순서는 수집상태 → 유저상태 → 이벤트.
  - **`AnalyticsProviderType`은 `[Flags]`** — AdService와 달리 provider가 동시에 여럿이다. creator가 없는 provider만 건너뛰고 Dummy로 폴백하지 않는다.
  - **광고 수익 연동은 수동 배선** `_ads.Paid += _analytics.LogAdImpression;` — 두 서비스가 서로를 모르는 상태로 남긴다. 이 때문에 구조체 파라미터에 `in`을 쓰지 않는다(`in`이 붙으면 `Action<T>`에 대입 불가).
  - **동의 게이트는 `Wait For Consent`(기본 켜짐)** — ConsentService 판정으로 수집을 게이트한다: GDPR 지역 거부 → 수집 끔·버퍼 폐기, 판정 불가(첫 실행 오프라인) → 버퍼 유지, 그 외 → 켬·flush. ATT는 수집 게이트에 쓰지 않는다(IDFA 연결만 막는다). **Test Lab 제외는 `Exclude Firebase Test Lab`(기본 켜짐)** — `ITestLabDetector`(`FirebaseTestLabDetector`: Android `firebase.test.lab`)가 참이면 생성 시점부터 Denied로 두고 동의를 묻지 않으며 flush 훅도 부르지 않는다(Adjust 인스톨 차단). 이 옵션이 켜지면 `UmpPostProcess`가 동의 대기와 무관하게 Android 매니페스트의 Firebase 자동 수집을 끈다. provider SDK 초기화는 `AnalyticsProviderInitializer`로 떼어 UMP 선행 작업으로 노출한다. 번역이 필요한 provider는 선택 seam `IAnalyticsConsentAware`(Adjust: TCF → Google DMA)를 구현하며, 항상 flush 훅보다 먼저 불리고 flush 훅은 처음 허용될 때 한 번만 불린다.
  - **어댑터 고유 설정은 `AnalyticsProviderSettings`(멤버 없는 마커 SO)를 상속해 어댑터가 직접 정의한다.** `AnalyticsServiceSettings`의 `Provider Settings` 목록에 넣으면 코어가 내용을 모른 채 실어 나르고, 어댑터가 `ctx.GetSettings<T>()`로 타입으로 골라 간다. 토큰 같은 SDK 고유 개념을 정책 계층이 알게 하지 않기 위한 seam이다.
  - **현재 Debug/Firebase/Adjust provider가 구현됨.** Firebase는 `FOUNDATIONDI_FIREBASE` 심볼이 걸린 `FoundationDI.Firebase` asmdef(precompiled DLL 참조), Adjust는 `FOUNDATIONDI_ADJUST` 심볼이 걸린 `FoundationDI.Adjust` asmdef(`AdjustSdk.Scripts` 참조)에 있다.
  - **Adjust는 이벤트를 이름이 아니라 대시보드 발급 토큰으로 받는다.** `AdjustAnalyticsSettings`가 이름→토큰 매핑표를 들고, 표에 없는 이름은 전송하지 않고 이름당 한 번만 경고한다. 런타임 `SetUserId`가 없어(`ExternalDeviceId`는 초기화 시점 전용) 전역 콜백 파라미터로 대신하며, 매출 중복 집계를 막으려면 `DeduplicationId`(=`TransactionId`)가 필수다.
  - **Adjust는 첫 세션(=인스톨) 패키지를 `InitSdk` 시점에 만들어 보낸다.** 그래서 그 뒤에 붙는 전역 콜백 파라미터(A/B 그룹·설치 버전·유저 ID)가 인스톨 레코드에만 빠진다 — 두 번째 세션부터는 정상이라 늦게 발견된다. 0.12부터 어댑터가 항상 `IsFirstSessionDelayEnabled`로 첫 세션을 붙잡아 두고, 코어가 버퍼를 다 내보낸 뒤 `IAnalyticsFlushHook.OnBufferedStateFlushed`에서 `EndFirstSessionDelay`로 풀어 준다. **이 훅은 `IAnalyticsProvider`가 아니라 별도의 선택적 seam**이며, 그런 SDK가 Adjust 하나뿐이라 코어 인터페이스를 넓히지 않았다. 따라오는 규칙: **첫 세션에 실을 값은 `InitializeAsync` 전에** `SetUserId`/`SetUserProperty`로 넣어야 한다(코어가 버퍼한다).
  - **`google-services.json`이 없어 Firebase 실전송은 미검증이고, Adjust SDK는 에디터에서 아무것도 하지 않아(`InitSdk`가 즉시 반환) 실기 빌드로만 검증된다.**
  - 상세: `Assets/FoundationDI/Runtime/Services/AnalyticsService/README.md`.

- **IAPService** (`Services/IAPService/`): 모바일 인앱 구매. **Unity IAP를 직접 호출하는 헬퍼**다(0.11.0에서 provider 추상화·Dummy·자체 카탈로그를 걷어냈다 — 바꿔 끼울 SDK가 없고, 테스트되지 않던 번역 계층에서 버그가 몰려 나왔다).
  - **활성화는 심볼로만**: `IAPService/` 폴더 전체가 `FOUNDATIONDI_UNITYIAP` 게이트의 `FoundationDI.UnityIAP` 어셈블리다. **Unity IAP가 없으면 `IIAPService` 타입 자체가 없다** — 호스트의 `RootInstaller`/`IAPServiceSmokeTest`가 `#if FOUNDATIONDI_UNITYIAP`로 감싸여 있는 이유다. 테스트도 같은 게이트의 `FoundationDI.UnityIAP.Tests`(`Tests/UnityIAP/`)에 있다. 상수 생성기는 `FoundationDI.UnityIAP.Editor`.
  - **카탈로그는 Unity IAP Catalog**(`Assets/Resources/IAPProductCatalog.json`). 카탈로그 ID = 공용 ID, 스토어 ID는 `GetStoreID(GooglePlay.Name|AppleAppStore.Name)`이고 비면 공용 ID(`UnityIAPCatalog.ToDefinitions`). 구독은 경고 후 제외. **Codeless 자동 초기화(기본 켜짐)가 켜져 있으면 에러를 남긴다** — `CodelessIAPStoreListener`가 따로 연결해 구매를 처리하면 지급 후 확정 규율이 깨진다.
  - **테스트 seam은 Unity의 public 인터페이스**: `StoreController`가 구현하는 `IStoreService`/`IProductService`/`IPurchaseService`를 internal 생성자로 받고, 테스트는 NSubstitute 하나로 셋을 대체한다(`UnityIAPStoreHarness`). 주문 객체는 public 생성자가 있지만 **`Product`/`ProductFetchFailed`는 생성자가 internal이라 `UnityIAPTestObjects`에서만 리플렉션으로 만들고**, `OrderInfo`는 internal 클래스라 `IOrderInfo`를 직접 구현한다(`FakeOrderInfo`).
  - **에디트 모드에서는 `StoreController`를 만들 수 없다**(`Store Factory not present` — 스토어 팩토리가 런타임 초기화에서 등록된다). 등록 테스트는 `IAPServiceRegistration.ServiceFactory` seam을 바꿔 배선만 검증한다.
  - **`IIAPFulfillment`이 핵심 seam**: 지급이 `true`를 반환해야 `ConfirmPurchase`가 호출된다. 저장 실패 시 확정하지 않아 스토어가 다음 실행에 재전달한다. **신규 구매와 미확정 구매의 재전달이 전부 이 한 메서드로 들어온다**(이미 확정된 구매의 복원은 소유 목록 경로로 온다). 미등록 시 `AutoConfirmFulfillment`로 폴백.
  - **비소모성 소유의 진실은 스토어의 확정 목록이다.** `IsOwned`는 `IEntitlementStorage` 캐시를 보지만, 조회가 성공할 때마다(초기화·복원) `Orders.ConfirmedOrders`로 캐시를 맞춘다 — 재설치 후 복구, 환불 시 회수. 확정된 구매는 지급·`Purchased`를 다시 거치지 않는다. **같은 조회에 미확정으로 실려 온 상품은 회수하지 않는다**(지급·확정 직후 동기화가 방금 기록한 소유를 지우던 버그). **`RestoreTransactions` 콜백은 뒤따르는 `FetchPurchases` 결과보다 먼저 불리므로** 두 신호가 모두 와야 복원이 끝난다. `ProcessPendingOrdersOnPurchasesFetched(false)`로 SDK의 세션 중복 제거를 껐기 때문에 지급 중(`_inFlight`)·이번 세션 확정(`_confirmedInSession`) 주문의 재처리를 직접 막는다.
  - **스토어가 `PurchaseProduct` 안에서 동기로 주문을 낼 수 있다**(에디터 FakeStore). 그래서 `PurchaseAsync`는 완료 소스를 지역 변수로 잡고 await한다 — 필드를 다시 읽으면 완료 처리가 먼저 비워 NRE가 난다(플레이 모드에서 실제로 났다).
  - **에디터(FakeStore)**: 구매 확인 창이 Game 뷰에 뜨고, 복원은 지원되지 않으며(`OSXEditor is not a supported platform for the restore button`), **실행 사이에 구매가 남지 않아 다음 Play에서 소유가 회수된다**(동기화가 의도대로 동작하는 것).
  - **`PurchaseAsync`는 `Awaitable<IAPPurchaseResult>`**. 결과는 `Purchased/Restored/AlreadyOwned/UserCancelled/Deferred/NotReady/InvalidReceipt/Failed` 8종이며 `IsSuccess`가 앞 셋을 묶는다. 스토어 UI가 모달이라 동시 구매는 하나만 허용한다(두 번째는 `NotReady`).
  - **iOS 로컬 검증은 불가능하다** — Unity IAP 5는 StoreKit 2를 쓰고 OS가 이미 검증한다. 로컬 검증은 Google Play 전용(`CrossPlatformValidator` + Tangle)이며 `GooglePlayTangle`은 Assembly-CSharp에 생성되므로 리플렉션으로 찾는다(`GooglePlayTangleLocator`). **Unity IAP 5는 `UnityEngine.Purchasing.Security.GooglePlayTangle`(`Assets/Scripts/UnityPurchasing/generated/`)을 만든다** — 이 이름을 먼저, 없으면 예전 전역 이름을 찾는다(전역만 찾아 검증 없이 통과하던 버그). 리플렉션 전용이라 `GooglePlayTangleLinkXmlGenerator`(`FoundationDI.UnityIAP.Editor`)가 빌드마다 실제로 있는 Tangle 타입만 보존한다. Tangle이 없으면 경고 후 통과(개발 빌드가 막히지 않게).
  - **미확정 구매 보류·재처리(0.17)**: 지급 처리기가 `IIAPFulfillmentGate.IsReady == false`면 주문을 확정하지 않고 보류 목록(트랜잭션 ID 기준)에 둔다. `ProcessUnconfirmedAsync()`가 보류분을 다시 흘리고 `FetchPurchases`로 미확정 구매를 재조회한다(동시 호출은 `_refetchWaiters`로 조회 하나, 복원이 조회 대기 중이면 편승). **재전달 주문(`isRestored`)의 결과로는 진행 중인 `PurchaseAsync`를 끝내지 않는다**(`CompleteOwnPurchase`) — 상품 ID로만 맞춰서 같은 상품의 예전 구매가 새 구매를 대신 끝내던 문제. `DuplicateTransaction`(구글 ItemAlreadyOwned)이 소모성에 오면 곧바로 재처리한다. `ProcessPendingAsync`는 `_confirmedInSession`도 본다(보류 목록과 조회가 같은 주문을 실어 와서).
  - **시간 제한(0.17)**은 `IAPServiceOptions`(연결·조회 30초, 구매 기본 끔)이고 `IMainThreadDispatcher.Delay`로 잰다. 디스패처는 등록이 `Func`로 넘겨 **처음 시간 제한을 걸 때 해석한다**(에디트 모드에서 해석하면 러너가 던진다). 테스트는 `ManualIAPDispatcher`. 시간 초과 콜백은 **로그를 먼저 남기고** 완료 소스를 끝낸다 — 완료가 동기로 이어져 초기화 실패 로그가 먼저 찍힌다. Unity IAP 5.4는 상품 일부만 받으면 받은 것으로 `OnProductsFetched`를 **먼저**, 빠진 것으로 `OnProductsFetchFailed`를 뒤에 쏜다 — 받은 것이 있으면 성공, 순서가 뒤집혀도 일부 누락이면 받은 상품을 기다린다.
  - **서버 검증 `IAsyncReceiptValidator`(0.17)**는 로컬 검증 뒤·지급 앞이다(`Valid`/`Invalid`/`RetryLater`, 예외는 RetryLater). 검증 실패는 `InvalidReceiptPolicy`(KeepPending 기본 / ConfirmWithoutGrant는 **소모성만** — 비소모성을 확정하면 확정 목록 동기화가 소유로 기록한다). 상품 목록은 `IAPServiceOptions.CatalogSource`로 코드에서 넘길 수 있다(`UnityIAPCatalog.Resolve`). 서비스가 정한 에러 코드는 공개 `IAPErrorCodes`.
  - **AdService/AnalyticsService 연동은 수동 배선** — `_ads.AdsRemoved = _iap.IsOwned(...)`(환불 회수도 `OwnedChanged`로 오므로 `true`를 박지 말고 다시 읽는다), `_iap.Purchased += p => _analytics.LogPurchase(...)`.
  - 상품 상수는 `Tools/FoundationDI/IAP/Generate Product Constants`가 IAP Catalog로 `IAPProducts` 클래스를 생성한다. 출력 폴더는 기억한 폴더(EditorPrefs, 프로젝트 GUID 키) → 이 도구가 만든 기존 `IAPProducts.cs` 폴더 → 폴더 선택 창 순서다. `.asmref`로 코어 `FoundationDI`에 합류한다(문자열뿐이라 심볼 없이도 컴파일된다).
  - **원스토어(0.18)**: `IAPService/OneStore/`의 `FoundationDI.OneStore`(`FOUNDATIONDI_UNITYIAP` + `FOUNDATIONDI_ONESTORE`)가 같은 `IIAPService`를 구현한다(`RegisterOneStoreIAPService(licenseKey)`). 원스토어 플러그인은 asmdef가 없어 **게임이 `OneStoreCorpPlugins.asmdef`를 만든다**(`Tools/FoundationDI/IAP/Create OneStore Assembly Definition`) — SdkDefineTable이 이 어셈블리로 심볼을 켠다. 호스트에는 플러그인의 Common·Authentication·Purchase만 `Assets/OneStoreCorpPlugins/`에 두었다. 정책 계층 `OneStoreIAPService`는 `IOneStoreClient` seam으로 테스트하고(`Tests/OneStore/`, `FakeOneStoreClient`), SDK 번역 `OneStorePurchaseClient`는 `#if UNITY_ANDROID || !UNITY_EDITOR`(플러그인과 같은 조건)라 **빌드 타깃이 Android일 때만 에디터에서 컴파일된다.** 플러그인 콜백이 요청과 짝지어 오지 않아 번역 계층이 요청을 하나씩 보낸다. 확정은 소모성 Consume / 비소모성 Acknowledge, 소유 목록은 구매 조회의 승인된 비소모성, 기본 로컬 검증은 통과(`OneStoreReceiptValidator` — SDK가 라이선스 키로 서명 검증).
  - 상세: `Assets/FoundationDI/Runtime/Services/IAPService/README.md`.

- **LocalNotificationService** (`Services/LocalNotificationService/`): 로컬 알림 **예약 엔진**(BlockAway `LocalNotifications`에서 게임 규칙을 걷어냈다). 0.14.
  - **일정은 게임이 `ILocalNotificationPlanner`로 공급한다** — 등록된 planner 전부를 `container.All<>()`로 모아 합친다. 서비스는 언제 다시 예약할지(`Start` + 앱이 포커스를 잃을 때), 권한 1회 요청(`TryRequestPermissionOnce`, 창을 띄웠으면 true — 같은 때 리뷰 창을 피하는 데 쓴다), 켜기/끄기 영속화만 맡는다.
  - 예약은 늘 **전부 지우고 다시 넣는다**. 지난 시각은 서비스가 거르고, planner 예외는 그 planner에 가둔다. 알림 창구는 처음 쓸 때 만든다(모바일 알림 센터 초기화가 저사양에서 0.5~1초).
  - OS 창구는 `com.unity.mobile.notifications`가 있을 때만 옵셔널 어셈블리 `FoundationDI.MobileNotifications`(`FOUNDATIONDI_MOBILENOTIFICATIONS`, 마커 `Unity.Notifications.Unified`)가 `LocalNotifierRegistry`에 등록한다. 없거나 에디터면 `UnsupportedLocalNotifier`(권한 있음·예약 안 함). 권한 확인만 플랫폼 API — 공통 API `RequestPermission`은 창을 띄워 확인용으로 못 쓴다.
  - 빌드 직전 `MobileNotificationSettingsApplier`(`FoundationDI.MobileNotifications.Editor`)가 iOS 앱 시작 시 권한 요청을 끄고, Android 재부팅 뒤 재예약을 켜고, 설정의 작은 아이콘을 `fdi_notification_small`로 등록한다. 패키지가 drawable 목록 공개 API를 주지 않아 등록 여부는 `ProjectSettings/NotificationsSettings.asset` 텍스트로 본다(없는 ID를 지우면 경고가 나서).
  - **알림 데이터·연 알림·첫 권한 결과(0.16)**: `LocalNotification.Data`를 실어 예약하고, `Start`와 포커스 복귀 때 `ILocalNotifier.GetLastOpenedDataAsync`로 앱을 연 알림을 읽어 `Opened`로 알린다. OS가 같은 알림을 계속 돌려주므로 `ILocalNotificationStorage.TryMarkOpened`가 처음 보는 것만 통과시킨다. `PermissionAnswered`는 `TryRequestPermissionOnce` 경로에서만(설치마다 한 번).
  - **게임 저장소·채널 문구(0.16)**: `ILocalNotificationStorage`를 등록 호출보다 먼저 등록하면 그것을 쓴다(`HasBinding`) — 켜기/끄기를 게임 세이브에 두던 프로젝트가 유저 설정을 잃지 않고 옮겨 온다. `configureOptions`는 창구를 처음 만들 때 불러 채널 이름·설명을 현지화한다(ID는 그대로).
  - 호스트에 2.5.0을 설치했다(심볼 동기화가 켬). 이식 후 실기 미검증.
  - 상세: `Assets/FoundationDI/Runtime/Services/LocalNotificationService/README.md`.
- **ReviewService** (`Services/ReviewService/`): OS 앱 내 리뷰 창구(BlockAway `IStoreReview` 이식). 0.14.
  - **언제 부를지는 게임이 정한다** — `Prepare()`(Android는 ReviewInfo를 미리 받음) / `Request()`(요청을 보냈으면 true, 창이 떴다는 뜻은 아님). 우리 팝업으로 먼저 묻지 않는다(Google·Apple 정책).
  - `StoreReviewFactory`가 `#if` 없이 `Application.platform`으로 고른다: Android JNI(`ReviewManagerFactory`) / iOS `Device.RequestStoreReview` / 에디터 로그만. Android Task 결과는 UI 스레드로 와서 `IMainThreadDispatcher`로 넘기며, **디스패처는 Android 창구를 만들 때만 해석한다**(EditMode에서 해석하면 러너의 `DontDestroyOnLoad`가 던진다).
  - **Play Review 의존성 XML은 `ReviewServiceSettings.UsePlayInAppReview`로 생성·삭제한다**(`Assets/FoundationDI.Data/Editor/FoundationDIPlayReviewDependencies.xml`, UMP와 같은 이유). 꺼져 있으면 Android에서 창을 띄우지 않는다(ClassNotFound 회피). 창구 생성 실패는 이후 요청을 `false`로 끝낸다.
  - 상세: `Assets/FoundationDI/Runtime/Services/ReviewService/README.md`.

- **AppUpdateService** (`Services/AppUpdateService/`): 스토어 새 버전 확인 + 스토어 이동(서버 없음). 0.20. Google Play·App Store만(원스토어는 공개 조회 API가 없어 제외).
  - **서비스는 확인과 이동만 한다** — 언제 확인할지·팝업·강제 여부는 게임이 정한다. 결과는 `Status`(Available/UpToDate/Unknown) + `DaysSinceRelease` + `Priority`(Android 전용). 실패는 던지지 않고 `Unknown`.
  - **강제 업데이트는 `Available`일 때만 막아야 한다** — 단계적 출시에서 빠진 유저, iTunes Lookup CDN 캐시가 늦은 유저, 새 버전의 최소 iOS를 못 맞추는 기기(서비스가 `UpToDate`로 답한다)는 스토어에 새 버전이 보이지 않아 갇힌다. 최소 버전 비교는 `AppVersion.Compare`(마디별 숫자 비교, 숫자 아닌 마디면 null).
  - Android는 확인만 Play In-App Updates(JNI `PlayAppUpdateStore`)로 하고 이동은 `market://` 페이지다 — 인앱 업데이트 흐름은 쓰지 않는다. Play 스토어 설치본에서만 동작(사이드로드는 Task 실패 → `Unknown`). 의존성 XML은 `Use Play App Update`로 생성·삭제(ReviewService와 같은 이유). `UpdateAvailability`는 `PlayAppUpdateMapper`로 번역하고 `updatePriority`는 `UPDATE_AVAILABLE`일 때만 싣는다(그때만 정의된 값).
  - iOS는 `itunes.apple.com/lookup?bundleId&country`(`AppStoreAppUpdateStore`, HTTP seam). 국가는 설정값 — 비우면 미국 스토어라 미국 미출시 앱은 늘 `Unknown`. `OpenStore`는 마지막 조회의 `trackId`를 쓰므로 확인을 한 번 성공한 뒤에만 열린다.
  - 실기 미검증.
  - 상세: `Assets/FoundationDI/Runtime/Services/AppUpdateService/README.md`.

- **PoolManager** (`Managers/PoolManager/`): 키 기반 GameObject 오브젝트 풀. **프리팹 로드는 `IResourceService`에 위임한다.** `ObjectPool<IPoolItem>` 기반이며 `PoolData`가 풀을, `PoolItem`(MonoBehaviour)이 풀 항목 생명주기 콜백(`OnGetItem`/`OnReleaseItem` 등)과 지연 반환(`Release(delay)`)을 담당. 풀 루트는 `DontDestroyOnLoad`가 아니라 씬 스코프에 귀속시켜 씬 언로드 시 함께 정리된다. 생성 시 계층 전체에 DI를 주입하며, **주입 실패는 인스턴스 단위로 격리**된다(격리가 없으면 생성 콜백이 반환하지 못해 인스턴스가 씬에 고아로 남는다). **`Prewarm(key, count)`는 `ObjectPool`을 거치지 않고 생성 콜백(`CreateItem`)만 불러 바로 `Release`한다** — `Get`→`Release`로 흉내 내면 `OnGetItem`(활성화)이 불필요하게 돈다. 그래서 Prewarm 인스턴스는 `OnCreateItem` → `OnReleaseItem` 순서로 콜백을 받는다.
- **TutorialManager** (`Managers/TutorialManager/`): 조건 기반 튜토리얼 진행 엔진. "1레벨 시작 시 조작 안내, 3레벨에서 새 시스템, 5레벨에서 특정 아이템 등장 시" 같이 **게임 조건에 따라 나뉘어 발동**하는 튜토리얼을 다룬다. `Service`가 아니라 `Manager`인 이유는 씬 수명이기 때문이다(PoolManager와 같은 자리).
  - **시퀀스는 순차 리스트가 아니라 조건부 후보 집합**이다. 각 `TutorialSequence`가 자기 `StartTrigger`로 발동하며, 앞의 것이 끝나서 뜨는 게 아니다. 한 번에 하나만 실행되고 겹치면 `Order` 오름차순 대기열로 직렬화한다.
  - **진행도는 인덱스가 아니라 시퀀스 ID로 저장한다** — 시퀀스를 중간에 추가·삭제해도 기존 유저 진행도가 어긋나지 않는다. `ITutorialProgressStorage`(기본 `PlayerPrefsTutorialProgressStorage`) seam.
  - **두 층 분리**: 진행 규칙은 순수 C#(`TutorialManager`/`TutorialSequence`/`TutorialStep`)이라 씬·프리팹 없이 EditMode에서 전부 테스트되고, 씬 오써링은 얇은 MonoBehaviour 어댑터(`TutorialSequenceBehaviour`/`TutorialStepBehaviour`)가 인스펙터 데이터를 넘기기만 한다.
  - **트리거는 arm/disarm 구독 모델** (`ITutorialTrigger`, `Awaitable` 아님) — `IMessageService.Subscribe`가 구독 모델이고, `[SerializeReference]` 객체라 생성자 주입이 안 되며(의존은 `Arm`의 `TutorialTriggerContext`로 받는다), 테스트 검증이 호출 확인으로 끝나기 때문. 기본 4종 `Auto`/`Manual`/`ButtonClick`/`MessageTrigger<T>`. **Collision/Distance는 일부러 뺐다**(프레임 펌프와 물리 가정을 엔진에 끌어들인다).
  - **`MessageTrigger<T>`는 구체 서브클래스 한 줄**로 인스펙터 드롭다운에 뜬다. 게임 코드는 원래 발행하던 메시지만 발행하고 튜토리얼을 모른다.
  - **타깃은 `TutorialTargetRef`(직접 참조 | 키)** — UINavigator가 런타임 생성하는 View 내부 버튼도 `TutorialTarget` 컴포넌트가 키로 등록해 가리킬 수 있다. **모듈은 타깃을 리페어런팅하지 않고 스크린 rect만 추적**하므로 `UIRoot`가 씬과 함께 파괴돼도 타깃 소실/복귀를 `TutorialTargetHandle`이 흡수한다.
  - **시계는 `ITutorialClock` seam** — EditMode에서 `Awaitable.WaitForSecondsAsync`/`NextFrameAsync`가 완료되지 않아 지연 경로를 테스트할 수 없기 때문이다.
  - **연출은 인터페이스만 개방** — `ITutorialModule` + 기본 2종(`HighlightModule`, `HandPointerModule`). 나머지는 `TutorialModuleBehaviour`를 상속해 프로젝트가 만든다.
  - `RegisterTutorialManager`는 **씬 `IInstaller`에 등록한다** — 씬 수명이 원래 자리다. (VContainer 시절에는 `InjectorService`가 정적 리졸버 하나를 공유해 루트에 붙들어 둬야 했지만, Reflex는 씬 컨테이너로 씬을 주입하므로 그 제약이 없다.)
  - 상세: `Assets/FoundationDI/Runtime/Managers/TutorialManager/README.md`.
- **UINavigator** (`Managers/UINavigator/`): uGUI 기반 UI 시스템. 네임스페이스 `DarkNaku.FoundationDI`.
  - **빌더 API**: `_ui.Page<TPresenter>()` / `Popup<TPresenter>()` / `Overlay<TPresenter>()` → 인스턴스 즉시 반환 + Show 자동 enqueue (`.Show()` 별도 호출 불필요) → 같은 프레임 내 `.WithParams(params)` / `.OnAfterShow(...)` / `.WithTransition(...)` 동기 체인. 빌더는 `UIPresenterExtensions`의 확장 메서드라 수신자에서 타입이 추론되어 **콜백 파라미터와 체인 반환이 선언한 Presenter 타입 그대로**다. `.WithOverlay(...)`만 타입 인자 추론이 불가능해 인스턴스 메서드로 남았고 반환값 없이 문으로 쓴다.
  - **표시 모드**: Presenter 타입으로 컴파일 타임 고정 — `UIPagePresenter<TView>`(단일 교체) / `UIPopupPresenter<TView>`(LIFO 스택. `Popup<T>(reuse: true)`면 열려 있거나 대기 중인 같은 타입을 돌려주고 맨 위로 — 닫기 요청됐거나 닫히는 중인 것은 제외. 열린 스택 `Popups`·변경 알림 `PopupsChanged`, 0.25) / `UIOverlayPresenter<TView>`(Popup 기준 Above/Below 상주). View 공통 기반 `UIView : MonoBehaviour`.
  - **`OperationQueue`**: 모든 Show/Hide 전환을 단일 큐로 순차 직렬화 → race 조건 제거.
  - **prefab 매핑**: `[UIPrefab("키")]` 속성을 Presenter 타입에 부착. 로딩은 `IResourceService`에 위임(Resources/Addressables 중 어느 쪽이든 등록된 `IResourceProvider`가 결정).
  - **Presenter는 매 표시마다 새로 생성**(인스턴스 캐시 없음, `OnInitialize` 재실행) — **View는 프리팹 키로 풀링**되어 재사용됨. `Prewarm<T>(count)`로 View를 풀에 미리 만들어 첫 표시의 생성 비용을 없앨 수 있다(0.25.1).
  - **씬 수명**: 씬 `IInstaller`가 소유한다. 루트 캔버스는 활성 씬에 붙고 씬 언로드 시 캔버스·풀·프리젠터가 함께 파괴된다. 정리 경로는 `Dispose()` 하나뿐이다.
  - **트랜지션**: `IUITransition` 추상화 + 기본 3종 MonoBehaviour 컴포넌트(`FadeTransition`/`ScaleTransition`/`SlideTransition`, 공통 기반 `UITransitionBehaviour`). 트윈 라이브러리 비의존 — `Awaitable` 자체 보간(`AnimationCurve` 인스펙터 커스터마이즈). 폴백 `NoopTransition`(즉시). 해석 우선순위: 빌더 오버라이드 > View의 트랜지션 컴포넌트 > Noop.
  - **뒤로 가기(0.23)**: `IUINavigator.Back()` — 맨 위 팝업 → (팝업 없으면) 현재 페이지 순으로 `UIPresenter.OnBack()`("소비했는가")을 묻고, 아무도 소비하지 않으면 `BackUnhandled`. 팝업 기본은 닫기, 그 외 `false`. 큐가 busy면 삼킨다(팝업은 요청 다음 프레임에 스택에 들어가므로 그 사이 입력이 페이지로 떨어지지 않게). 키 감지는 씬 수명 `UIRoot.Update` → `IBackKeySource`(`FOUNDATIONDI_INPUTSYSTEM`이면 `Keyboard.escapeKey`, 아니면 레거시 `Input`). `FoundationDI.asmdef`가 `versionDefines`로 이 심볼을 정의하고 `Unity.InputSystem`을 참조한다(없으면 Unity가 무시). `UINavigatorSettings.HandleBackKey`로 끈다.
  - **DI 등록**: `builder.RegisterUINavigator(settings)` 확장 메서드(**씬** `ContainerScope`에서, `IResourceService` 등록 이후에 호출). Presenter/View는 Reflex가 주입.
  - **에디터 도구**(`Assets/FoundationDI/Editor/UINavigator/`): `Tools/FoundationDI/UI/Create UI Root Prefab`(루트 프리팹 생성) · `Create UI Element...`(View/Presenter 스크립트 + 프리팹 생성 마법사).
  - 상세: `Assets/FoundationDI/Runtime/Managers/UINavigator/README.md`.

### 씬 저작 컴포넌트 (`Assets/FoundationDI/Runtime/Components/`)
서비스를 소비하는 씬 저작용 위젯이 사는 자리다(서비스도 매니저도 아니다).

- **UIButton** (`Components/UIButton.cs`): uGUI `Button` 상속. 클릭 시 SFX + 햅틱 `Impact`.
  - **서비스는 선택적 주입**이다 — `[Inject]` 필드가 아니라 `[Inject] Construct(IServiceResolver)`로 리졸버를 받아 `TryResolve`한다. `[Inject]` 필드로 받으면 미등록 서비스 하나가 Reflex의 `FieldInjector`에서 예외를 내는데, 씬 주입 경로에는 컴포넌트별 try/catch가 없어 **그 뒤 순번 전체의 주입이 막힌다**. `MusicZone`/`OutputVolumeSlider`/`TutorialTarget`/`TutorialSequenceBehaviour`도 같은 이유로 같은 형태다.
  - 주입은 Reflex가 담당한다 — 씬 배치분은 `ContainerScope`가, 런타임 생성분은 `PoolManager`/`UINavigator`가 `InjectGameObject`로 채운다. `PoolManager`는 자체 try/catch로 인스턴스 단위 격리를 유지한다.
  - 발동 지점은 `onClick` 리스너다. `Button.Press()`가 `OnPointerClick`/`OnSubmit` 양쪽을 지나므로 리스너 하나로 전부 커버된다.
- **UIStateButton** (`Components/UIStateButton.cs`): `UIButton` 상속 + 상태별 이미지/텍스트 스왑.
  - **자체 `UIButtonState` enum을 쓴다** — uGUI의 `Selectable.SelectionState`는 `protected` 중첩 enum이라 공개 API·테스트에서 쓸 수 없다. 순서가 같아도 캐스팅하지 않고 명시적 `switch`로 번역한다.
  - **폴백 규칙**: `그 상태가 오버라이드 → Normal이 오버라이드 → 기준값 → 아무것도 안 씀`. 폴백 대상이 **`Normal`이라는 게 핵심**이다. `Selected`를 `Highlighted`로 떨어뜨리면 uGUI가 클릭한 버튼을 선택 상태로 남기기 때문에 모바일에서 탭한 버튼이 계속 하이라이트된 채 남는다.
  - 스왑 세트는 `Selectable`을 전혀 모르는 순수 타입이라 EditMode에서 단독 테스트된다.
- **UIScaleButton** (`Components/UIScaleButton.cs`): `UIButton` 상속 + 호버 확대 / 누름 축소.
  - **스케일은 지정한 자식(`_scaleTarget`)에만 건다.** uGUI 레이캐스트 영역은 `Graphic`의 rect에 트랜스폼 스케일이 곱해진 것이라, 버튼 자신을 축소하면 히트 영역이 같이 줄어 경계에서 `축소→exit→확대→enter→축소` 진동이 난다. 클릭용 `Image`는 버튼 본체에 남기고 시각 요소만 자식으로 내린다. 타깃 하위에 `raycastTarget`이 켜진 `Graphic`이 있으면 같은 문제가 재발하므로 인스펙터가 경고한다(TMP는 기본이 켜짐).
  - **`SelectionState`를 쓰지 않고 포인터 안/밖·누름을 직접 추적한다.** uGUI 우선순위가 `Pressed > Selected > Highlighted`라 PC에서 클릭 후 떼면 `Selected`로 남아 `Highlighted`로 돌아오지 않는다(`UIStateButton`의 `_deselectOnClick`이 우회하던 그 문제).
  - **`localScale` 쓰기는 `Application.isPlaying`일 때만.** 직렬화 프로퍼티라 `[ExecuteAlways]`인 `Selectable`의 에디터 상태 전이에서 값이 프리팹에 구워진다. 그래서 `Update`/`OnEnable`/`OnDisable`/`DoStateTransition`이 전부 가드되고, 로직은 `RefreshTarget()`/`Tick(deltaTime)`(둘 다 `internal`)로 노출돼 EditMode에서 프레임 펌프 없이 검증된다.
  - 배율은 자식의 원래 `localScale`에 곱해지고, 목표가 도중에 바뀌면 현재 값에서 이어서 보간한다.
  - 상세: `Assets/FoundationDI/Runtime/Components/README.md`.
- **누르고 있기 반복(0.23)**: `UIButton`의 `_repeatWhileHeld` 옵션이라 `UIScaleButton`/`UISwapButton`도 상속으로 얻는다. 그래서 `UIButton.Update`는 `protected virtual`이고 하위는 `base.Update()`를 부른다. 로직은 `internal TickRepeat(dt)`(이름이 `UIScaleButton.Tick`과 겹치지 않게)로 EditMode에서 검증한다. 반복이 났으면 떼는 순간의 `OnPointerClick`을 버린다.

### SDK 스크립팅 심볼 자동 관리

3사 SDK 어댑터를 게이트하는 `FOUNDATIONDI_*` 심볼은 **손으로 정의하지 않는다.** `Assets/FoundationDI/Editor/SdkDefines/`의 `SdkDefineSynchronizer`가 도메인 리로드마다 SDK 대표 어셈블리의 존재 여부를 보고 Android/iOS/Standalone 심볼을 켜거나 끈다.

- 관리 대상은 `SdkDefineTable.Entries` 한 곳에 있다. 어댑터를 추가하면 여기에 한 줄 넣는다(심볼·마커 어셈블리·표시 이름·어댑터 어셈블리·보존할 SDK 어셈블리).
- **관리 대상 심볼만 건드린다** — `LEVELPLAY_DEPENDENCIES_INSTALLED` 같은 남의 심볼은 순서까지 보존한다.
- `FOUNDATIONDI_ADMOB`는 어댑터 어셈블리가 없어 표에서 일부러 빠져 있다. 켜면 `AdProviderFactory`가 "creator 없음" 에러를 낸다.
- 계산은 순수 함수 `SdkDefineSynchronizer.Resolve(current, present)`로 분리돼 EditMode에서 검증된다. 쓰기는 값이 실제로 달라질 때만 일어난다(안 그러면 재컴파일 무한 루프).
- 옵트아웃은 `Tools/FoundationDI/SDK Defines/Auto Manage` 토글(EditorPrefs).

공통 패턴: 에셋 로딩은 `IResourceService`에 위임한다(`UINavigator`, `PoolManager`). `ResourceService`가 등록된 `IResourceProvider`(Resources/Addressables)로 실제 로드를 수행하고 키 단위 캐싱·참조 카운팅으로 핸들 생명주기를 한 곳에서 관리한다. SoundService는 `SoundData`가 `AudioClip`을 컴파일 타임 직접 참조로 보유하므로 이 패턴에 해당하지 않는다.

### IL2CPP 스트리핑에서 어댑터 보존

코어는 옵셔널 어댑터 어셈블리를 참조할 수 없어(순환) 어댑터는 참조 그래프상 섬이 된다. IL2CPP
링커는 닿지 않는 어셈블리를 통째로 걷어내므로, 그대로 두면 `[RuntimeInitializeOnLoadMethod]`
등록이 실기 빌드에서 아예 일어나지 않아 AdService·AnalyticsService가 **조용히 Dummy provider로 떨어진다**.
(IAPService는 0.11.0부터 게임 코드가 직접 참조하는 어셈블리라 섬이 아니지만, SDK 어셈블리 보존을 위해 같은 표에 있다.)
에디터에서는 재현되지 않는다.

- **패키지에 link.xml 파일을 두는 방법은 통하지 않는다.** 에디터의 수집 지점은
  `AssemblyStripper.GetUserBlacklistFiles` 하나뿐이고 구현이
  `Directory.GetFiles("Assets", "link.xml", SearchOption.AllDirectories)`라 `Assets/` 아래만
  본다. UPM 설치 시 패키지는 `Library/PackageCache/`에 있어 읽히지 않는다.
- `Assets/FoundationDI/Editor/Linker/FoundationDILinkXmlGenerator`가 `IUnityLinkerProcessor`로
  빌드마다 link.xml을 생성해 넘긴다. 내용은 `SdkDefineTable.Entries`의
  `AdapterAssembly`/`PreservedAssemblies`에서 나온다 — **어댑터를 추가하면 그 한 줄이 심볼
  동기화와 링커 보존 양쪽을 동시에 채운다.**
- 어댑터만 보존해서는 부족하다. MAX/LevelPlay/Adjust는 네이티브가 `UnitySendMessage`로 이름을
  찍어 관리 코드를 되부르므로 링커가 그 사용을 볼 수 없다 — SDK 어셈블리도 통째로 보존한다.
- 각 어댑터 폴더의 `AssemblyInfo.cs`에 `[assembly: AlwaysLinkAssembly]`가 2차 방어선으로 있다.
- 표 누락은 `FoundationDILinkXmlTest`가 asmdef와 대조해 EditMode에서 잡는다(스트리핑 자체는
  EditMode에서 재현 불가).


### iOS 빌드 후처리

`Info.plist`와 Xcode 프로젝트를 만지는 `[PostProcessBuild]`가 넷이며, 같은 산출물을 각자 읽고
쓰므로 우선순위로 줄을 세운다 — `FDI_HapticiOSPostProcess`(999) → `AttIosPostProcess`(1000) →
`IosExportCompliance`(1001) → `UmpPostProcess`(1002, AdMob 앱 ID·Firebase 수집 기본값). **새 후처리를
추가하면 그 뒤 번호를 준다.**

- `IosExportCompliance`(`Editor/Build/`)는 `ITSAppUsesNonExemptEncryption = false`를 넣는다.
  이 키가 없으면 TestFlight 업로드마다 App Store Connect가 "수출 규정 관리 문서 누락"을 띄워
  그 빌드를 제출도 외부 테스터 배포도 할 수 없다. 유니티 플레이어 설정에 자리가 없어 후처리로만
  넣을 수 있다.
- **끄는 스위치가 정적 프로퍼티(`IosExportCompliance.Enabled`)인 이유는 빌드 스크립트가 제어
  지점이기 때문이다.** `BuildPipeline.BuildPlayer` 앞에 대입하면 같은 도메인에서 후처리까지
  이어진다. 스크립팅 심볼이면 값을 바꿀 때마다 도메인 리로드를 기다려야 하고, 설정 에셋이면
  로드·수정·저장을 거쳐야 한다.
- `false`는 "면제 대상 외 암호화를 쓰지 않는다"는 **신고**다. 자체 암호화를 넣은 프로젝트에는
  거짓이 되므로 `true` 경로는 일부러 열지 않았다 — 애플 발급 `ITSEncryptionExportComplianceCode`가
  따로 필요하고, 그런 프로젝트는 스위치를 끄고 자기 후처리로 넣는다.
- 이미 키가 있는 plist는 값과 무관하게 덮지 않는다(`ShouldDeclare`). 다른 후처리가 넣은 `true`를
  `false`로 뒤집으면 조용히 허위 신고가 되고, 되돌아간 것처럼 보이지도 않아 발견이 늦다.

### 네임스페이스
런타임 코드는 `DarkNaku.FoundationDI` 단일 네임스페이스로 통일한다(UIManager 리뉴얼로 구 `FoundationDI` 네임스페이스는 제거됨). 새 코드를 추가할 때 같은 디렉터리의 기존 파일이 쓰는 네임스페이스를 따른다.

### 기타 의존성
Director(DarkNaku의 씬/플로우 라이브러리), Input System, URP 2D가 구성되어 있다. **트윈 라이브러리는 쓰지 않는다** — UINavigator의 트랜지션은 `Awaitable` 자체 보간이다.

# SERVICE ARCHITECTURE (프로젝트 규약)

새 서비스나 시스템을 만들 때는 기존 서비스 패턴을 따른다. 위치: `Assets/FoundationDI/Runtime/Services/<ServiceName>/`.

## 서비스 작성 규약

- 네임스페이스는 `DarkNaku.FoundationDI`.
- `IXxxService : IDisposable` 인터페이스 + `XxxService` 구현 클래스 쌍으로 작성한다.
- 손 조립 `XxxService.Create(...)`(또는 public 생성자)를 먼저 만들고, Reflex 등록 확장 메서드는 `Runtime/DI/Reflex/XxxServiceRegistration.cs`(`FoundationDI.Reflex`)에 두어 `Create`를 부르게 한다. 게임 쪽은 `RootInstaller.InstallBindings`에서 `builder.RegisterXxxService(...)`로 등록한다. `using Reflex.Enums;`와 `using UnityEngine;`을 함께 쓰면 `Resolution`이 모호해지므로 `using Resolution = Reflex.Enums.Resolution;` 별칭을 넣는다.
- **테스트 가능성을 위한 seam 분리**: 외부 의존(Addressables, 파일 IO 등)은 `IXxxProvider` 같은 인터페이스로 추상화하고, 기본 생성자는 실제 구현을 주입하고 별도 생성자는 인터페이스를 주입받게 한다. EditMode 단위 테스트는 NSubstitute로 이 seam을 대체해 외부 의존 없이 검증한다.
- 테스트 어셈블리는 `FoundationDI.Tests`(EditMode, `overrideReferences: true`, `nunit.framework.dll`/`NSubstitute.dll`/`Castle.Core.dll` precompiled 참조)를 사용한다.

## 리소스 로딩은 ResourceService에 위임한다

- **에셋 로딩이 필요한 모든 서비스/시스템은 직접 `Addressables`/`Resources`를 호출하지 말고 `IResourceService`에 위임한다.** (Addressables 호출과 핸들 생명주기가 한 곳에서 참조 카운팅으로 관리되도록.)
- 등록은 `builder.RegisterResourceService(ResourceBackend.Resources|Addressables)` 한 줄(provider + 서비스, Singleton·Lazy).
- `IResourceService` API: `Awaitable<T> LoadAsync<T>(string key)`, `T Load<T>(string key)`(동기, `WaitForCompletion`), `void Release(string key)`, `Dispose()`. 모두 `where T : UnityEngine.Object`.
- 키 단위 캐싱 + 참조 카운팅: 로드 1회 ↔ `Release` 1회 짝을 맞춘다. 참조가 0이 되면 실제 핸들이 해제된다.
- 같은 키 동시 `LoadAsync`는 내부에서 중복 제거되어 Addressables 로드가 1회만 발생한다.
- ResourceService가 캐시·반환하는 것은 **에셋 원본**이다(인스턴스 아님). 프리팹은 받아서 호출자가 `Instantiate`한다.
- 상세 사용법·API·매뉴얼: `Assets/FoundationDI/Runtime/Services/ResourceService/README.md`.
- 알려진 범위 외 항목(설계 시 참고): 에러 처리 미구현(로드 중 예외 시 대기 호출자 미완료 가능), 스레드 안전성 없음(메인 스레드 전제).

> `PoolManager`는 이미 `IResourceService` 위임으로 전환됐다. `SoundService`는 `SoundData`가 `AudioClip`을 컴파일 타임 직접 참조로 보유하므로 위임 대상이 아니다.
