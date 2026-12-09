# AnalyticsService

**다중 분석/MMP 팬아웃 서비스**입니다. Firebase Analytics를 기본으로 하되 AppsFlyer / Adjust /
Singular / Airbridge 같은 MMP를 몇 개 붙이든, 게임 코드는 `IAnalyticsService` API를 **한 번만**
호출하면 등록된 모든 provider로 브로드캐스트됩니다.

버퍼링·예외 격리·수집 게이트 같은 정책은 provider(SDK 어댑터)가 아니라 서비스 자신이 갖고 있어서,
SDK 어댑터마다 같은 로직을 복붙하지 않습니다.

현재 실제로 구현된 provider는 **Debug** / **Firebase** / **Adjust** 셋입니다. AppsFlyer /
Singular / Airbridge 어댑터는 각각 별도 계획으로 붙습니다.

---

## 1. 빠른 시작

### 1.1 설정 에셋 만들기

`Assets/Settings/`(또는 원하는 위치)에 우클릭 → `Create > FoundationDI > Analytics Service Settings`.

| 필드 | 의미 |
| --- | --- |
| `Providers` | 동시에 사용할 provider(다중 선택). 켜진 것 전부로 브로드캐스트된다 |
| `Force Debug Only In Editor` | 켜면 에디터에서는 `Debug` provider만 생성한다. 개발 중 이벤트가 실제 대시보드를 오염시키는 것을 막는다 |
| `Provider Settings` | 어댑터 고유 설정 에셋 목록(6.1절). 설정이 필요 없는 어댑터는 비워 둔다 |
| `Collection Enabled By Default` | `CollectionEnabled`의 초기값(게임이 끄는 스위치). 동의 게이트는 아래 `Wait For Consent`가 맡는다 |
| `Wait For Consent` | 켜면(기본) ConsentService 판정으로 수집을 게이트한다(5절). 빌드 후처리가 Firebase 자동 수집을 기본으로 꺼 둔다 |
| `Exclude Firebase Test Lab` | 켜면(기본) Google Play 사전 출시 보고서(Firebase Test Lab) 기기에서 수집하지 않는다(5절, Android 전용) |

### 1.2 DI 등록

```csharp
using DarkNaku.FoundationDI;
using UnityEngine;
using Reflex;
using Reflex.Unity;

public class RootInstaller : MonoBehaviour, IInstaller
{
    [SerializeField] private AnalyticsServiceSettings _analyticsServiceSettings;

    public void InstallBindings(ContainerBuilder builder)
    {
        builder.RegisterAnalyticsService(_analyticsServiceSettings);
    }
}
```

