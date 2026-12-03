# UINavigator 뒤로 가기 · UIButton 누르고 있기 반복 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** UINavigator가 Android 뒤로/Esc를 맨 위 팝업 → 현재 페이지 → `BackUnhandled` 순서로 처리하고, 모든 `UIButton` 계열이 누르고 있으면 클릭을 반복한다.

**Architecture:** 판단은 `UINavigator.Back()`, 키 감지는 씬 수명 `UIRoot.Update`가 `IBackKeySource` seam을 통해 한다. 반복은 `UIButton` 안의 포인터 추적 + `internal Tick(dt)`로, `UIScaleButton`/`UISwapButton`은 상속으로 얻는다.

**Tech Stack:** Unity 6000.3, Reflex, uGUI, Input System 1.19(선택), NUnit + NSubstitute, UnityMCP(`run_tests`, `read_console`).

**Spec:** `docs/superpowers/specs/2026-12-03-ui-back-and-hold-repeat-design.md`

## Global Constraints

- 저장소 CLAUDE.md 워크플로: `plan.md`에 테스트 목록 → 한 번에 테스트 하나 RED → GREEN → REFACTOR, 매번 전체 테스트 실행, `/commit`은 전부 통과 시에만.
- 커밋 제목 접두어 `[STRUCTURAL]` / `[BEHAVIORAL]`, 한 커밋에 섞지 않는다. 커밋 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- 테스트 이름은 한국어 문장(기존 `UIScaleButtonTest` 스타일).
- 컴파일·테스트는 UnityMCP로 (`read_console`로 컴파일 에러 먼저 확인, `run_tests` EditMode/PlayMode).
- 코어(`FoundationDI.asmdef`)는 Input System 없이도 컴파일돼야 한다.
- 반복 기본값: 지연 0.45초, 간격 0.16초 → 0.05초, 20회에 걸쳐 선형. 시간은 `Time.unscaledDeltaTime`.
- 버전 0.23.0.

## Review Focus

- 맨 위 팝업이 닫히는 전환 중에 뒤로를 또 누름 → 두 번째 입력은 무시(팝업 하나만 닫힘). Task 2 테스트.
- 팝업도 페이지도 없음 → `BackUnhandled` 한 번. Task 2 테스트.
- 내비게이터 Dispose 후 `Back()` 호출(씬 전환 직후 키 입력) → 예외 없이 `false`. Task 2 테스트.
- 누르는 중 돈이 부족해져 `interactable=false` → 반복 즉시 멈추고, 다시 켜져도 손을 떼기 전까지 재개하지 않음. Task 4 테스트.
- 반복 후 손을 떼면 클릭이 한 번 더 나가지 않고, 다음 짧은 탭은 정상 클릭. Task 4 테스트.

---

### Task 1: `UIButton.Update`를 상속 가능하게 (STRUCTURAL)

`UIScaleButton`의 `private void Update()`가 `UIButton`에 추가될 `Update`를 가리지 않도록 구조만 바꾼다. 동작 변화 없음.

**Files:**
- Modify: `Assets/FoundationDI/Runtime/Components/UIButton.cs`
- Modify: `Assets/FoundationDI/Runtime/Components/UIScaleButton.cs:64`
- Modify: `plan.md` (맨 위에 이번 작업 섹션과 Task 2~4 테스트 목록 추가)

**Interfaces:**
- Produces: `UIButton` 에 `protected virtual void Update()` (빈 본문, `if (!Application.isPlaying) return;`만). `UIScaleButton.Update`는 `protected override void Update() { base.Update(); ... }`.

- [ ] **Step 1:** `plan.md` 맨 위에 `## 진행: UINavigator 뒤로 가기 · UIButton 누르고 있기 반복 (0.23.0)` 섹션을 만들고 아래 Task 2·3·4의 테스트 이름을 `- [ ]`로 옮겨 적는다.
- [ ] **Step 2:** 위 Interfaces대로 수정.
- [ ] **Step 3:** `read_console` 컴파일 에러 0, `run_tests` EditMode·PlayMode 전체 통과(기존 `UIScaleButtonTest` 포함).
- [ ] **Step 4:** 커밋 `[STRUCTURAL] UIButton.Update를 하위 클래스가 이어받게 한다`

---

### Task 2: `UINavigator.Back()`과 `UIPresenter.OnBack()` (BEHAVIORAL)

**Files:**
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/Presenters/UIPresenter.cs` (훅 추가)
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/Presenters/UIPopupPresenter.cs` (기본 닫기)
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/IUINavigator.cs`
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/UINavigator.cs`
- Test: `Assets/FoundationDI/Tests/Runtime/UINavigator/UINavigatorBackTests.cs` (셋업은 `UINavigatorFlowTests`의 `new UINavigator(settings, factory, resource)` 패턴 복사)

