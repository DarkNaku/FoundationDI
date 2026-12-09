# UINavigator

uGUI 기반 UI 표시/전환 시스템입니다. Presenter 타입으로 표시 모드(Page/Popup/Overlay)를 컴파일 타임에 고정하고, 모든 Show/Hide 전환을 단일 큐로 순차 직렬화합니다. 프리팹 로딩은 공용 [`IResourceService`](../../Services/ResourceService/README.md)에 위임하며, 백엔드(Resources/Addressables)는 어떤 `IResourceProvider`를 등록했는지로 결정됩니다.

- **3가지 표시 모드** — Page(단일 교체), Popup(LIFO 스택·모달), Overlay(상주, Popup 기준 Above/Below)
- **빌더 체인** — `Page<T>()` 즉시 인스턴스 반환 + Show 자동 enqueue → 같은 프레임 `.WithParams()/.OnAfterShow()/.WithTransition()` 동기 체인. 콜백 파라미터와 체인 반환은 **선언한 Presenter 타입 그대로**다(확장 메서드라 수신자에서 추론). `WithOverlay()`는 체인이 아니라 문으로 쓴다
- **전환 직렬화** — `OperationQueue`로 모든 전환을 순차 처리(race 제거)
- **Presenter는 매 표시마다 새로 생성, View는 풀 재사용** — Presenter 인스턴스 캐시는 없음. `Page/Popup/Overlay<T>()`마다 새 Presenter 생성 + `OnInitialize` 재실행. View만 프리팹 키로 풀링되어 재사용됨.
- **씬 수명 캔버스** — 루트 Canvas는 자신을 만든 씬에 속한다. `UINavigatorSettings.RootPrefab`을 인스턴스화하며(렌더 모드/CanvasScaler/레이어는 프리팹이 결정), 미지정 시 코드 기본값(ScreenSpaceOverlay/1920x1080)으로 폴백. 씬이 언로드되면 캔버스·풀·프리젠터가 함께 파괴된다.
- **WithOverlay** — Page/Popup과 오버레이를 동시에 노출(동시 애니메이션). `persistent` 옵션으로 페이지 전환 간 깜빡임 없이 유지.
- **트랜지션 추상화** — `IUITransition` + 기본 3종(Fade/Slide/Scale) MonoBehaviour 컴포넌트(공통 기반 `UITransitionBehaviour`), 폴백 Noop. Slide/Scale은 배경(Image)·컨텐츠 분리 연출 지원.

---

## 사용법

### 1) DI 등록 (Reflex)

`RegisterUINavigator` 호출 **전에 `IResourceService`가 등록**되어 있어야 합니다(프리팹 로드를 위임). **`RegisterUINavigator`는 씬 `IInstaller`에서 호출합니다** — UINavigator는 씬 수명(루트 캔버스가 자신을 만든 씬에 속하고, 씬이 언로드되면 캔버스·풀·프리젠터가 함께 파괴됨)이기 때문입니다. `IResourceService`는 프로젝트 루트 `IInstaller`에 남겨도 됩니다(자식인 씬 스코프가 부모에서 해결합니다).

```csharp
using Reflex;
using Reflex.Unity;
using DarkNaku.FoundationDI;

public class RootInstaller : MonoBehaviour, IInstaller
{
    public void InstallBindings(ContainerBuilder builder)
    {
        // 프리팹 로드 백엔드는 인자로 고른다(기본 Resources, ResourceBackend.Addressables 등).
        builder.RegisterResourceService();
    }
}

// 씬에 배치되는 스코프. UINavigator를 여기서 등록하면 씬 수명을 갖는다.
public class SceneInstaller : MonoBehaviour, IInstaller
{
    // 인스펙터에서 Assets/Settings/UINavigatorSettings.asset 을 연결한다.
    public UINavigatorSettings settings;

    public void InstallBindings(ContainerBuilder builder)
    {
        // IResourceService는 부모(루트 컨테이너)에서 해결된다.
        builder.RegisterUINavigator(settings);
    }
}
```