> **Reflex 없이 쓰기(0.26)** — `var initializer = AnalyticsService.CreateProviderInitializer(settings);` → `AnalyticsService.Create(settings, initializer, consent)`. 동의 서비스에도 같은 `initializer`를 선행 작업으로 넘긴다(`ConsentService.Create(settings, new[] { initializer })`). 자세한 내용은 [패키지 README](../../../README.md#reflex-없이-쓰기).

`settings`가 `null`이면 에러 로그만 남기고 서비스를 등록하지 않습니다(등록 자체를 건너뛰므로,
주입받는 쪽에서 Reflex 해석 에러로 드러납니다).

### 1.3 사용

```csharp
public class GameFlow
{
    private readonly IAnalyticsService _analytics;
    private readonly IAdService _ads;

    public GameFlow(IAnalyticsService analytics, IAdService ads)
    {
        _analytics = analytics;
        _ads = ads;

        // 광고 수익을 분석으로 흘려보내는 배선. 자동으로 해주지 않는 이유는 3.3절 참고.
        _ads.Paid += _analytics.LogAdImpression;
    }

    public async Awaitable BootAsync()
    {
        // 이 호출 전에 발행한 이벤트도 버려지지 않는다 — 버퍼링됐다가 여기서 flush된다.
        await _analytics.InitializeAsync();

        _analytics.SetUserId(SaveData.PlayerGuid);
        _analytics.SetUserProperty("is_paying", "false");
    }

    public void OnLevelCleared(int level, float seconds)
    {
        _analytics.LogEvent("level_complete", new AnalyticsParams
        {
            { "level", (long)level },
            { "clear_time", (double)seconds },
        });
    }
}
```

---

## 2. 공개 API

```csharp
public interface IAnalyticsService : IDisposable
{
    bool IsInitialized { get; }
    Awaitable<bool> InitializeAsync();

    bool CollectionEnabled { get; set; }

    void LogEvent(string name);
    void LogEvent(string name, AnalyticsParams parameters);
    void LogPurchase(PurchaseInfo purchase);
    void LogAdImpression(AdImpression impression);

    void SetUserId(string userId);
    void SetUserProperty(string name, string value);
}
```

로깅 API는 전부 **동기 `void`**입니다. 5사 SDK 모두 로깅이 fire-and-forget이라 게임 코드가 전송
완료를 기다릴 이유가 없습니다. `InitializeAsync`만 비동기입니다 — Firebase가 Play 서비스 의존성
확인에서 실패할 수 있기 때문입니다.

`InitializeAsync`는 **재진입 안전**합니다. 진행 중에 다시 호출하면 새 초기화를 시작하지 않고 같은
결과에 편승하고, 이미 초기화됐으면 즉시 `true`를 반환합니다.

### 2.1 이벤트와 유저 프로퍼티는 다른 것이다

혼동하기 쉬운데, 이 둘은 개념도 SDK API도 처음부터 별개입니다.

| | 이벤트 | 유저 프로퍼티 |
| --- | --- | --- |
| 의미 | "지금 이 일이 일어났다" (시간축의 점) | "이 유저는 지금 이런 상태다" (유저에 붙어 지속) |
| 예 | `level_complete`, `purchase` | `player_level=37`, `is_paying=true` |
| API | `LogEvent(name, params)` | `SetUserProperty(k, v)` / `SetUserId(id)` |

### 2.2 `AnalyticsParams`

```csharp
_analytics.LogEvent("level_complete", new AnalyticsParams
{
    { "level", 12L },
    { "clear_time", 34.5 },
    { "difficulty", "hard" },
});
```

`Add` 오버로드가 **`string` / `long` / `double` 셋뿐**입니다. `bool`·`enum`·`DateTime`을 넣으면
**컴파일 에러**가 나므로 호출부가 명시적으로 변환해야 합니다. 의도된 마찰입니다 — Firebase는
지원하지 않는 타입의 파라미터를 런타임에 **조용히 버립니다.** 내부는 3-way union이라 박싱도
없습니다.

### 2.3 `LogPurchase`가 시맨틱 메서드인 이유

자유형 `LogEvent` 하나로는 구매를 처리할 수 없습니다. 5사가 전부 다릅니다.

| SDK | 이벤트 식별자 | 매출 전달 방식 |
| --- | --- | --- |
| Firebase | `"purchase"` | `value` + `currency` + `transaction_id` 파라미터 |
| AppsFlyer | `"af_purchase"` | `af_revenue` + `af_currency` 파라미터 |
| **Adjust** | **대시보드 발급 6자 토큰** (이름 아님) | `setRevenue(amount, currency)` — 전용 API |
| Singular | `sng_ecommerce_purchase` | `InAppPurchase(...)` — 전용 API |
| Airbridge | `airbridge.ecommerce.order.completed` | semantic `value` / `currency` / `transactionID` |

**Adjust가 결정적입니다.** 이벤트 "이름"이 아니라 토큰을 요구하므로 문자열 이름만 넘기는 API로는
원리적으로 매핑이 불가능합니다. 그래서 게임은 `PurchaseInfo` 하나만 넘기고 **번역은 각 어댑터가**
합니다. 이름→토큰 매핑이 필요한 SDK는 어댑터 자기 설정이 매핑 테이블을 들고, 정책 계층은 토큰의
존재조차 모릅니다.

> `PurchaseInfo.Price`는 **단가**이고 `Revenue`는 `Price * Quantity`입니다. Firebase의 `value`는
> 거래 총액이므로 어댑터가 `Revenue`를 넘깁니다 — 단가를 넘기면 수량이 2 이상일 때 매출이 샙니다.

---

## 3. 팬아웃 정책

### 3.1 라우팅은 없다

`LogEvent` 한 번은 **등록된 모든 provider**로 갑니다. "이 이벤트는 Firebase만"같은 규칙은 없습니다.
무엇을 무시할지는 각 어댑터(또는 MMP 대시보드)가 결정합니다. 규칙을 도입하면 "이 이벤트가 어디로
갔는가"가 코드 두 곳에 나뉘어 추적이 어려워집니다.

### 3.2 provider 하나가 죽어도 나머지는 산다

| 상황 | 동작 |
| --- | --- |
| provider가 로깅 중 예외를 던짐 | 그 provider만 에러 로그. 나머지는 정상 호출된다 |
| provider 하나가 초기화 실패 | 팬아웃 목록에서 제외. **`InitializeAsync`는 `true`** (나머지가 살아 있으므로) |
| provider 전부 초기화 실패 | `false` 반환, `IsInitialized`는 `false`. **버퍼는 유지되고 재호출 시 그대로 재시도된다** |
| provider가 요청됐는데 creator 미등록 | 그 provider만 에러 로그 후 건너뜀. Dummy로 폴백하지 않는다 |

전부 실패해도 재시도가 되는 이유: **네트워크 없이 앱을 켠 경우가 실제로 이 경로**이기 때문입니다.
한 번 실패했다고 그 세션 전체의 분석을 포기하지 않습니다.

### 3.3 광고 수익 연동은 수동 배선이다

```csharp
_ads.Paid += _analytics.LogAdImpression;
```

`AdService`의 `AdImpression`을 **그대로** 받습니다(새 타입을 만들어 변환하지 않습니다 — 같은
어셈블리이고 필드가 이미 `ad_impression` 파라미터와 1:1입니다).

자동으로 배선하지 않는 이유는 두 서비스가 서로를 모르는 상태로 남기기 위해서입니다. 자동 배선을
넣으면 "AnalyticsService를 쓰려면 AdService도 등록돼 있어야 한다"는 전제가 생기고 DI 해석 순서
의존이 따라옵니다. 한 줄 쓰는 편이 낫습니다.

> `LogAdImpression`의 파라미터에 `in`을 붙이지 않은 것은 의도적입니다. `in`이 붙은 메서드는
> `Action<T>`에 대입할 수 없어 위 한 줄이 컴파일되지 않습니다.

---

## 4. 초기화 전 호출은 버려지지 않는다

`InitializeAsync`가 끝나기 전의 호출은 버퍼에 담겼다가 초기화 완료 시 전달됩니다. **앱 첫 실행
초반(튜토리얼 시작, 첫 진입)은 지표상 가장 중요한 구간인데 정확히 거기서 유실이 나기 때문**입니다.

- **이벤트**(`LogEvent` / `LogPurchase` / `LogAdImpression`)는 **순서 보존 큐**에 담깁니다.
  **상한은 없습니다** — 초기화는 보통 수 초 안에 끝나고 그 사이 이벤트는 기껏해야 수십 개라,
  "무엇을 버릴 것인가"라는 답 없는 질문이 값어치할 만큼의 메모리 위험이 실재하지 않습니다.
- **유저 상태**(`SetUserId` / `SetUserProperty`)는 큐가 아니라 **latest-wins 슬롯**에 담깁니다.
  초기화 전에 같은 프로퍼티를 다섯 번 세팅해도 마지막 값 하나만 전달됩니다.
- **flush 순서는 수집 상태 → 유저 상태 → 이벤트**입니다. 유저 귀속이 붙은 상태로 이벤트가 나가야
  하기 때문입니다 — 순서가 뒤집히면 첫 이벤트들이 익명으로 집계됩니다.
- flush가 **전부 끝난 뒤**, `IAnalyticsFlushHook`을 구현한 provider에 `OnBufferedStateFlushed()`가
  한 번 갑니다(6.2절). Adjust 어댑터가 여기서 첫 세션 지연을 풉니다(8.4절).

> **첫 세션·인스톨에 실려야 하는 값은 `InitializeAsync`를 부르기 *전에* 넣으세요.**
> `SetUserId`/`SetUserProperty`는 버퍼되므로 순서가 뒤바뀌지 않습니다. `await` 이후에 넣으면
> Adjust의 인스톨 레코드에는 빠집니다 — 그 시점엔 이미 첫 세션이 나갔기 때문입니다.

---

## 5. `CollectionEnabled`와 동의 게이트

```csharp
_analytics.CollectionEnabled = false;   // 게임이 판단해서 밀어 넣는다
```

`false`면 `LogEvent` / `LogPurchase` / `LogAdImpression` / `SetUserId` / `SetUserProperty`가
**호출 즉시 드롭**됩니다. **버퍼에도 들어가지 않습니다** — 동의 전에 쌓아 뒀다가 동의 시점에 소급
전송하는 것은 게이트를 두는 의미 자체를 없앱니다.

동시에 모든 provider에 `SetCollectionEnabled(false)`가 전파됩니다. **이게 없으면 게이트가 사실상
무력합니다** — Firebase 같은 SDK는 우리가 `LogEvent`를 부르지 않아도 세션·화면 이벤트를 자동
수집하기 때문입니다.

초기값은 `AnalyticsServiceSettings.CollectionEnabledByDefault`에서 오고, **영속화하지 않습니다.**

### 동의 게이트 (Wait For Consent)

0.12부터 `Wait For Consent`(기본 켜짐)가 켜져 있고 `IConsentService`가 등록돼 있으면
(`../ConsentService/README.md`), `InitializeAsync`가 provider SDK를 초기화한 뒤 동의 판정을 기다리고
그 결과로 수집을 게이트합니다. 실제 수집은 `CollectionEnabled && 판정 == Granted`일 때만 켜집니다.

| 판정 | 언제 | 수집 | 초기화 전·판정 전 이벤트 |
|---|---|---|---|
| `Granted` | GDPR 지역에서 TCF Purpose 1 동의, GDPR 지역 아님(UMP `NotRequired`), UMP 미사용 | 켬 | 전송 |
| `Denied` | GDPR 지역에서 분석 거부 | 끔 (게임은 진행) | 폐기 |
| `Unknown` | 판정 불가(첫 실행 오프라인 등) | 끔 | 메모리에 유지, 재판정(`ConsentChanged`)에서 전송/폐기 |

- 설정 화면에서 동의를 바꾸면(`ConsentChanged`) 같은 규칙으로 다시 적용합니다.
- 동의 번역이 필요한 provider(Adjust)는 `IAnalyticsConsentAware.ApplyConsent`를 받습니다. 항상 flush 훅
  (`IAnalyticsFlushHook`, Adjust 첫 세션 지연 해제)보다 먼저이고, flush 훅은 처음 허용될 때 한 번만 불립니다.
- provider SDK 초기화는 `AnalyticsProviderInitializer`가 맡고 `IConsentPrerequisite`로도 등록됩니다.
  Google이 "UMP 전에 Firebase를 초기화하라"고 요구하므로 ConsentService가 UMP 전에 이것을 기다립니다.
- `IConsentService`가 등록되지 않았으면 경고를 남기고 동의를 기다리지 않습니다(0.11 동작).

### ATT와 GDPR형 동의는 다르다

혼동이 잦은 지점이라 명시해 둡니다.

- **ATT(iOS 추적 동의)** — 거부하면 OS가 IDFA를 막습니다. **하지만 그것으로 끝이 아닙니다.**
  Apple 기준에서 ATT 거부는 IDFA 차단이 아니라 **쿠키·핑거프린팅을 포함한 모든 크로스-컴퍼니
  추적 금지**입니다. "SDK는 그대로 돌아도 된다"고 읽으면 리젝됩니다 — 실제로 그렇게 읽고
  광고 SDK에 아무것도 통보하지 않았다가 App Store 5.1.1(iv)로 리젝된 적이 있습니다
  (2026-09-18, InfiniteSteps 1.1.7). 광고 쪽은 `AdService`가 `AdProviderContext.TrackingStatus`로
  provider까지 전달해 SDK에 비개인화를 통보합니다.

  **분석 수집은 ATT로 게이트하지 않습니다.** ATT가 막는 것은 IDFA 연결(추적)이고 자체 분석 전송이
  아닙니다. 수집 게이트는 GDPR 판정(위 표)만 봅니다.

  > **앱 런치 구간**: Firebase Analytics는 `InitializeAsync`가 돌기 전, 앱 런치 시점에 이미 수집을
  > 시작합니다. `Wait For Consent`가 켜진 설정이 있고 Firebase 어댑터가 활성이면 ConsentService의
  > `UmpPostProcess`가 `firebase_analytics_collection_enabled=false` /
  > `FIREBASE_ANALYTICS_COLLECTION_ENABLED = NO`를 **키가 없을 때만** 넣습니다.
- **GDPR형 수집 동의** — **OS가 강제하지 않습니다.** `FirebaseAnalytics.LogEvent()`를 부르면 그냥
  나갑니다. 앱이 안 부르거나 SDK에 명시적으로 꺼달라고 해야만 안 나갑니다. 그래서 게이트가
  필요합니다.

**동의 UI와 판정은 ConsentService가 맡습니다.** 이 서비스는 그 결과로 수집을 켜고 끄기만 합니다.

### Test Lab 기기 제외 (Exclude Firebase Test Lab)

Google Play에 빌드를 올리면 사전 출시 보고서가 Firebase Test Lab 실기기에서 앱을 돌립니다. 이 기기들이
GA4에는 신규 사용자(`first_open`)로, Adjust에는 인스톨로 잡혀 리텐션과 인스톨 수를 흐립니다.

- `Exclude Firebase Test Lab`(기본 켜짐)이면 `FirebaseTestLabDetector`가 `Settings.System`의
  `firebase.test.lab == "true"`로 판별합니다. Test Lab이면 **동의 거부와 같게** 다룹니다 — 버퍼에
  쌓지 않고, 모든 provider에 `SetCollectionEnabled(false)`를 보내고, flush 훅을 부르지 않아 Adjust의
  첫 세션(인스톨)이 나가지 않습니다.
- **동의를 묻지도 않습니다.** 로봇이 약관 동의 버튼을 누르면 수집이 켜지기 때문입니다.
- 판별 코드보다 Firebase의 `first_open`이 먼저 나가므로, 이 옵션이 켜져 있으면 `Wait For Consent`가
  꺼져 있어도 `UmpPostProcess`가 Android 매니페스트에 `firebase_analytics_collection_enabled=false`를
  넣습니다. 일반 기기는 초기화 flush에서 다시 켭니다.
- **Android 전용입니다.** iOS 앱 심사 기기는 판별할 방법이 없습니다. 이미 수집된 Test Lab 데이터는
  GA4 탐색 항목에서 세그먼트(국가·기기 모델·앱 버전)로 걸러야 합니다.

---

## 6. provider를 추가하는 방법

정책 계층(`AnalyticsService`)은 건드리지 않습니다. `AdService` README 5절과 같은 절차입니다.

1. SDK를 설치한다.
2. `SdkDefineTable.Entries`(`Editor/SdkDefines/`)에 한 줄 추가한다 — 심볼, SDK 대표 타입,
   표시 이름. SDK를 임포트하면 `FOUNDATIONDI_APPSFLYER` 같은 심볼이 자동으로 켜지고
   SDK를 지우면 꺼진다. 자동 관리를 쓰지 않는다면 심볼을 직접 정의해도 된다.
3. `FoundationDI.AppsFlyer` asmdef를 만든다. `references`에 `FoundationDI`, `defineConstraints`에
   2번 심볼을 넣는다. **`defineConstraints`가 충족되지 않으면 Unity는 이 asmdef를 통째로
   건너뛰므로** SDK 없는 프로젝트에서도 컴파일이 깨지지 않는다.
   - SDK가 **asmdef**로 제공되면 `references`에 그 asmdef 이름을 넣는다(AppLovin 어댑터가 그렇다).
   - SDK가 **precompiled DLL**로 제공되면 `overrideReferences: true` + `precompiledReferences`에
     DLL 이름을 넣는다(**Firebase 어댑터가 그렇다** — `Assets/Firebase/Plugins/*.dll`).
4. `IAnalyticsProvider`를 구현한다.
5. `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`에서 자신을 등록한다.
   **`BeforeSceneLoad`여야 합니다** — `ContainerScope.Configure`보다 먼저 돌아야 팩토리가 찾을 수 있습니다.

   ```csharp
   internal static class AppsFlyerInstaller
   {
       [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
       private static void Register()
       {
           AnalyticsProviderRegistry.Register(AnalyticsProviderType.AppsFlyer,
                                              _ => new AppsFlyerAnalyticsProvider());
       }
   }
   ```
6. **SDK 콜백이 메인 스레드에서 오는지 직접 확인한다.** `IAnalyticsProvider`는 모든 메서드가 메인
   스레드에서 호출된다고 전제하는 계약이고, 서비스는 어떤 마샬링도 대신 해주지 않습니다.
   SDK가 마샬링하지 않는다면 어댑터가 직접 메인 스레드로 옮겨야 합니다 — `AdService` README 5절의
   AppLovin 사례(같은 SDK, 같은 이벤트 이름인데 포맷에 따라 스레드가 다름)를 반드시 읽어 보세요.
7. **SDK 고유의 이름 제약 검사는 어댑터 안에 둔다.** 공통 계층에 두면 안 됩니다 — Firebase는
   `firebase_` 접두어를 금지하지만 AppsFlyer는 `af_` 접두어를 오히려 요구합니다. 공통 계층이 가장
   빡빡한 규칙을 강요하면 다른 SDK에서 멀쩡한 이벤트가 막힙니다.

`AnalyticsService`를 수정해야만 어댑터가 붙는다면 seam 설계가 잘못됐다는 신호입니다 — 멈추고 재검토합니다.

### 6.1 어댑터가 자기 설정을 갖는 방법

Firebase는 `google-services.json`이 설정을 대신하지만, Adjust는 **앱 토큰**과 **이름→토큰 매핑표**를
프로젝트가 들고 있어야 합니다. 그 값들을 `AnalyticsServiceSettings`에 직접 넣지 않습니다 — 정책
계층이 토큰의 존재를 알게 되고(2.3절), 코어 설정이 SDK가 늘 때마다 필드로 부풀어 오릅니다.

대신 어댑터가 **`AnalyticsProviderSettings`를 상속한 자기 `ScriptableObject`** 를 정의합니다.

```csharp
[CreateAssetMenu(menuName = "FoundationDI/AppsFlyer Analytics Settings")]
public sealed class AppsFlyerAnalyticsSettings : AnalyticsProviderSettings
{
    [SerializeField] private string _devKey;
    public string DevKey => _devKey;
}
```

그 에셋을 `AnalyticsServiceSettings`의 **Provider Settings** 목록에 끌어다 놓으면, 코어는 내용을
모른 채 목록째 들고 있다가 생성 시점에 그대로 넘깁니다. 자기 것을 고르는 일은 어댑터가 타입으로 합니다.

```csharp
AnalyticsProviderRegistry.Register(AnalyticsProviderType.AppsFlyer,
    ctx => new AppsFlyerAnalyticsProvider(ctx.GetSettings<AppsFlyerAnalyticsSettings>()));
```

`GetSettings<T>()`는 없으면 **예외가 아니라 `null`** 을 돌려줍니다. 설정이 없을 때 무엇을 할지가
어댑터마다 다르기 때문입니다 — Adjust는 앱 토큰이 없으면 초기화를 실패시켜야 하지만, 설정이 전부
선택값인 어댑터는 기본값으로 그냥 돌아도 됩니다. 여기서 던지면 그 판단을 뺏습니다.

> `AnalyticsProviderSettings`에는 멤버가 하나도 없습니다. 코어가 읽을 수 있는 공통 필드를 하나라도
> 두는 순간 "코어는 내용을 모른다"는 규칙에 예외가 생기고, 그 예외가 곧 두 번째 예외의 근거가 됩니다.

---

### 6.2 flush가 끝난 시점이 필요하면

SDK가 "초기화 직후에만 받는 값"을 갖고 있으면 `IAnalyticsProvider`만으로는 부족합니다. 코어가
버퍼된 유저 상태를 내보내는 것은 `InitializeAsync`를 **await한 뒤**라, 어댑터는 InitSdk 직후에
"파라미터가 아직 안 왔다"는 사실만 알 수 있습니다.

그 시점을 알려 주는 선택적 seam이 `IAnalyticsFlushHook` 하나입니다. 필요한 어댑터만 함께
구현하면 됩니다.

```csharp
public sealed class AdjustAnalyticsProvider : IAnalyticsProvider, IAnalyticsFlushHook
{
    public void OnBufferedStateFlushed()   // 버퍼된 유저 상태·이벤트가 모두 전달된 직후, 한 번
    {
        Adjust.EndFirstSessionDelay();
    }
}
```

초기화에 **실패한** provider에는 오지 않습니다(팬아웃 목록에 없으므로). 예외는 다른 호출과 같이
격리되므로, 훅에서 던져도 나머지 provider는 훅을 받습니다.

프레임을 세어 짐작하는 방식(`await Awaitable.NextFrameAsync()` 후 해제)을 쓰지 않은 이유는 둘입니다 —
시점이 버퍼 flush와 무관하게 흔들리고, EditMode에서는 프레임이 돌지 않아 검증할 수 없습니다.

---

## 7. Firebase 어댑터

| 서비스 호출 | Firebase |
| --- | --- |
| `InitializeAsync` | `FirebaseApp.CheckAndFixDependenciesAsync()` → `ContinueWithOnMainThread` → `DependencyStatus.Available` 확인 |
| `LogEvent(name, params)` | `FirebaseAnalytics.LogEvent(name, Parameter[])` |
| `LogPurchase` | `EventPurchase` + `ParameterValue`(=`Revenue`) / `ParameterCurrency` / `ParameterQuantity` / `ParameterItemID` / `ParameterTransactionID` + `Extra` 병합 |
| `LogAdImpression` | `EventAdImpression` + `ad_platform` / `ad_source` / `ad_unit_name` / `ad_format` / `value` / `currency` |
| `SetUserId` / `SetUserProperty` | 동명 API |
| `SetCollectionEnabled` | `SetAnalyticsCollectionEnabled` |

**이름 검증**: 이벤트명 40자 이내, 영문자로 시작하고 영숫자와 `_`만, `firebase_`/`google_`/`ga_`
예약 접두어 금지, 파라미터 25개 이내. 어긋나면 **경고만 남기고 버리지는 않습니다** — 판단은
SDK에게 맡기고 개발자에게만 알립니다. Firebase가 규칙 위반 이벤트를 조용히 버리기 때문에, 경고가
없으면 "왜 대시보드에 안 보이지"를 며칠 뒤에야 알게 됩니다.

> **⚠️ 현재 이 리포지토리에는 `google-services.json` / `GoogleService-Info.plist`가 없습니다.**
> 그래서 `CheckAndFixDependenciesAsync`가 `Available`을 반환하지 않고, **Firebase provider는
> 초기화에 실패합니다**(에러 로그를 남기고 팬아웃에서 제외됩니다 — 서비스 자체는 계속 동작합니다).
> 실제 전송을 검증하려면 Firebase 콘솔에서 앱을 등록하고 설정 파일을 프로젝트에 넣어야 합니다.

---

## 8. Adjust 어댑터

`FoundationDI.Adjust` asmdef(`FOUNDATIONDI_ADJUST` 게이트)에 들어 있습니다. SDK를 임포트하면
심볼이 자동으로 켜지고 SDK를 지우면 꺼집니다(`Editor/SdkDefines/`, 마커 어셈블리 `AdjustSdk.Scripts`).

### 8.1 설정

우클릭 → `Create > FoundationDI > Adjust Analytics Settings` 로 에셋을 만들고,
`AnalyticsServiceSettings`의 **Provider Settings** 목록에 넣습니다(6.1절).

| 필드 | 의미 |
| --- | --- |
| `Android App Token` / `iOS App Token` | 대시보드의 앱 토큰. **Adjust에서 Android와 iOS는 서로 다른 앱**이라 토큰도 다르다. 현재 빌드 타깃의 것이 쓰인다 |
| `Environment` | `Sandbox`는 테스트 콘솔로만 흘러가고 어트리뷰션에 집계되지 않는다. 출시 빌드는 `Production` |
| `Force Sandbox In Development Build` | 켜면 Development Build에서 위 설정과 무관하게 `Sandbox`로 강제한다. `Production`인 채로 테스트해 실데이터를 오염시키는 사고를 막는다 |
| `Delay First Session` | **0.12부터 무시된다 — 항상 켜진다.** 첫 세션(=인스톨) 전송을 버퍼 flush(동의 게이트가 있으면 처음 허용된 직후)까지 보류한다(8.4절) |
| `Log Level` / `Send In Background` | SDK 로그 레벨, 백그라운드 전송 여부 |
| `Event Tokens` | **이름 → 토큰** 매핑표. 게임 코드는 Firebase에 보내던 이름 그대로 `LogEvent`를 부른다 |
| `Purchase Event Token` | `LogPurchase`가 쓸 토큰. 비우면 구매를 Adjust로 보내지 않는다 |
| `Treat Unmapped Names As Tokens` | 표에 없는 이름을 토큰으로 그대로 간주해 보낸다. 이벤트 상수를 아예 토큰 문자열로 쓰는 프로젝트용 |
| `User Id Callback Key` | `SetUserId`가 실릴 전역 콜백 파라미터의 키(기본 `user_id`) |

### 8.2 매핑

| 서비스 호출 | Adjust |
| --- | --- |
| `InitializeAsync` | `Adjust.InitSdk(new AdjustConfig(appToken, environment))`. 앱 토큰이 비면 **에러 로그 후 `false`** — 팬아웃에서 제외된다 |
| `LogEvent(name, params)` | 표에서 토큰을 찾아 `Adjust.TrackEvent(new AdjustEvent(token))`. 파라미터는 **콜백 파라미터**로 붙는다 |
| `LogPurchase` | `Purchase Event Token` + `SetRevenue(Revenue, Currency)` + `ProductId` + `DeduplicationId`(=`TransactionId`) |
| `LogAdImpression` | `Adjust.TrackAdRevenue`. 토큰이 필요 없는 전용 API다 |
| `SetUserId` / `SetUserProperty` | `Adjust.AddGlobalCallbackParameter` (빈 값이면 `Remove~`) |
| `SetCollectionEnabled` | `Adjust.Enable()` / `Adjust.Disable()` |
| (버퍼 flush 완료) | `Adjust.EndFirstSessionDelay()`. `IAnalyticsFlushHook`으로 통보받는다(8.4절) |

**이름이 아니라 토큰인 것이 이 어댑터의 전부입니다.** `Adjust.TrackEvent`는 대시보드가 발급한
토큰만 받으므로 "이름을 그냥 보낸다"는 선택지가 없습니다. 표에 없는 이름은 **전송하지 않고
이름당 한 번만 경고**합니다 — 매 프레임 도는 이벤트에서 로그가 터지면 콘솔이 못 쓰게 됩니다.

**`DeduplicationId`를 반드시 채웁니다.** Adjust는 이 값이 같은 매출 이벤트를 한 번만 집계합니다.
`IAPService`는 스토어 재전달·복원에서 같은 거래를 다시 지급 경로에 태우므로(IAPService README의
`IIAPFulfillment`), 이게 없으면 매출이 부풀어 오릅니다.

**광고 수익 소스**는 `AdImpression.AdPlatform`에서 옮깁니다 — `AppLovin` → `applovin_max_sdk`,
`LevelPlay`/`IronSource` → `ironsource_sdk`, `AdMob` → `admob_sdk` 등. 모르는 값은 경고 후
`publisher_sdk`(Adjust가 "그 외" 용도로 지정한 값)로 보냅니다. 이 표를 인스펙터로 빼지 않은 이유는
양쪽 다 닫힌 집합이라 오타로 집계를 깨뜨릴 자리만 생기기 때문입니다.

### 8.3 Adjust에는 런타임 `SetUserId`가 없다

`AdjustConfig.ExternalDeviceId`는 **초기화 시점 전용**인데 `AnalyticsService`는 유저 상태를
초기화 **이후**에 flush합니다(4절) — 늘 늦습니다. 그래서 전역 콜백 파라미터로 이후 모든 이벤트에
실어 보냅니다. 콜백 URL을 쓰지 않는다면 이 값은 Adjust 대시보드에 보이지 않습니다.

> **⚠️ 실전송은 미검증입니다.** Adjust SDK는 **에디터에서 아무것도 하지 않습니다**
> (`Adjust.InitSdk`가 `IsEditor()`에서 즉시 반환합니다). 실기 빌드에서 대시보드 테스트 콘솔로
> 확인해야 합니다. 또 `Force Debug Only In Editor`가 켜져 있으면 에디터에서는 Adjust provider가
> 아예 생성되지 않습니다.

---

### 8.4 첫 세션에 전역 콜백 파라미터를 싣기

**Adjust는 첫 세션 패키지를 `InitSdk` 시점에 만들어 보냅니다.** 그래서 그 뒤에 붙인
`AddGlobalCallbackParameter`는 첫 세션에 실리지 않습니다 — A/B 그룹, 설치 버전, 유저 ID처럼
"유입 코호트"를 나누는 값이 정작 **인스톨 레코드에만 빠집니다.** 두 번째 세션부터는 정상이라
대시보드를 보다가 늦게 발견하기 쉽습니다.

0.12부터 첫 세션 지연은 항상 켜집니다(동의 전에 인스톨 세션이 나가지 않게 하려는 이유도 있습니다 — ConsentService README 6.2):

1. `InitializeAsync`가 `AdjustConfig.IsFirstSessionDelayEnabled = true`로 `InitSdk`를 부릅니다.
   SDK는 첫 세션을 보내지 않고 들고 있습니다.
2. 코어가 버퍼된 유저 상태 → 이벤트를 flush합니다. 전역 콜백 파라미터가 이 사이에 다 붙습니다.
3. flush가 끝나면 `OnBufferedStateFlushed()`에서 `Adjust.EndFirstSessionDelay()`를 부릅니다.
   첫 세션이 파라미터를 달고 나갑니다. 동의 게이트가 켜져 있으면 이 단계는 **처음 허용된 직후**이고,
   그 전에 DMA 동의 번역(`ApplyConsent`)이 먼저 갑니다. 거부·판정 전이면 첫 세션은 계속 보류됩니다.

```csharp
// 순서가 전부다. Initialize 앞에 넣은 값만 인스톨에 실린다.
_analytics.SetUserId(SaveData.PlayerGuid);
_analytics.SetUserProperty("ab_group", abTest.Group.ToString());
_analytics.SetUserProperty("install_version", installVersion);

await _analytics.InitializeAsync();
```

**주의할 점 둘.**

- **지연은 모든 provider의 초기화가 끝날 때까지 이어집니다.** provider는 순차로 초기화되므로,
  Firebase의 `CheckAndFixDependenciesAsync`가 오래 걸리는 콜드 스타트에서는 첫 세션이 그만큼
  늦게 나갑니다(세션 자체가 유실되는 것은 아닙니다). 인스톨에 실을 파라미터가 없다면 켜지 마세요 —
  기본값이 꺼짐인 이유입니다.
- **SDK 콜백으로 늦게 오는 값은 이 창에 못 들어옵니다.** `Adjust.GetAdid`/`GetAttribution` 같은
  비동기 식별자는 첫 세션이 나간 뒤에 도착합니다. 동기적으로 알 수 있는 값만 인스톨에 실립니다.

---

## 9. 구조

```
AnalyticsService/
├── IAnalyticsService.cs               공개 계약
├── AnalyticsService.cs                팬아웃 + 버퍼 + 상태 슬롯 + 예외 격리 + 수집 게이트
├── AnalyticsTypes.cs                  AnalyticsParamValue / AnalyticsParams / PurchaseInfo / AnalyticsServiceOptions
├── AnalyticsServiceRegistration.cs    builder.RegisterAnalyticsService(settings)
├── Providers/
│   ├── IAnalyticsProvider.cs          SDK seam
│   ├── IAnalyticsFlushHook.cs         버퍼 flush 완료 통보(선택적 seam, 6.2절)
│   ├── IAnalyticsProviderFactory.cs / AnalyticsProviderFactory.cs
│   ├── AnalyticsProviderRegistry.cs   옵셔널 어셈블리가 자신을 등록하는 진입점
│   ├── Debug/                         콘솔에 찍는 provider (SDK 없이 흐름 확인용)
│   ├── Firebase/                      ← FoundationDI.Firebase asmdef 가 이 폴더를 도려낸다
│   └── Adjust/                        ← FoundationDI.Adjust asmdef 가 이 폴더를 도려낸다
└── Settings/
    ├── AnalyticsProviderType.cs       [Flags] enum
    ├── AnalyticsProviderSettings.cs   어댑터 고유 설정의 기반(멤버 없는 마커)
    └── AnalyticsServiceSettings.cs    ScriptableObject + ToOptions()
```

- `AnalyticsService`는 `ScriptableObject`를 직접 참조하지 않고 `AnalyticsServiceOptions`
  (`readonly struct`)를 받습니다. EditMode 테스트가 SO 없이 서비스를 조립할 수 있게 하기 위함입니다.
- **`AnalyticsProviderType`은 `[Flags]`입니다.** `AdService`의 `AdProviderType`과 다른 점이며,
  광고는 미디에이션 SDK 하나만 붙지만 분석은 여럿이 동시에 붙는 것이 정상이기 때문입니다.
- `Debug` provider도 팩토리가 직접 `new` 하지 않고 레지스트리를 거칩니다. 팩토리에 "Debug만
  특별대우"하는 분기가 생기는 순간 그 분기가 곧 규칙의 예외가 되기 때문입니다.

---

## 10. IL2CPP 빌드에서의 어댑터 보존

**어댑터 어셈블리(`FoundationDI.Firebase`, `FoundationDI.Adjust`)는 IL2CPP 빌드에서 보존되어야 한다.**

코어(`FoundationDI`)는 어댑터를 참조하지 않는다 — 참조하면 순환이 된다. 대신 어댑터가
`[RuntimeInitializeOnLoadMethod]`로 스스로를 `AnalyticsProviderRegistry`에 등록하고 코어는 조회만 한다.
그 결과 어댑터는 참조 그래프상 어디에서도 닿지 않는 섬이 되고, IL2CPP 링커는 닿지 않는
어셈블리를 통째로 걷어낸다. 등록이 일어나지 않으면 조회가 비어 그 provider만 팬아웃에서 빠진다. 다른 provider는 그대로 동작하므로
**서비스가 죽지 않고 데이터만 조용히 덜 들어온다** — 셋 중 가장 늦게 발견되는 형태다.

**에디터에서는 링커가 돌지 않아 재현되지 않는다 — 빌드해 봐야만 드러난다.** 문서가 없으면
매번 같은 시간을 쓰게 되는 종류의 실패다.

### 10.1 패키지가 스스로 막는다 (소비 프로젝트가 할 일 없음)

- `FoundationDILinkXmlGenerator`(`Editor/Linker/`)가 `IUnityLinkerProcessor`로 빌드마다
  link.xml을 생성해 링커에 넘긴다. 어댑터 어셈블리와 **그 뒤의 SDK 어셈블리**(`Firebase.App`/`Firebase.Analytics`/`Firebase.TaskExtension`, `AdjustSdk.Scripts`)를
  함께 보존한다.
- 각 어댑터 폴더의 `AssemblyInfo.cs`에 `[assembly: AlwaysLinkAssembly]`가 붙어 있다.
  생성 link.xml이 닿지 않는 빌드 경로에서도 어댑터 자신은 살아남게 하는 2차 방어선이다.

> 어댑터만 보존해서는 부족하다. 링커는 어댑터가 실제로 건드리는 멤버만 남기는데,
> Adjust는 네이티브가 `UnitySendMessage`로 이름을 찍어 관리 코드를 되부르기 때문에 링커가 그
> 사용을 볼 수 없다. 실제로 이번 사고에서 `MaxSdk`가 통째로 사라졌다.


> **link.xml 파일을 패키지에 그냥 넣어 두는 방법은 통하지 않는다.** 에디터가 사용자 link.xml을
> 수집하는 곳은 `UnityEditorInternal.AssemblyStripper.GetUserBlacklistFiles` 하나뿐이고, 그
> 구현은 `Directory.GetFiles("Assets", "link.xml", SearchOption.AllDirectories)`다. 즉 `Assets/`
> 아래만 본다. UPM(git URL)으로 설치하면 패키지는 `Library/PackageCache/` 아래에 놓이므로
> 거기 넣어 둔 link.xml은 영원히 읽히지 않는다.

### 10.2 빌드에서 확인하는 방법

빌드 산출물의 global-metadata에 타입 이름이 남아 있는지 본다.

```bash
# Android APK
unzip -p app.apk assets/bin/Data/Managed/Metadata/global-metadata.dat \
  | strings | grep -E 'FirebaseInstaller|FirebaseAnalyticsProvider|AdjustInstaller|AdjustAnalyticsProvider'
```

하나도 안 나오면 어셈블리가 통째로 스트리핑된 것이다. 런타임 증상은 이 에러 로그다.

```
[AnalyticsService] Firebase provider가 요청됐지만 등록된 creator가 없다. FOUNDATIONDI_FIREBASE
심볼이 없어 어댑터가 컴파일되지 않았거나, IL2CPP 빌드에서 FoundationDI.Firebase 어셈블리가
통째로 스트리핑된 것이다(에디터에서는 재현되지 않는다). 이 provider만 건너뛴다.
```

### 10.3 어댑터를 추가할 때

`SdkDefineTable.Entries`(`Editor/SdkDefines/`)에 한 줄 넣는 것이 전부다 — 심볼, 판정용
어셈블리, 어댑터 어셈블리, 보존할 SDK 어셈블리가 한 곳에 있다. 빠뜨리면
`FoundationDILinkXmlTest`가 asmdef와 대조해 EditMode에서 잡는다(스트리핑 자체는 EditMode에서
재현할 수 없지만, 표 누락은 잡을 수 있다).

## 11. 알려진 범위 밖

- **AppsFlyer / Singular / Airbridge 어댑터** — seam과 매핑표만 준비돼 있습니다.
- **`google-services.json` 없이의 Firebase 실전송 검증** — 설정 파일이 있어야 합니다(7절).
- **라우팅 규칙** — 이벤트별로 provider를 골라 보내는 기능은 없습니다. 전체 브로드캐스트만 합니다.
- **이벤트 이름 상수 생성** — `SoundService`의 `SFX`/`Track` 같은 에디터 생성 상수는 두지 않습니다.
  게임마다 이벤트 어휘가 달라서, 필요하면 게임이 자기 `static class GameEvents`를 두면 됩니다.
- **오프라인 큐 / 재전송** — 초기화 전 버퍼링만 합니다. 초기화 이후 네트워크 실패 시 재전송은
  각 SDK가 자체적으로 처리하는 영역입니다.
- **BigQuery·대시보드 설정, 이벤트 스키마 정의** — 서비스가 아니라 운영의 영역입니다.
- **스레드 안전성** — 메인 스레드 단독 접근 전제이며 잠금이 없습니다. SDK 콜백을 메인 스레드로
  마샬링하는 책임은 어댑터에 있습니다.