**Interfaces:**
- Produces:
  - `UIPresenter`: `protected internal virtual bool OnBack() => false;`
  - `UIPopupPresenter<TView>`: `protected internal override bool OnBack() { Hide(); return true; }`
  - `IUINavigator`: `bool Back();` `event Action BackUnhandled;`
  - `UINavigator.Back()` 규칙: `_disposed` → `false`. `_inputBlocked`(큐 busy) → `true`(삼킴, 이벤트 없음). 맨 위 팝업이 있으면 그 `OnBack()` 결과, 없으면 `_pages.Current?.OnBack()` 결과. 결과가 `false`면 `BackUnhandled` 발생 후 `false` 반환. 팝업이 있을 때는 페이지에 묻지 않는다.

- [ ] **Step 1: 실패 테스트 작성** (한 번에 하나씩 RED→GREEN, 아래 순서)
  - `팝업이_열려_있으면_뒤로가기가_맨_위_팝업만_닫는다` — 팝업 2개 표시 후 `Back()` → `true`, 전환 끝나면 위 팝업만 `AfterHideCalled`, `IsPopupVisible == true`.
  - `닫히지_않는_팝업이_true를_돌려주면_아무것도_닫히지_않고_이벤트도_없다` — `OnBack(){ return true; }` 팝업.
  - `맨_위_팝업이_false를_돌려주면_페이지에_묻지_않고_BackUnhandled가_난다` — 페이지 `OnBack` 호출 횟수 0, 이벤트 1회.
  - `팝업이_없으면_현재_페이지의_OnBack을_부른다` — 페이지가 `true` 반환 → 이벤트 0회.
  - `페이지_기본값은_처리하지_않아_BackUnhandled가_난다` — 기본 페이지만 있을 때 이벤트 1회, 반환 `false`.
  - `아무_화면도_없으면_BackUnhandled가_난다`.
  - `전환_중_뒤로가기는_삼키고_이벤트를_내지_않는다` — 팝업 2개, `Back()` 두 번 같은 프레임 → 전환 끝난 뒤 팝업 1개 남음, 이벤트 0회.
  - `폐기된_내비게이터의_뒤로가기는_false를_돌려준다` — `Dispose()` 후 `Back()` 예외 없음.
- [ ] **Step 2:** 각 테스트 RED 확인(`run_tests` PlayMode, 필터 `UINavigatorBackTests`) → Interfaces대로 최소 구현 → GREEN → 전체 테스트.
- [ ] **Step 3:** `plan.md` 해당 항목 `[x]`, 커밋 `[BEHAVIORAL] UINavigator가 뒤로 가기를 맨 위 팝업부터 처리한다`

---

### Task 3: 뒤로 키 감지 (`UIRoot` + `IBackKeySource` + 설정) (BEHAVIORAL)

**Files:**
- Create: `Assets/FoundationDI/Runtime/Managers/UINavigator/Controllers/BackKeySource.cs` (`internal interface IBackKeySource { bool WasPressedThisFrame(); }` + `internal sealed class BackKeySource : IBackKeySource`)
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/Controllers/UIRoot.cs`
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/Settings/UINavigatorSettings.cs`
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/UINavigator.cs` (`CreateRoot`)
- Modify: `Assets/FoundationDI/Runtime/FoundationDI.asmdef`
- Test: `Assets/FoundationDI/Tests/Runtime/UINavigator/UINavigatorBackKeyTests.cs`

**Interfaces:**
- Consumes: `UINavigator.Back()` (Task 2)
- Produces:
  - `BackKeySource.WasPressedThisFrame()`: `#if FOUNDATIONDI_INPUTSYSTEM` → `Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame`; `#elif ENABLE_LEGACY_INPUT_MANAGER` → `Input.GetKeyDown(KeyCode.Escape)`; else `false`.
  - `UIRoot`: `internal Action BackKeyPressed;` `internal IBackKeySource KeySource = new BackKeySource();` `internal void PollBackKey()` (KeySource가 눌림이면 `BackKeyPressed?.Invoke()`). `Update()`는 `Application.isPlaying`일 때 `PollBackKey()`만 호출.
  - `UINavigatorSettings`: `[SerializeField] private bool _handleBackKey = true;` `public bool HandleBackKey { get; internal set; }` (기존 `RootPrefab` 패턴).
  - `UINavigator.CreateRoot`: `if (_settings == null || _settings.HandleBackKey) root.BackKeyPressed = () => Back();`
  - `FoundationDI.asmdef`: `references`에 `"GUID:75469ad4d38634e559750d17036d5f7c"`(Unity.InputSystem) 추가, `versionDefines`에 `{ "name": "com.unity.inputsystem", "expression": "1.0.0", "define": "FOUNDATIONDI_INPUTSYSTEM" }`.

- [ ] **Step 1: 실패 테스트 작성** (하나씩)
  - `뒤로_키가_눌리면_UIRoot가_내비게이터의_뒤로가기를_부른다` — 팝업 표시 후 `root.KeySource`를 NSubstitute(`WasPressedThisFrame()` → true)로 교체, `root.PollBackKey()` → 팝업 닫힘.
  - `HandleBackKey가_꺼져_있으면_키를_눌러도_아무것도_하지_않는다`.
  - `키가_눌리지_않으면_아무것도_하지_않는다`.
  - (루트 접근: 테스트에서 `UINavigator`의 기존 루트 노출 방식 사용 — `UINavigatorRootPrefabTests` 참고. 없으면 `internal UIRoot RootForTest => Root;` 추가.)
