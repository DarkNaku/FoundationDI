# UINavigator 뒤로 가기 · UIButton 누르고 있기 반복 설계

## 배경과 목적

Supermarket 프로젝트가 MarketHero 게임을 _Project 뼈대(Reflex + FoundationDI)로 옮기면서 MarketHero 자체 시스템을 FoundationDI로 교체한다. 교체 전에 FoundationDI 기존 기능으로는 처리할 수 없는 MarketHero 기능 두 가지를 패키지에 넣는다. 목적은 모든 게임이 같은 코드로 같은 문제를 고치게 하는 것이다. (SoundService 효과음별 최소 재생 간격은 이번 범위에서 제외했다.)

- MarketHero 원본: `Supermarket/Assets/MarketHero/Scripts/Runtime/UI/Common/UiRouter.cs`(뒤로 가기), `MarketButton.cs`(누르고 있기 반복)

## 목표 / 비목표

- 목표: 게임은 프리젠터의 `OnBack`만 필요할 때 덮어쓰면 뒤로 가기가 동작한다.
- 목표: 어떤 `UIButton` 계열 버튼이든 인스펙터 체크 하나로 누르고 있기 반복이 된다.
- 비목표: 종료 확인 UI(토스트 문구, 두 번 눌러 종료)는 패키지가 만들지 않는다. 게임마다 다르다.
- 비목표: 모달/시트 구분, HUD 숨김 같은 화면 스택 규칙. 기존 `OnAfterShow`/`OnAfterHide`/`IsPopupVisible`로 게임이 처리한다.
- 반목표: 코어 어셈블리가 Input System 없이는 컴파일되지 않게 되는 것.

## 접근 (검토한 것과 선택)

뒤로 가기
- **A (선택)**: 판단은 UINavigator, 키 감지는 패키지 내장. 게임은 `OnBack`만 덮어쓴다.
- B: `Back()` API만 주고 키 감지는 게임마다 작성. 게임마다 같은 코드를 다시 쓰게 되어 목적과 어긋나 제외.

누르고 있기 반복
- **A (선택)**: `UIButton`에 옵션으로 추가. `UIScaleButton`/`UISwapButton`이 상속으로 그대로 얻는다.
- B: 별도 `UIRepeatButton`. 단일 상속이라 스케일·스왑과 함께 못 써서 제외 (구매 버튼은 대개 눌림 효과도 필요).

## 설계

### 1. 뒤로 가기

- `UIPresenter`에 `protected internal virtual bool OnBack()` 추가. 반환값은 "이 뒤로 가기를 소비했는가"다. 팝업 기본 구현은 `Hide()` 후 `true`. 닫히면 안 되는 팝업(강제 선택 등)은 닫지 않고 `true`를 돌려 삼킨다. 맨 위 팝업이 `false`를 돌려도 그 아래 페이지에는 묻지 않고 `BackUnhandled`로 간다(모달 아래 페이지가 반응하지 않게).
- `IUINavigator`에 `bool Back()`과 `event Action BackUnhandled` 추가.
  - 처리 순서: 맨 위 팝업 → 현재 페이지 → 둘 다 없거나 `false`면 `BackUnhandled`.
  - 페이지의 기본 `OnBack`은 자기를 닫으면 화면이 비므로, **페이지는 기본값이 `false`**(처리 안 함 → `BackUnhandled`)다. 팝업만 기본이 닫기.
  - 전환(OperationQueue) 진행 중에 들어온 뒤로 가기는 무시한다. 두 번 눌러 연속으로 두 팝업이 닫히는 것을 막는다.
  - `Back()`은 키 감지와 분리된 공개 API라 게임이 직접 호출할 수도 있다(화면의 뒤로 버튼 등).
- 키 감지: 씬마다 생기는 `UIRoot`(MonoBehaviour)가 `Update`에서 확인하고 `Back()`을 부른다.
  - Input System이 있으면 `Keyboard.current.escapeKey.wasPressedThisFrame`(Android 뒤로 버튼이 Escape로 들어온다), 없으면 `Input.GetKeyDown(KeyCode.Escape)`.
  - 코어가 Input System 없이도 컴파일되도록 `FoundationDI.asmdef`의 `versionDefines`로 `com.unity.inputsystem` 존재 시 `FOUNDATIONDI_INPUTSYSTEM`을 정의하고 `Unity.InputSystem` 참조를 추가한다(없는 asmdef 참조는 Unity가 무시한다). — 빌더 재량
  - `UINavigatorSettings`에 `HandleBackKey`(기본 true) 추가. 게임이 키 감지를 직접 하려면 끈다.
  - 키 감지 로직은 테스트용 seam(`IBackKeySource` 같은 것)으로 분리해 EditMode에서 `Back()` 경로를 검증한다. — 빌더 재량

### 2. 누르고 있기 반복 (`UIButton`)

- 직렬화 옵션: `_repeatWhileHeld`(기본 false), `_repeatDelay`(기본 0.45초), `_repeatIntervalStart`(0.16초), `_repeatIntervalEnd`(0.05초), `_repeatAccelerationCount`(20회 동안 시작→끝으로 선형 보간). 기본값은 MarketHero와 같다.
- 동작: 왼쪽 버튼/터치로 누르고 `_repeatDelay`가 지나면 `onClick`을 반복 발동한다. 각 반복도 일반 클릭처럼 SFX·햅틱이 난다.
- 반복이 한 번이라도 일어났으면 손을 뗄 때의 클릭은 발동하지 않는다(MarketHero와 같음). 반복 전에 떼면 일반 클릭.
- 누르는 중 포인터가 버튼 밖으로 나가거나, `interactable`이 꺼지거나(돈 부족), 비활성화되면 반복을 멈춘다.
- 시간은 `Time.unscaledDeltaTime`(일시정지·타임스케일 영향 없음). 로직은 `UIScaleButton`처럼 `internal Tick(deltaTime)`으로 노출해 EditMode에서 프레임 없이 검증한다.

## 빌더에게 남긴 것

- 이 저장소 규칙대로 `plan.md`에 테스트 목록을 쓰고 TDD(`/go` → `/green` → `/refactor` → `/commit`), STRUCTURAL/BEHAVIORAL 커밋 분리.
- README(`Managers/UINavigator/README.md`, `Components/README.md`), CLAUDE.md, `package.json` 버전(0.23.0) 갱신.
- 완료 후 Supermarket이 새 버전을 받도록 `packages-lock.json` 갱신은 Supermarket 쪽 작업에서 한다.