> **Reflex 없이 쓰기(0.26)** — `UINavigator.Create(settings, resource, resolver)` — 씬 수명이라 씬을 떠날 때 `Dispose()`를 부른다(그래서 구체 타입 `UINavigator`를 돌려준다). 프레젠터가 서비스를 받으려면 `IServiceResolverReceiver`를 구현한다 — `[Inject]`는 Reflex 전용이다. 자세한 내용은 [패키지 README](../../../README.md#reflex-없이-쓰기).

> `IResourceService`가 부모(루트 컨테이너)에서 해결되려면 루트 컨테이너에 그것이 등록돼 있어야 합니다. Reflex는 씬 컨테이너를 **항상** 루트 컨테이너의 자식으로 만들고(`Container.RootContainer.Scope(...)`), 루트 컨테이너는 `Resources/ReflexSettings.asset`의 `RootScopes`에 등록된 프리팹들의 `IInstaller`로 구성됩니다. 부모 연결을 손으로 지정할 일은 없습니다 — 루트 인스톨러에 `IResourceService`를 등록했는지만 확인하세요.

> 백엔드는 `IResourceProvider` 구현체 선택으로 결정됩니다. 호스트 샘플은 `ResourcesProvider`(Resources)를 쓰며, Addressables는 선택입니다.

> 캔버스 렌더 모드/기준 해상도를 커스터마이즈하려면 `settings.RootPrefab`에 루트 프리팹을 연결하세요(만드는 법은 아래 [에디터 워크플로](#에디터-워크플로-디자이너용) 1번 참고). 비워두면 코드 기본값으로 동작합니다.

### 2) View와 Presenter 정의

`UIView`를 상속한 View(프리팹 루트에 부착)와, 표시 모드에 맞는 Presenter를 작성합니다. Presenter에 `[UIPrefab("키")]`로 프리팹 로드 키를 지정합니다.

```csharp
using DarkNaku.FoundationDI;

public class TitleView : UIView { }

[UIPrefab("UI/Title")]               // IResourceService.Load<GameObject>("UI/Title")로 로드
public class TitlePresenter : UIPagePresenter<TitleView>
{
    // 패키지를 다른 어셈블리에서 파생하므로 protected override로 선언한다.
    protected override void OnAfterShow() { /* 표시 직후 */ }
}
```

### 3) 표시 (Page / Popup / Overlay) + 빌더 체인

호출 즉시 인스턴스가 반환되고 Show가 자동으로 큐에 등록됩니다(`.Show()` 호출 불필요). 같은 프레임에 빌더 메서드를 체인할 수 있습니다.

```csharp
public class Example
{
    private readonly IUINavigator _ui;
    public Example(IUINavigator ui) => _ui = ui;

    public void Open()
    {
        _ui.Page<TitlePresenter>()
           .OnAfterShow(p => Debug.Log("표시 완료"));

        _ui.Popup<ConfirmPresenter>()
           .WithParams(new ConfirmParams("정말 삭제할까요?"))   // IConfigurable<TParams> 필요
           .WithTransition(_fadeTransition);               // per-show 트랜지션 오버라이드
    }
}
```

### 4) 닫기

Presenter의 `Hide()`로 숨깁니다. Hide되면 View는 풀로 반환되어 재사용됩니다. Presenter 인스턴스 자체는 캐시되지 않으므로 다음 표시 때 새로 생성됩니다.

```csharp
presenter.Hide();    // 숨김 요청(큐에 enqueue) + View 풀 반환
```

### 5) 파라미터 전달

`IConfigurable<TParams>`를 Presenter에 구현하면 `.WithParams(params)`로 값을 주입할 수 있습니다.

```csharp
public readonly struct ConfirmParams { public readonly string Message; public ConfirmParams(string m) => Message = m; }

[UIPrefab("UI/Confirm")]
public class ConfirmPresenter : UIPopupPresenter<ConfirmView>, IConfigurable<ConfirmParams>
{
    private ConfirmParams _params;

    // Configure는 View 바인딩 전에 동기 호출되므로 View에 접근하지 말고 params만 저장한다.
    public void Configure(ConfirmParams p) => _params = p;

    protected override void OnBeforeShow() => View.SetMessage(_params.Message);
}
```

---

### 6) 뒤로 가기 (Android 뒤로 · Esc)

`UIRoot`가 매 프레임 뒤로 키를 확인해 `IUINavigator.Back()`을 부릅니다. Input System이 있으면 `Keyboard.escapeKey`(Android 뒤로 버튼이 Escape로 들어옵니다), 없으면 `Input.GetKeyDown(KeyCode.Escape)`를 씁니다.

처리 순서: **맨 위 팝업 → (팝업이 없으면) 현재 페이지 → 둘 다 소비하지 않으면 `BackUnhandled`**. 팝업이 있으면 그 아래 페이지에는 묻지 않습니다.

`OnBack()`의 반환값은 "이 입력을 소비했는가"입니다.

| 대상 | 기본 동작 |
| --- | --- |
| Popup | 자기 닫기(`Hide()`) 후 `true` |
| Page / Overlay | 처리하지 않음(`false`) → `BackUnhandled` |

```csharp
// 닫히면 안 되는 팝업(강제 선택 등): 닫지 않고 삼킨다.
protected override bool OnBack() => true;

// 종료 확인은 게임이 붙인다.
_ui.BackUnhandled += () => ShowQuitConfirm();
```

- 전환이 진행 중이면 입력을 삼킵니다(`true`, 이벤트 없음). 팝업은 요청 다음 프레임에야 스택에 들어가므로, 연 직후 누른 뒤로 가기가 아래 페이지로 떨어져 종료 확인을 띄우는 일을 막습니다.
- 키 감지를 게임이 직접 하려면 `UINavigatorSettings.HandleBackKey`를 끄고 `Back()`을 직접 부릅니다. 화면에 그린 뒤로 버튼에서 불러도 됩니다.
- **additive 씬으로 내비게이터가 둘 이상이면 하나만 `HandleBackKey`를 켭니다.** 루트마다 같은 키를 같은 프레임에 감지하므로, 둘 다 켜 두면 한쪽 팝업이 닫히면서 다른 쪽이 `BackUnhandled`(종료 확인)를 동시에 낼 수 있습니다. 나머지 씬의 뒤로 가기는 켜 둔 쪽이 게임 규칙에 맞게 `Back()`을 넘겨 줍니다.

## 에디터 워크플로 (디자이너용)

### 1) 루트 프리팹 만들기 (프로젝트당 1회)

`Tools/FoundationDI/UI/Create UI Root Prefab` → 저장 위치 선택 → 생성된 프리팹을
`UINavigatorSettings`의 **Root Prefab**에 연결합니다. 캔버스 렌더 모드, `CanvasScaler`,
기준 해상도, 레이어 구성은 전부 이 프리팹이 결정합니다. 비워두면 코드 기본값
(ScreenSpaceOverlay / ScaleWithScreenSize / Expand / 1920x1080)으로 폴백합니다.

### 2) 새 UI 요소 만들기

`Tools/FoundationDI/UI/Create UI Element...` → 이름과 모드(Page/Popup/Overlay) 입력 → Create.

생성되는 것:

| 산출물 | 예시(이름 `Shop`, Popup) |
|---|---|
| View 스크립트 | `<Script Root>/ShopView.cs` — `public class ShopView : UIView` |
| Presenter 스크립트 | `<Script Root>/ShopPresenter.cs` — `[UIPrefab("UI/Shop")] public class ShopPresenter : UIPopupPresenter<ShopView>`(`protected override void OnInitialize()` 스텁 포함) |
| 프리팹 | `<Prefab Root>/Shop.prefab` — 루트(stretch + CanvasGroup + ShopView) + `Background` + `Content` |

컴파일이 끝나면(`[DidReloadScripts]`) 프리팹이 자동으로 조립되고 프리팹 편집 모드로 열립니다.
이 자동 열기는 **best-effort**입니다 — 포커스가 없거나 headless인 에디터에서는 지연 콜백이
실행되지 않을 수 있습니다(스크립트와 프리팹 자체는 항상 정상적으로 만들어지며, 콘솔 로그로
성공 여부를 확인할 수 있습니다). 이 경우 프리팹을 직접 더블클릭하면 됩니다.

경로/네임스페이스 기본값은 `Project Settings > FoundationDI > UI`에서 바꿉니다.
`Prefab Root`가 `Resources` 폴더 아래면 로드 키는 Resources 기준 상대 경로가 되고,
아니면 경로 전체가 Addressables 주소로 쓰입니다. 후자의 경우 **생성된 프리팹을 Addressables 그룹에
직접 추가해야** 로드됩니다 — 마법사는 주소를 계산해 `[UIPrefab]`에 적어줄 뿐, 등록까지 하지는 않습니다.

모드별 프리팹 템플릿:

| 모드 | 루트 | 자식 |
|---|---|---|
| Page | RectTransform(stretch) + CanvasGroup + View | 없음 |
| Popup | 위와 동일 | `Background`(Image, 검정 α=0.5, 모달 입력 차단), `Content`(중앙 정렬) |
| Overlay | 위와 동일 | 없음 |

Page와 Overlay는 전면 배경이 없으므로 빈 영역의 입력이 자연히 아래로 통과합니다.
`CanvasGroup.blocksRaycasts`는 끄지 않습니다 — 끄면 오버레이 안의 버튼까지 죽습니다.

---

## Canvas 수명

- 루트 Canvas는 **최초 표시 시 지연 생성**됩니다. `UINavigatorSettings`의 **Root Prefab**을 인스턴스화하며(렌더 모드·`CanvasScaler`·레이어 구성은 그 프리팹이 결정), 미지정 시 코드 기본값(`UIRoot.CreateDefault()` — ScreenSpaceOverlay / ScaleWithScreenSize / Expand / 1920x1080)으로 폴백합니다. 어느 경로든 상주화는 하지 않습니다 — 루트는 부모 없이 인스턴스화되어 **활성 씬에 붙고, 그 씬과 함께 파괴**됩니다. 레이어 렌더 순서(아래→위)는 `Page → BelowOverlay → Popup → AboveOverlay`.
- **정리 경로는 `UINavigator.Dispose()`(= 소유 스코프 dispose) 하나뿐입니다.** 진행 중인 큐를 취소하고, 활성 Presenter를 전부 teardown(`OnBeforeHide`/`OnAfterHide` 발화)하고, View 풀을 dispose한 뒤 캔버스 GameObject를 파괴합니다. 씬 전환 자체는 이 정리를 촉발하지 않습니다 — 보통 씬이 언로드되면 UINavigator를 소유한 씬 `IInstaller`도 함께 dispose되므로 결과적으로 같은 타이밍에 정리됩니다.
- 캔버스 GameObject가 (씬 언로드 등으로) **`Dispose()`보다 먼저 외부에서 파괴되면**(fake-null), 그 뒤의 `Page/Popup/Overlay<T>()` 호출은 **재구성되지 않습니다.** 이미 한 번이라도 표시가 있었다면 View 풀이 캔버스보다 오래 살아남아 `Root` getter의 fake-null 복구 분기가 실행되기 전에 실패합니다(예외가 로그로 남고 화면에는 아무것도 나타나지 않습니다). `Dispose()`가 이미 끝난 뒤라면 대신 `ObjectDisposedException`을 던집니다(자세한 내용은 아래 [알려진 한계](#알려진-한계) 참고).

### additive 씬

씬 둘이 각자 `ContainerScope`를 가지면 `UINavigator`도 둘, 캔버스도 둘입니다. 각 씬이 자기 UI를 갖는다는 뜻이며 막지 않습니다. 겹침 정렬은 각 `RootPrefab`의 `Canvas.sortingOrder`로 정하세요 — 코어는 관여하지 않습니다.

뒤로 키 감지는 한 내비게이터에서만 켭니다 — [뒤로 가기](#6-뒤로-가기-android-뒤로--esc) 참고.

### 알려진 한계

캔버스가 이미 파괴됐지만 아직 `Dispose()`가 오지 않은 창(씬 언로드 도중 게임 코드가 UI를 새로 여는 경우)에서 `Page<T>()`를 부르면 **실패합니다** — 예외가 로그로 남고 UI는 표시되지 않습니다. `Root` getter 자체에는 죽은 참조를 버리고 재구성하는 분기가 남아 있지만, 한 번이라도 표시가 있었던 뒤에는 View 풀(`Pool`)이 캔버스보다 먼저 만들어져 있어 그 분기에 도달하기 전에 실패합니다(자세한 메커니즘은 `UINavigator.cs`의 `Root`/`Pool` 주석 참고). 캔버스를 되살리는 것은 **현재 동작이 아니라 후속 과제**입니다. 씬 전환 중에는 UI를 새로 열지 마세요.

---

## Presenter는 새로 생성, View는 풀 재사용

- `Page/Popup/Overlay<T>()`를 호출할 때마다 `UIInstanceFactory.CreatePresenter`로 **새 Presenter 인스턴스**가 생성되고 `OnInitialize`가 다시 실행됩니다. Presenter 인스턴스 캐시는 **없습니다**.
- **View는 프리팹 키로 풀링**됩니다(`Pool.Get`/`Pool.Release`). Hide 시 View는 비활성화되어 풀로 돌아가고, 다음 Show 때 같은 키의 View가 재사용됩니다.
- 첫 표시는 풀이 비어 있어 그 프레임에 View를 만듭니다(에셋 로드·`Instantiate`·DI 주입·`Awake`·`OnInitializeView`). 큰 View라면 아래 `Prewarm<T>()`로 미리 만들어 두세요.
- 따라서 Presenter가 View 위젯(버튼 `onClick`, R3 `Subscribe` 등)에 건 구독은 **멱등하게** 등록해야 합니다. 재사용된 View에는 이전 핸들러가 남아있으므로, `OnInitialize`에서 remove-before-add 하거나 `OnAfterHide`에서 해제하세요.

```csharp
[UIPrefab("MenuPage")]
public class MenuPage : UIPagePresenter<MenuPageView>
{
    [Inject] private IUINavigator _ui;

    protected override void OnInitialize()
    {
        // 재사용 View에 핸들러가 누적되지 않도록 add 전에 remove 한다.
        View.startGameButton.onClick.RemoveAllListeners();
        View.startGameButton.onClick.AddListener(() => _ui.Page<GamePage>());
    }
}
```

### View 미리 만들기

`Prewarm<T>(int count = 1)`은 `T`의 `[UIPrefab]` 키로 View를 전용 풀에 **비활성으로** `count`개까지 만들어 둡니다(0.25.1). 이미 대기 중인 인스턴스가 `count` 이상이면 아무것도 하지 않습니다. 그 뒤 처음 여는 `Popup/Page/Overlay<T>()`는 풀에서 꺼내 활성화만 하므로 `Instantiate`·DI 주입·`Awake`·`OnInitializeView` 비용이 들지 않습니다.

- 호출 즉시 동기로 만듭니다(큐를 거치지 않음). 캔버스가 아직 없으면 이때 만듭니다.
- 에셋은 `IResourceService.Load`로 **동기** 로드합니다. 로드 끊김까지 없애려면 먼저 `IResourceService.LoadAsync`로 불러 둔 뒤 부르세요.
- 만든 View는 `Dispose` 때 풀과 함께 정리됩니다.

```csharp
await _resources.LoadAsync<GameObject>("UI/Shop");   // 에셋은 미리(비동기)
_ui.Prewarm<ShopPresenter>();                         // 인스턴스도 미리(로딩 화면 등 끊겨도 되는 때)
```

---

## WithOverlay

Page/Popup에서 `WithOverlay<TOverlay>(bool persistent = false, Action<TOverlay> configure = null)`를 호출하면 호스트와 **함께** 오버레이를 노출합니다. 이 메서드만 빌더 체인에 끼지 않고 **문(statement)으로** 씁니다 — 이유는 아래 참고.

- 오버레이는 호스트와 **동시에(concurrent)** 애니메이션되고, 호스트의 트랜지션 오버라이드(`WithTransition`)를 공유합니다.
- 호스트가 숨겨지면 링크된 오버레이도 **함께 숨겨집니다**.
- `configure`는 View 바인딩/`OnInitialize` 전에 호출되므로 **params만** 저장하고 View에 접근하지 마세요.

```csharp
var page = _ui.Page<StagePage>();
page.WithOverlay<HudOverlay>(persistent: true);
page.WithOverlay<TouchGuardOverlay>();     // 기본(per-host) 오버레이
```

> **왜 체인이 아닌가** — 다른 빌더 메서드는 확장 메서드라 수신자에서 타입이 추론되어 구체 Presenter 타입을 유지합니다. `WithOverlay`는 타입 인자가 둘(수신자, `TOverlay`)이 되는데 C#은 일부만 명시하고 나머지를 추론할 수 없어 `WithOverlay<HudOverlay>()`가 성립하지 않습니다. 그래서 인스턴스 메서드로 남았고, 체인 중간에 끼면 그 뒤로 구체 타입이 소실되는 순서 의존 함정이 생기므로 반환값을 두지 않습니다.

### persistent 시맨틱

- `persistent: false`(기본) — **호스트별 인스턴스**. 페이지 전환 시 오버레이도 hide되고, 다음 페이지가 요청하면 새로 생성됩니다.
- `persistent: true` — 페이지 전환에서 **다음 페이지도 같은 타입을 persistent로 요청**하면 오버레이는 teardown되지 않고 **소유권이 새 페이지로 이전**되어 연속 유지됩니다(깜빡임 없음). 이때 이미 초기화된 인스턴스를 재사용하므로 `configure`와 `OnInitialize`는 다시 호출되지 않습니다.
- 다음 페이지가 그 타입을 요청하지 않으면 오버레이는 정상적으로 hide됩니다.

---

## API

### `IUINavigator`

| 멤버 | 시그니처 | 설명 |
| --- | --- | --- |
| `IsPopupVisible` | `bool IsPopupVisible { get; }` | 표시 중인 팝업이 하나 이상이면 true. |
| `Page<T>` | `T Page<T>() where T : UIPresenter` | Page 모드로 표시. 즉시 인스턴스 반환 + Show 자동 enqueue. |
| `Popup<T>` | `T Popup<T>(bool reuse = false) where T : UIPresenter` | Popup(스택) 모드로 표시. `reuse: true`면 같은 타입 팝업을 재사용한다. [팝업 재사용과 스택](#팝업-재사용과-스택) 참고. |
| `Popups` | `IReadOnlyList<UIPresenter> Popups { get; }` | 열린 팝업 스택(아래 → 위). |
| `PopupsChanged` | `event Action PopupsChanged` | `Popups`가 바뀔 때(쌓임·빠짐·순서 바뀜). |
| `Overlay<T>` | `T Overlay<T>() where T : UIPresenter` | Overlay(상주) 모드로 표시. |
| `Prewarm<T>` | `void Prewarm<T>(int count = 1) where T : UIPresenter` | View를 풀에 비활성으로 미리 만들어 둔다. [View 미리 만들기](#view-미리-만들기) 참고. |
| `Back` | `bool Back()` | 뒤로 가기 처리. 소비되면 true. [뒤로 가기](#6-뒤로-가기-android-뒤로--esc) 참고. |
| `BackUnhandled` | `event Action BackUnhandled` | 뒤로 가기를 아무 화면도 소비하지 않았을 때. |

구현체 `UINavigator`는 `IUINavigator`, `IDisposable`을 구현하며 `RegisterUINavigator`로 등록합니다(생성자는 internal).

### Presenter 기반 타입

표시 모드별 추상 기반 클래스. `TView`는 `UIView` 파생.

| 타입 | 용도 |
| --- | --- |
| `UIPagePresenter<TView>` | 단일 교체(Page) |
| `UIPopupPresenter<TView>` | LIFO 스택(Popup) |
| `UIOverlayPresenter<TView>` | 상주(Overlay). `protected internal virtual bool Above => true` 오버라이드로 Popup 기준 Above/Below 선택 |

세 타입 모두 `UIPresenterBuilder<TSelf, TView>`를 상속하며, 아래 빌더 메서드는 **자기 자신(`TSelf`)을 반환**해 체인이 가능합니다.

| 메서드 | 설명 |
| --- | --- |
| `WithParams(TParams p)` | Presenter가 `IConfigurable<TParams>`면 `Configure(p)` 호출(아니면 경고 후 무시) |
| `OnBeforeShow(Action<T> cb)` | BeforeShow 라이프사이클에 콜백 등록 |
| `OnAfterShow(Action<T> cb)` | AfterShow 라이프사이클에 콜백 등록 |
| `OnBeforeHide(Action<T> cb)` | BeforeHide 라이프사이클에 콜백 등록 |
| `OnAfterHide(Action<T> cb)` | AfterHide 라이프사이클에 콜백 등록 |
| `WithTransition(IUITransition t)` | 이번 표시에 한해 트랜지션 오버라이드 |
| `WithOverlay<TOverlay>(bool persistent = false, Action<TOverlay> configure = null)` | 호스트와 함께 오버레이 노출. **반환값 없음 — 문으로 호출**(위 [WithOverlay](#withoverlay) 참고) |

위 표의 `T`는 **호출한 Presenter의 구체 타입**입니다. `UIPresenterExtensions`의 확장 메서드라 수신자에서 추론되므로, `dialog.OnAfterHide(p => ...)`의 `p`는 `dialog`의 선언 타입 그대로이고 캐스트가 필요 없습니다.

`UIPresenter<TView>`는 `protected TView View` 접근자를 제공합니다.

### Presenter 명령 / 라이프사이클 훅 (`UIPresenter`)

명령: `void Hide()` (숨김 요청 enqueue → View 풀 반환). 개별 파괴 API는 없습니다.

오버라이드 가능한 훅(패키지 내부 선언은 `protected internal virtual`):
`OnInitialize` · `OnBeforeShow` · `OnAfterShow` · `OnBeforeHide` · `OnAfterHide` · `bool OnBack()`(팝업 기본 = 닫기, 그 외 `false`).
> 패키지를 import해 **다른 어셈블리**에서 파생할 때는 `protected override`로 선언합니다(`protected internal`의 `internal` 부분은 외부 어셈블리에 보이지 않음).

### `UIView : MonoBehaviour`

프리팹 루트에 부착하는 View 기반 클래스. `[RequireComponent(typeof(CanvasGroup))]`이며 `IPoolItem`을 구현해 풀링됩니다.

| 멤버 | 설명 |
| --- | --- |
| `RectTransform RectTransform` | 캐싱된 RectTransform |
| `bool InputEnabled` | `CanvasGroup.interactable` 활성/비활성(모달 입력 차단에 사용) |
| `IUITransition Transition` | per-show 트랜지션 오버라이드(코드 설정용, `WithTransition`이 이 값을 세팅) |
| `public virtual void OnInitializeView()` | 물리 인스턴스 최초 생성 시 1회 호출(풀 `OnCreateItem`) |
| `protected virtual void OnDestroyView()` | 물리 인스턴스 파괴 시 호출(풀 `OnDestroyItem`) |
| 부착된 트랜지션 컴포넌트 | View 루트 GameObject에 `IUITransition`(예: `UITransitionBehaviour` 파생) 컴포넌트를 부착하면 `GetComponent<IUITransition>()`로 자동 해석 |

### 속성 / 인터페이스

- `[UIPrefab("키")]` — Presenter 클래스에 부착. 프리팹 로드 키. `IResourceService.Load<GameObject>(key)`로 로드.
- `IConfigurable<TParams>` — Presenter에 구현 시 `.WithParams(params)`로 `Configure(params)` 수신. Configure는 View 바인딩 전에 호출되므로 View 접근 금지.

### 트랜지션

- `IUITransition` — `Awaitable ShowAsync(RectTransform target, CancellationToken ct)` / `Awaitable HideAsync(...)`. 하나의 `IUITransition`이 show/hide 한 쌍을 정의합니다.
- 공통 기반 `UITransitionBehaviour`(MonoBehaviour) — 트윈 라이브러리 없이 `Awaitable.NextFrameAsync`로 매 프레임 보간. 인스펙터 필드: `_duration`(기본 0.2s), `_ease`(AnimationCurve), `_unscaledTime`(기본 true). `_duration <= 0`이면 즉시 끝 상태 적용.
- 기본 구현(**MonoBehaviour 컴포넌트**, View 루트에 부착):
  - `FadeTransition` — `_target`(CanvasGroup, 미지정 시 View 루트) 알파 페이드.
  - `SlideTransition` — `_content`(RectTransform, 미지정 시 View 루트) 슬라이드 + `_background`(**Image, 선택적**·미지정 시 페이드 생략) 페이드. `_direction`(Left/Right/Top/Bottom, 기본 Bottom). 슬라이드와 배경 페이드를 한 `Animate` 루프에서 함께 적용.
  - `ScaleTransition` — `_content` 스케일(`_fromScale`, 기본 0.8 → 1) + `_background`(Image, 선택적) 페이드. 함께 적용.
  - 배경 페이드는 Image의 **디자인 알파(휴지 상태 `color.a`)까지** 진행합니다(반투명 dim 배경의 원래 투명도 보존). 해당 알파는 최초 재생 시 1회 캡처됩니다.
- 폴백 `NoopTransition`(즉시 완료).
- **해석 우선순위**: `WithTransition(...)` 오버라이드(`UIView.Transition`) > View 루트의 트랜지션 컴포넌트(`GetComponent<IUITransition>()`) > `NoopTransition`.

### DI / 설정

- `void RegisterUINavigator(this ContainerBuilder builder, UINavigatorSettings settings)` — UINavigator 등록 확장(`UINavigatorSettings`/`UIInstanceFactory`/`UINavigator as IUINavigator` 등록).
  **전제: 호출 전에 `IResourceService`가 등록되어 있어야 합니다** — 루트 `IInstaller`에서 `builder.RegisterResourceService()`로 등록합니다.
- **주입 대상**: Presenter는 생성 시(`UIInstanceFactory`), View는 프리팹 인스턴스 생성 시 계층 전체의 MonoBehaviour가 주입됩니다(`InjectGameObject`). 둘 다 `[Inject]` 필드를 쓸 수 있습니다.
  - View 주입은 **풀 인스턴스당 1회**입니다. 풀에서 재사용될 때는 다시 주입되지 않습니다(UINavigator가 dispose되면 풀도 함께 dispose되므로, 다음 씬에서는 새로 생성·주입됩니다).
  - Presenter/View는 UINavigator를 **등록한 스코프**의 리졸버로 주입됩니다. 씬 `IInstaller`에 등록했다면 그 씬 스코프(및 부모인 루트 스코프) 의존까지 해석되고, 형제 씬 스코프나 자식 스코프의 의존은 해석되지 않습니다.
- `UINavigatorSettings`(ScriptableObject) — `HandleBackKey`(기본 켜짐, 끄면 `UIRoot`가 뒤로 키를 감지하지 않음)와 `RootPrefab`(`UIRoot`)을 제공합니다. 캔버스 렌더 모드, `CanvasScaler`(스케일 모드/기준 해상도), 레이어 구성은 전부 이 프리팹이 결정합니다. `Tools/FoundationDI/UI/Create UI Root Prefab`으로 만듭니다(자세한 절차는 위 [에디터 워크플로](#에디터-워크플로-디자이너용) 참고). 비워두면 `UIRoot.CreateDefault()`가 조립한 코드 기본값(ScreenSpaceOverlay / Scale With Screen Size + Expand / 1920×1080)으로 폴백합니다.

---

## 매뉴얼

### 표시 모드

- **Page** — 단일 활성. 새 Page를 표시하면 이전 Page를 Hide하고 교체합니다.
- **Popup** — LIFO 스택. 여러 개가 쌓이며, **최상단 팝업만 입력 활성**이고 하위 팝업·Page·BelowOverlay는 입력 차단(모달)됩니다. (전환이 진행되는 동안에는 이와 별개로 캔버스 전체 입력이 차단됩니다 — 위 [표시 흐름과 OperationQueue](#표시-흐름과-operationqueue) 참고.) AboveOverlay는 팝업 표시 중에도 입력을 유지합니다. 입력 차단은 `CanvasGroup.interactable`(`UIView.InputEnabled`) 토글이며, 클릭 흡수/통과(`blocksRaycasts`/`raycastTarget`)는 프리팹 책임입니다.
- **Overlay** — 상주형. `Above`(기본 true)면 Popup 위 레이어(AboveOverlay), false면 Popup 아래 레이어(BelowOverlay)에 배치됩니다. `WithOverlay`로 Page/Popup에 링크하거나 `Overlay<T>()`로 단독 표시할 수 있습니다.

### 팝업 재사용과 스택

- `Popup<T>()`(= `reuse: false`)는 지금처럼 **늘 새 팝업**을 엽니다. 같은 타입도 쌓입니다.
- `Popup<T>(reuse: true)`는 같은 타입(정확히 같은 타입, 파생 타입은 다름) 팝업이 **열려 있거나 표시 대기 중이면 그 인스턴스를 돌려주고 맨 위로 올립니다.** 다시 표시하지 않으므로 `OnInitialize`/`OnBeforeShow`/`OnAfterShow`가 다시 불리지 않고, 같은 프레임에 붙인 빌더 체인(`WithParams` 등)도 이미 표시된 인스턴스에는 반영되지 않습니다. 없으면 새로 엽니다. 같은 타입이 여럿이면 맨 위에 가까운 것(대기 중 → 열린 스택 위)을 고릅니다.
- **맨 위로 올리기**는 큐 작업입니다 — 앞서 요청된 전환이 끝난 뒤 스택 순서·그리는 순서(`SetAsLastSibling`)·입력 활성(맨 위만)을 바꿉니다. 이미 맨 위면 아무것도 바꾸지 않습니다.
- **닫기(`Hide()`)를 요청했거나 닫기 애니메이션 중인 팝업은 재사용하지 않습니다.** 곧 사라질 인스턴스를 돌려주면 호출자가 닫히는 팝업을 쥐게 되므로, 새 팝업을 엽니다(큐 순서상 닫기가 먼저 끝나고 새 팝업이 열립니다). 닫히는 팝업은 숨김이 끝날 때까지 `Popups`에 남아 있습니다(0.25.1).
- `Popups`는 열린 팝업 스택(아래 → 위)입니다. 팝업은 **표시가 시작될 때** 들어가고(전환 애니메이션 전) **숨김이 끝날 때** 빠집니다. 표시 대기 중인 팝업은 들어 있지 않습니다.
- `PopupsChanged`는 `Popups`가 바뀔 때마다(쌓임·빠짐·순서 바뀜) 옵니다. 알림 시점에 `Popups`는 이미 반영돼 있습니다. `Dispose`로 모두 정리될 때는 오지 않습니다.

```csharp
// 상점 버튼: 이미 열려 있으면 맨 위로, 없으면 연다
_ui.Popup<ShopPresenter>(reuse: true);

// HUD: 팝업이 열리고 닫힐 때 따라 숨는다
_ui.PopupsChanged += () => _hud.SetVisible(_ui.Popups.Count == 0);
```

### 표시 흐름과 OperationQueue

- `Page/Popup/Overlay<T>()`는 인스턴스를 **즉시 동기 반환**하고 실제 표시는 `OperationQueue`에 enqueue됩니다. 큐 작업은 `Awaitable.NextFrameAsync`로 한 프레임 양보한 뒤 실행되므로, 같은 프레임에 빌더 체인(`.WithParams/.OnAfterShow/.WithTransition`)을 동기로 구성할 수 있습니다.
- 모든 Show/Hide 전환은 `OperationQueue`로 **순차 직렬화**되어 동시 전환의 race를 방지합니다. 큐 예외는 로그로 처리되며 루프를 중단하지 않습니다.
- 큐는 `Dispose` 시 `CancelAndClear`로 취소됩니다(씬 전환 자체는 별도로 큐를 건드리지 않습니다). 취소돼도 예외 없이 끝나는 전환(`UITransitionBehaviour`)이 돌던 중이어도, 전환이 끝난 뒤 남은 단계(`OnAfterShow`/`OnAfterHide`, 풀 반환)는 실행되지 않습니다(0.25.1).
- **큐가 비어 있지 않은 동안 UI 입력이 차단됩니다.** 큐가 작업을 시작하면 루트 캔버스의 `GraphicRaycaster`가 꺼지고, 큐가 완전히 비면 다시 켜집니다(`UIRoot.InputBlocked`). 차단은 `Page/Popup/Overlay<T>()`를 호출한 **바로 그 프레임에 동기로** 걸리므로 연출 도중의 버튼 연타가 큐에 쌓이지 않습니다.

이 차단은 아래 [표시 모드](#표시-모드)의 팝업 모달 차단과 **다른 축**입니다 — 모달 차단은 "무엇이 위에 있느냐"(레이어별 `CanvasGroup.interactable`), 이 차단은 "지금 전환 중이냐"(캔버스 전체 레이캐스트)입니다. 둘은 독립적으로 동작합니다.

레이캐스터를 끄면 히트 자체가 사라지므로 `CanvasGroup.interactable`이 막지 못하는 커스텀 `IPointerClickHandler` 구현체까지 함께 차단됩니다. 다만 캔버스 단위라는 데서 오는 한계가 있습니다:

- **레이어별 예외가 불가능합니다.** 팝업 모달과 달리 AboveOverlay도 전환 중에는 같이 차단됩니다.
- **View 프리팹이 자체 `Canvas` + `GraphicRaycaster`를 가지면 우회됩니다**(sorting 목적의 중첩 캔버스). 그런 프리팹은 전환 중에도 입력을 받습니다.
- **`OnSubmit` 경로는 막지 못합니다.** `GraphicRaycaster`는 포인터 레이캐스트만 담당하므로, `EventSystem.currentSelectedGameObject`에 Submit을 보내는 게임패드/키보드 입력은 그대로 전달됩니다.

### 프리팹 로딩

- Presenter의 `[UIPrefab("키")]` 키로 `IResourceService.Load<GameObject>(key)`를 호출해 프리팹을 로드한 뒤 풀이 `Instantiate`합니다. 백엔드는 등록된 `IResourceProvider`에 따릅니다(Resources 또는 Addressables). **Addressables 전용이 아닙니다.**
- 프리팹 핸들 생명주기는 `IResourceService`가 참조 카운팅으로 관리합니다.

### 정리(Dispose)

- `UINavigator.Dispose()`는 진행 중 큐를 취소하고, 활성 Presenter를 전부 teardown하고, View 풀을 dispose한 뒤 캔버스를 파괴합니다. 정리 경로는 이것 하나뿐입니다(씬 전환 이벤트를 별도로 듣지 않습니다). 보통 DI 컨테이너(UINavigator를 등록한 스코프)가 수명을 관리하며, 씬 `IInstaller`에 등록했다면 씬 언로드 시 함께 dispose됩니다.

### 테스트

- **EditMode** (`Tests/Editor/UINavigator`): `DIRegistrationTests` · `ModeControllerTests` · `NoopTransitionTests` · `OperationQueueTests` · `PresenterLifecycleTests` · `UIInstanceFactoryTests` · `UIPrefabKeyResolverTests` · `UINavigatorSettingsTests` · `UIViewPoolLifecycleTests`, 그리고 에디터 도구용 `UIElementCreationRequestTests` · `UIElementCreationSettingsTests` · `UIElementNamingTests` · `UIElementPrefabBuilderTests` · `UIElementTemplatesTests` · `UIRootPrefabCreatorTests`.
- **PlayMode** (`Tests/Runtime/UINavigator`): `FadeTransitionTests` · `ScaleTransitionTests` · `SlideTransitionTests` · `UIRootTests` · `UINavigatorFlowTests` · `UINavigatorRootPrefabTests` · `UINavigatorSceneLifetimeTests` · `UINavigatorViewInjectionTests` · `UINavigatorWithOverlayTests` · `UIViewTests` · `UIViewTransitionResolveTests` (공용 헬퍼 `TransitionTestHelpers`).
- 프리팹 로드는 `IResourceService`를 NSubstitute로 대체해 가짜 프리팹을 주입합니다.

### 한계 / 후속 과제

- 캔버스·풀·프리젠터는 UINavigator를 등록한 스코프(보통 씬)의 수명을 따릅니다. 앱 전체에서 유지되는 UI가 필요하면 이 컴포넌트 밖에서 별도로 관리하세요(자세한 내용은 위 [Canvas 수명](#canvas-수명) 참고).
- 큐 작업 중 발생한 예외는 로그로 남지만 대기 중인 호출자에게 전파되지는 않습니다.
- 메인 스레드 전제(스레드 안전성 없음).

---

## 0.9.0 → 0.9.1 마이그레이션

빌더가 확장 메서드(`UIPresenterExtensions`)로 옮겨져 **콜백 파라미터와 체인 반환이 구체 Presenter 타입**이 됩니다. 대부분의 코드는 그대로 컴파일되며, 캐스트나 캡처 없이 파라미터를 바로 쓸 수 있게 됩니다.

```csharp
// 0.9.0 — p가 UIPopupPresenter<ConfirmDialogView>라 캡처한 변수를 대신 읽었다
var dialog = _ui.Popup<ConfirmDialog>();
dialog.OnAfterHide(_ => label.text = dialog.Confirmed ? "확인" : "취소");

// 0.9.1 — p가 ConfirmDialog
_ui.Popup<ConfirmDialog>()
   .OnAfterHide(p => label.text = p.Confirmed ? "확인" : "취소");
```

손봐야 하는 곳은 둘뿐입니다.

- **`WithOverlay`를 체인했다면** 문으로 분리하세요. 반환값이 없어졌습니다.
  ```csharp
  // 0.9.0
  _ui.Page<StagePage>().WithOverlay<HudOverlay>(persistent: true);
  // 0.9.1
  var page = _ui.Page<StagePage>();
  page.WithOverlay<HudOverlay>(persistent: true);
  ```
- **람다 파라미터에 타입을 명시했다면** 지우거나 구체 타입으로 바꾸세요. `(UIPopupPresenter<V> p) => ...`는 더 이상 맞지 않습니다.

`UIPresenterBuilder`의 타입 인자도 `<TSelf, TView>`에서 `<TView>`로 줄었지만, 이 타입을 직접 이름으로 쓰는 코드는 보통 없습니다(`UIPagePresenter<TView>` 등을 상속하므로).

---

## 0.8.x → 0.9.0 마이그레이션

| 구 (0.8.x) | 신 (0.9.0) |
|---|---|
| `IUIService` | `IUINavigator` |
| `UIServiceSettings` | `UINavigatorSettings` |
| `builder.RegisterUIService(settings)` | `builder.RegisterUINavigator(settings)` |

**등록 위치가 바뀝니다**: 루트 `IInstaller` → 씬 `IInstaller`. `IResourceService`는 루트에 남겨도 됩니다(자식 스코프가 부모에서 해결).

**동작이 바뀝니다**: 씬이 언로드되면 캔버스·풀·프리젠터가 모두 파괴됩니다. 씬을 가로질러 살아남아야 하는 UI(로딩 화면·페이드)는 이 컴포넌트 밖에서 별도 캔버스로 만드세요.

**루트 프리팹과 View는 UINavigator가 주입합니다.** 둘 다 런타임 생성물이라 씬 주입(`ContainerScope`) 대상이 아닙니다 — `CreateRoot()`가 루트 프리팹을, 전용 풀이 View 계층을 각각 `InjectGameObject`로 채웁니다. 루트 프리팹이나 View 프리팹에 `[Inject]`를 쓰는 컴포넌트를 붙여도 동작합니다.

**씬 배치 컴포넌트도 `IUINavigator`를 해결할 수 있습니다.** Reflex는 씬을 그 씬의 컨테이너로 주입하므로, `RegisterUINavigator`를 씬 인스톨러에 두면 같은 씬의 MonoBehaviour가 `[Inject] Construct(IServiceResolver)`로 받아 `TryResolve<IUINavigator>()` 할 수 있습니다. (VContainer 시절에는 `InjectorService`가 정적 리졸버 하나를 공유해 이것이 불가능했습니다.)

`UIPresenter`/`UIView`/`UIRoot`/`[UIPrefab]`은 이름이 그대로이므로 **프리젠터·뷰 선언부는 손댈 필요가 없습니다.**

---

## 마이그레이션 (0.3.0 → 0.4.0)

**BREAKING:** `UINavigatorSettings.ReferenceResolution`이 제거되고 `RootPrefab`으로 대체되었습니다.

1. `Tools/FoundationDI/UI/Create UI Root Prefab`으로 루트 프리팹을 만듭니다.
2. 그 프리팹의 `CanvasScaler`에 기존에 쓰던 기준 해상도를 설정합니다.
3. `UINavigatorSettings`의 **Root Prefab**에 연결합니다.

연결하지 않아도 동작은 하지만, 기준 해상도가 코드 기본값(1920x1080)으로 폴백합니다.