- [ ] **Step 2:** RED → 최소 구현 → GREEN → 전체 테스트. asmdef 수정 후 `read_console`에 컴파일 에러·누락 참조 경고 없는지 확인.
- [ ] **Step 3:** 수동 확인: 호스트 프로젝트 샘플 씬 Play → 팝업 띄우고 Esc → 닫힘, 다시 Esc → `BackUnhandled` 로그(샘플에 구독 한 줄 추가했다면).
- [ ] **Step 4:** `plan.md` `[x]`, 커밋 `[BEHAVIORAL] UIRoot가 뒤로 키를 감지해 내비게이터에 전달한다`

---

### Task 4: `UIButton` 누르고 있기 반복 (BEHAVIORAL)

**Files:**
- Modify: `Assets/FoundationDI/Runtime/Components/UIButton.cs`
- Test: `Assets/FoundationDI/Tests/UIButtonTest.cs` (기존 파일에 추가, 포인터는 `UIScaleButtonTest.NewPointer()` 패턴)

**Interfaces:**
- Consumes: `protected virtual void Update()` (Task 1)
- Produces:
  - 직렬화 필드 `[Header("Hold To Repeat")]` `_repeatWhileHeld=false`, `_repeatDelay=0.45f`, `_repeatIntervalStart=0.16f`, `_repeatIntervalEnd=0.05f`, `_repeatAccelerationCount=20`.
  - `public bool RepeatWhileHeld { get; set; }`
  - `internal void Tick(float unscaledDeltaTime)` — `Update`가 `Time.unscaledDeltaTime`으로 호출.
  - `internal void ConfigureRepeatForTest(bool repeat, float delay, float intervalStart, float intervalEnd, int accelerationCount)`
  - 오버라이드: `OnPointerDown`(왼쪽 버튼 + `IsInteractable()`일 때 누름 시작), `OnPointerUp`/`OnPointerExit`/`OnDisable`(누름 종료), `OnPointerClick`(이번 누름에서 반복이 1회 이상이었으면 `base` 호출 안 함). 반복 1회 = `onClick.Invoke()`(피드백 리스너 포함).
  - n번째 반복 뒤 다음 간격 = `Mathf.Lerp(start, end, Mathf.Clamp01(n / (float)accelerationCount))`.

- [ ] **Step 1: 실패 테스트 작성** (하나씩, onClick 리스너로 횟수 셈)
  - `반복이_꺼져_있으면_누르고_있어도_클릭은_떼는_순간_한_번이다`.
  - `지연_시간_전에_떼면_일반_클릭_한_번이다` — Down, Tick(0.4), Up+Click → 1.
  - `지연_시간이_지나면_클릭이_반복된다` — Down, Tick(0.45) → 1, Tick(0.16) → 2.
  - `반복_간격은_횟수에_따라_시작값에서_끝값으로_줄어든다` — 20회 이후 간격 0.05.
  - `반복이_한_번이라도_났으면_뗄_때_클릭이_더_나가지_않는다` — 이어서 짧은 탭 → 정상 +1.
  - `포인터가_버튼_밖으로_나가면_반복이_멈춘다`.
  - `누르는_중_interactable이_꺼지면_반복이_멈추고_다시_켜져도_재개하지_않는다`.
  - `비활성화되면_누름_상태가_초기화된다` — Disable/Enable 후 Tick → 0.
- [ ] **Step 2:** RED → 최소 구현 → GREEN → 전체 테스트(`UIScaleButtonTest`, `UISwapButton` 관련 포함).
- [ ] **Step 3:** `plan.md` `[x]`, 커밋 `[BEHAVIORAL] UIButton을 누르고 있으면 클릭을 반복한다`

---

### Task 5: 문서와 버전 (STRUCTURAL)

**Files:**
- Modify: `Assets/FoundationDI/Runtime/Managers/UINavigator/README.md` (뒤로 가기 절: 처리 순서, `OnBack` 반환값 의미, 강제 팝업 예시, `BackUnhandled`로 종료 확인 붙이는 예시, `HandleBackKey`)
- Modify: `Assets/FoundationDI/Runtime/Components/README.md` (반복 옵션 표)
- Modify: `CLAUDE.md` (UIButton·UINavigator 항목에 한두 줄, 완료 섹션)
- Modify: `Assets/FoundationDI/package.json` `"version": "0.23.0"`, 루트 `README.md` 배지 버전
- Modify: `plan.md` 섹션 제목 `## 완료: ...`

- [ ] **Step 1:** 위 문서 갱신. 전체 테스트 다시 통과 확인.
- [ ] **Step 2:** 커밋 `[STRUCTURAL] 0.23.0 문서를 갱신하고 버전을 올린다`
- [ ] **Step 3:** 사용자 확인 후 push (Supermarket이 git URL로 받으므로 push해야 반영됨).
