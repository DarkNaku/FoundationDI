# plan.md

## 완료: UINavigator 닫히는 팝업 재사용 버그 · View 미리 만들기 (0.25.1)

Supermarket 요청(MarketHero 5a 최종 리뷰): 팝업 닫기 애니메이션 중에 메시지로 같은 팝업을 `reuse`로 열면 닫히는 팝업이 돌아와 아무것도 열리지 않았다. 큰 팝업은 첫 열기에 생성 비용이 몰린다.

UINavigator (UINavigatorPopupStackTests)
- [x] 닫히는 중인 팝업은 재사용하지 않고 새로 연다
- [x] 닫히는 중에 해제돼도 예외가 나지 않는다
- [x] 미리 만들어 둔 팝업은 처음 열 때 인스턴스를 새로 만들지 않는다
- [x] 미리 만들어 둔 뷰는 보이지 않는다

## 완료: UINavigator 팝업 재사용 · 열린 팝업 스택 · 스택 변경 알림 (0.25.0)

Supermarket 요청(MarketHero UI를 UINavigator로 옮기는데, 이미 열린 상점·설정 창을 다시 누르면 새로 띄우지 않고 맨 위로 올려야 하고, HUD·토스트가 팝업이 열리고 닫힐 때 따라 반응한다).
`Popup<T>(bool reuse = false)` — 기본은 지금처럼 새 팝업, `reuse`면 열려 있거나 표시 대기 중인 같은 타입을 돌려주고 맨 위로. 닫기를 요청한 팝업은 재사용하지 않는다. `Popups`(아래 → 위), `PopupsChanged`.

UINavigator (UINavigatorPopupStackTests)
- [x] 재사용으로 열면 이미 열린 같은 타입 팝업을 돌려준다
- [x] 재사용으로 열면 표시 대기중인 같은 타입 팝업을 돌려준다
- [x] 재사용으로 열면 아래에 있던 팝업이 맨 위로 오고 입력도 옮겨간다
- [x] 재사용이어도 열린 팝업이 없으면 새로 연다
- [x] 닫기를 요청한 팝업은 재사용하지 않고 새로 연다
- [x] 기본 Popup은 지금처럼 같은 타입도 새로 연다
- [x] Popups는 아래부터 위 순서다
- [x] 팝업이 쌓이고 빠지고 순서가 바뀔 때마다 PopupsChanged가 온다

## 완료: MessageService 발행 시 GC 할당 없애기 (0.24.0)

Supermarket 요청(MarketHero GameEvents를 IMessageService로 옮기는데 돈·판매·손님 결제 이벤트가 초당 여러 번 발행된다).
`Publish`가 매번 `GetInvocationList()`로 배열을 만든다 → 타입별 구독자 배열을 copy-on-write로 들고(구독/해제 때만 새 배열), 발행은 현재 배열을 그대로 돈다. 발행 중 구독/해제 스냅샷·예외 격리·중복 구독 규칙은 유지.

MessageService (MessageServiceTest)
- [x] 구독자가 있어도 발행은 GC 할당을 만들지 않는다

## 완료: UINavigator 뒤로 가기 · UIButton 누르고 있기 반복 (0.23.0)

Supermarket(MarketHero 이전) 요청. 설계 `docs/superpowers/specs/2026-12-03-ui-back-and-hold-repeat-design.md`, 계획 `docs/superpowers/plans/2026-12-03-ui-back-and-hold-repeat.md`.

뒤로 가기 (UINavigatorBackTests)
- [x] 팝업이 열려 있으면 뒤로가기가 맨 위 팝업만 닫는다
- [x] 닫히지 않는 팝업이 true를 돌려주면 아무것도 닫히지 않고 이벤트도 없다
- [x] 맨 위 팝업이 false를 돌려주면 페이지에 묻지 않고 BackUnhandled가 난다
- [x] 팝업이 없으면 현재 페이지의 OnBack을 부른다
- [x] 페이지 기본값은 처리하지 않아 BackUnhandled가 난다
- [x] 아무 화면도 없으면 BackUnhandled가 난다
- [x] 전환 중 뒤로가기는 삼키고 이벤트를 내지 않는다
- [x] 팝업이 열리는 중의 뒤로가기는 아래로 떨어지지 않는다
- [x] 폐기된 내비게이터의 뒤로가기는 false를 돌려준다

뒤로 키 감지 (UINavigatorBackKeyTests)
- [x] 뒤로 키가 눌리면 UIRoot가 내비게이터의 뒤로가기를 부른다
- [x] HandleBackKey가 꺼져 있으면 키를 눌러도 아무것도 하지 않는다
- [x] 키가 눌리지 않으면 아무것도 하지 않는다

누르고 있기 반복 (UIButtonTest)
- [x] 반복이 꺼져 있으면 누르고 있어도 클릭은 떼는 순간 한 번이다
- [x] 지연 시간 전에 떼면 일반 클릭 한 번이다
- [x] 지연 시간이 지나면 클릭이 반복된다
- [x] 반복 간격은 횟수에 따라 시작값에서 끝값으로 줄어든다
- [x] 반복이 한 번이라도 났으면 뗄 때 클릭이 더 나가지 않는다
- [x] 포인터가 버튼 밖으로 나가면 반복이 멈춘다
- [x] 누르는 중 interactable이 꺼지면 반복이 멈추고 다시 켜져도 재개하지 않는다
- [x] 비활성화되면 누름 상태가 초기화된다

## 완료: AdService 초기화 상태를 분석 사용자 속성(`ad_state`)으로 (0.21.0)

BlockAway 요청(docs/TODO.md 13). 광고 SDK가 준비되지 않은 채 플레이한 비율을 국가·버전별로 보려고 한다.
AdService는 상태만 노출하고(`InitState`/`InitStateChanged`), 연결 클래스 `AdStateReporter`가 `ad_state` 사용자 속성을 설정한다.
설정 `Report State To Analytics`(기본 끔)가 켜져 있고 `IAnalyticsService`가 등록돼 있을 때만 `AdService`를 해석하는 시점에 만든다.
값: `pending` · `waiting_consent` · `ready` · `ready_restricted`(판정 미완료로 개인 맞춤을 끈 채 초기화) · `failed`.

AdService 상태 (AdServiceInitStateTest)
- [x] 처음 상태는 Pending이다
- [x] 동의가 광고를 허용하지 않으면 WaitingConsent다
- [x] provider 초기화가 성공하면 Ready, 실패하면 Failed다
- [x] 판정 미완료로 개인 맞춤을 끈 채 초기화하면 ReadyRestricted다
- [x] 동의 대기 중 허용되어 초기화되면 Ready로 바뀌고, 상태가 바뀔 때만 알린다

AdStateReporter (AdStateReporterTest)
- [x] 만들자마자 ad_state를 현재 상태로 설정한다(지난 세션 값을 덮는다)
- [x] 상태가 바뀔 때마다 ad_state를 갱신한다
- [x] 해제하면 더 이상 갱신하지 않는다

등록 (AdServiceRegistrationTest)
- [x] 옵션이 켜져 있고 분석 서비스가 있으면 AdService를 해석할 때 ad_state를 설정한다
- [x] 옵션이 꺼져 있으면 ad_state를 설정하지 않는다
- [x] 옵션이 켜져 있어도 분석 서비스가 없으면 경고만 남긴다

실기 확인
- [ ] BlockAway: GA4 DebugView에서 ad_state가 pending → ready로 바뀌고 level_start에 붙는다

## 완료: AppUpdateService — 스토어 새 버전 확인 (0.20.0)

스토어에 새 버전이 올라왔는지 서버 없이 확인하고 스토어로 보낸다. 대상은 Google Play·App Store뿐이다(원스토어 제외).
서비스는 **확인과 이동만** 한다. 언제 확인할지, 팝업을 띄울지, 업데이트를 강제할지(최소 버전 비교 등)는 게임이 정한다.
게임은 서비스가 `Available`일 때만 막아야 한다. 단계적 출시에서 빠진 유저나 iOS 조회 캐시가 늦은 유저를 가두지 않기 위해서다.

- 공개 API: `IAppUpdateService { Awaitable<AppUpdateCheckResult> CheckAsync(); bool OpenStore(); }`
- 결과: `Status`(Available / UpToDate / Unknown), `DaysSinceRelease`(int?), `Priority`(int?, Android 전용)
- 플랫폼 창구 seam `IAppUpdateStore`. `AppUpdateStoreFactory`가 `Application.platform`으로 고른다(ReviewService와 같은 형태).
- Android: Play In-App Updates(`com.google.android.play:app-update`)를 JNI로 부른다. 의존성 XML은 설정 `Use Play App Update`로 생성·삭제한다.
  스토어 이동은 인앱 업데이트 흐름이 아니라 `market://` 스토어 페이지다(iOS와 동작을 맞춘다).
- iOS: iTunes Lookup(`itunes.apple.com/lookup?bundleId=..&country=..`)을 HTTP seam으로 부른다. 국가는 설정값이다.
  스토어 이동은 마지막 조회의 `trackId`로 `itms-apps://apps.apple.com/app/id<trackId>`를 연다.

버전 비교 (AppVersionTest)
- [x] 버전을 문자열이 아니라 숫자 단위로 비교한다(1.10.0 > 1.9.3)
- [x] 자릿수가 다르면 빈 자리를 0으로 본다(1.2 = 1.2.0)
- [x] 숫자가 아닌 마디가 있으면 비교하지 못한다

서비스 (AppUpdateServiceTest)
- [x] CheckAsync는 창구의 확인 결과를 그대로 돌려준다
- [x] 창구가 확인 중 예외를 내면 Unknown을 돌려주고 경고만 남긴다
- [x] 창구를 만들지 못하면 Unknown을 돌려주고 다시 만들지 않는다
- [x] OpenStore는 창구에 넘기고 예외가 나면 false를 돌려준다
- [x] 해제하면 창구를 해제한다
- [x] 에디터·미지원 플랫폼 창구는 Unknown이고 스토어를 열지 않는다

App Store 조회 (AppStoreLookupTest)
- [x] 번들 ID와 설정한 국가로 조회 URL을 만든다
- [x] 스토어 버전이 설치 버전보다 높으면 Available이고 출시 후 지난 날짜를 센다
- [x] 스토어 버전이 같거나 낮으면 UpToDate다
- [x] 조회 결과가 없으면(그 국가에 미출시) Unknown이다
- [x] 응답이 비었거나 스토어 버전을 읽지 못하면 Unknown이다(요청 실패는 예외로 올려 서비스가 Unknown으로 바꾼다)
- [x] 새 버전이 요구하는 OS보다 기기 OS가 낮으면 UpToDate다
- [x] OpenStore는 마지막 조회의 trackId로 스토어를 열고 조회 전이면 false다

Play 결과 번역 (PlayAppUpdateMapperTest)
- [x] 업데이트 가능·개발자 시작 업데이트 진행 중은 Available, 없음은 UpToDate, 그 밖은 Unknown이다
- [x] 경과 일수가 없으면 null이고 우선순위는 업데이트 가능일 때만 싣는다
- [x] 스토어 페이지는 market URL이다

등록·에디터
- [x] 등록하면 IAppUpdateService가 싱글턴으로 해석된다 (AppUpdateServiceRegistrationTest)
- [x] 설정이 null이면 에러를 남기고 등록하지 않는다
- [x] Use Play App Update에 따라 의존성 XML을 만들고 지운다 (PlayAppUpdateDependenciesFileTest)

실기 확인
- [ ] Android: 내부 앱 공유로 낮은 버전 설치 → Available, 스토어 페이지 이동
- [ ] iOS: 출시된 앱의 낮은 버전(TestFlight 등) → Available, 스토어 이동 / 최신 버전 → UpToDate

## 완료: IAPService — 원스토어 어댑터 (0.18.0)

BlockAway 요청. 한국 원스토어 빌드에서 같은 `IIAPService`로 결제한다. 원스토어 Unity 플러그인 v1.3.4(SDK 21.04.00)은
asmdef가 없어 게임이 `OneStoreCorpPlugins.asmdef`를 만들고(에디터 메뉴), `FOUNDATIONDI_ONESTORE`(SdkDefineTable) 게이트의
`FoundationDI.OneStore` 어셈블리가 그 이름을 참조한다. 정책 계층(`OneStoreIAPService`)은 `IOneStoreClient` seam으로
테스트하고, SDK 번역 계층(`OneStorePurchaseClient`)은 기기에서 확인한다.

초기화 (OneStoreIAPServiceTest)
- [x] 상품을 조회해 공용 ID와 원화 가격으로 초기화한다
- [x] 일부 상품만 조회되면 받은 상품으로 초기화하고 빠진 ID를 경고한다
- [x] 상품 조회가 실패하면 초기화가 실패한다
- [x] 연결과 상품 조회가 끝나지 않으면 두 시간 제한을 더한 뒤 실패한다

구매
- [x] 소모성을 사면 지급하고 소비한다
- [x] 비소모성을 사면 지급하고 승인하며 소유로 기록한다
- [x] 이미 소유한 비소모성은 결제 화면을 띄우지 않는다
- [x] 사용자가 취소하면 UserCancelled로 끝나고 로그를 남기지 않는다
- [x] 그 밖의 실패는 원스토어 응답 코드로 끝난다
- [x] 진행 중인 구매가 있으면 두 번째 구매는 NotReady다
- [x] 지급이 실패하면 확정하지 않는다
- [x] 영수증 검증이 실패하면 지급도 확정도 하지 않는다
- [x] 이미 소유 응답이면 DuplicateTransaction으로 끝나고 미확정 구매를 지급한다
- [x] 결제 완료 상태가 아닌 구매는 지급하지 않는다
- [x] 요청 없이 온 구매도 지급하고 확정한다

미확정 구매·소유 동기화
- [x] 초기화 때 미확정 구매를 재전달로 지급하고 확정한다
- [x] 승인된 비소모성은 지급 없이 소유로 맞추고 목록에 없으면 회수한다
- [x] 복원은 구매 조회로 소유를 되살리고 수를 센다
- [x] 복원 조회가 실패하면 RestoreFailed로 끝난다
- [x] 지급 처리기가 준비되지 않으면 보류했다가 ProcessUnconfirmedAsync로 지급한다
- [x] 확정이 반영되기 전에 조회에 다시 와도 두 번 지급하지 않는다
- [x] ProcessUnconfirmedAsync를 연달아 불러도 조회는 한 번만 한다
- [x] 해제하면 대기 중인 구매가 Disposed로 끝나고 클라이언트를 닫는다
- [x] 가격은 통화에 맞춰 찍고 기호가 있으면 그대로 쓴다

등록·카탈로그 (OneStoreIAPServiceRegistrationTest)
- [x] 등록하면 IIAPService가 싱글턴으로 해석되고 라이선스 키가 전달된다
- [x] 검증기를 등록하지 않으면 원스토어 검증기를 쓴다
- [x] 게임이 등록한 지급 처리기와 검증기를 쓴다
- [x] 코드로 넘긴 상품은 원스토어 ID를 쓰고 비면 공용 ID를 쓴다

실기 확인
- [ ] BlockAway 원스토어 빌드: 로그인 안 된 기기에서 초기화 → 로그인 화면 → 상품 조회
- [ ] 소모성 구매 → 지급 → 소비 뒤 같은 상품 재구매
- [ ] 비소모성(광고 제거) 구매 → 승인 → 재설치 뒤 초기화로 소유 복구
- [ ] 결제 직후 앱 강제 종료 → 다음 실행에서 지급·확정
- [ ] IL2CPP 릴리스 빌드에서 AndroidJavaProxy 콜백이 살아 있다(OneStoreCorpPlugins 보존)

## 완료: IAPService — 미확정 구매 보류·재처리, 시간 제한, 서버 검증 (0.17.0)

PaperHero 요청(docs/TODO.md 6~12). 진행 데이터가 씬에서 늦게 준비되는 방치형 RPG, 결제 상품 49개 전부 소모성.

보류·재처리 (IAPServiceUnconfirmedTest)
- [x] 지급 처리기가 준비되지 않았으면 재전달된 구매를 보류한다
- [x] 준비된 뒤 ProcessUnconfirmedAsync를 부르면 보류한 구매를 지급하고 확정한다
- [x] 보류 중에 같은 트랜잭션이 다시 와도 한 번만 지급한다
- [x] 준비되지 않았을 때 한 구매는 FulfillmentNotReady로 끝나고 준비되면 지급된다
- [x] 소모성 상품이 있는데 지급 처리기가 없으면 초기화 때 경고한다
- [x] 지급이 실패한 구매를 ProcessUnconfirmedAsync로 다시 처리한다
- [x] ProcessUnconfirmedAsync를 연달아 불러도 조회는 한 번만 한다
- [x] 초기화 전에는 ProcessUnconfirmedAsync가 아무것도 하지 않는다
- [x] 구매 대기 중에 같은 상품의 재전달 주문이 처리돼도 대기 중인 구매는 끝나지 않는다
- [x] 미확정 구매 때문에 거절되면 DuplicateTransaction으로 끝나고 미확정 구매를 다시 처리한다

시간 제한·일부 누락 (IAPServiceTimeoutTest)
- [x] 일부 상품만 조회되면 받은 상품으로 초기화하고 빠진 ID를 경고한다
- [x] 일부 누락이 먼저 와도 받은 상품을 기다려 초기화한다
- [x] 상품이 하나도 조회되지 않으면 초기화가 실패한다
- [x] 연결 이벤트가 오지 않으면 시간 제한 뒤 실패하고 다시 부르면 재시도한다
- [x] 상품 조회가 끝나지 않으면 시간 제한 뒤 초기화가 실패한다
- [x] 구매 조회가 끝나지 않아도 시간 제한 뒤 초기화는 성공한다
- [x] 구매 결과가 오지 않으면 시간 제한 뒤 Timeout으로 끝나고 늦게 온 주문은 지급된다
- [x] 구매 시간 제한은 기본으로 꺼져 있다

서버 검증·검증 실패 정책 (IAPServiceValidationTest)
- [x] 비동기 검증기가 Valid면 지급하고 확정한다
- [x] 비동기 검증기가 Invalid면 지급도 확정도 하지 않고 InvalidReceipt로 끝난다
- [x] 비동기 검증기가 RetryLater면 확정하지 않고 재처리 때 다시 검증한다
- [x] 비동기 검증기가 예외를 던지면 RetryLater로 본다
- [x] 로컬 검증이 실패하면 비동기 검증기를 부르지 않는다
- [x] 비동기 검증을 기다리는 사이 해제되면 확정하지 않는다
- [x] 기본 정책은 검증 실패 구매를 확정하지 않고 로그는 트랜잭션마다 한 번만 남긴다
- [x] ConfirmWithoutGrant면 검증 실패한 소모성 구매를 지급 없이 확정한다
- [x] ConfirmWithoutGrant여도 비소모성은 확정하지 않는다

코드 상품 목록 (UnityIAPCatalogTest)
- [x] 코드로 넘긴 상품을 스토어별 ID와 Unity 타입으로 바꾼다
- [x] 코드로 넘긴 상품의 중복 ID와 빈 ID는 경고하고 뺀다
- [x] 옵션에 상품 목록을 넘기면 IAP Catalog 대신 쓴다
- [x] 상품 목록 공급자가 예외를 던지면 에러를 남기고 빈 카탈로그로 둔다

등록 (IAPServiceRegistrationTest)
- [x] 서버 검증기와 옵션이 전달되고 없으면 서버 검증을 하지 않는다

실기 확인
- [ ] Android: 콘솔에 없는 상품 ID 를 섞어도 상점이 열리고 경고에 그 ID 가 남는다(Unity IAP 5.4 의 이벤트 순서)
- [ ] Android: 소모성 미확정 구매가 남은 채 같은 상품을 사면 DuplicateTransaction 뒤 미확정 구매가 지급된다
- [ ] PaperHero: 진행 데이터 로드 전 재전달 → 로드 뒤 ProcessUnconfirmedAsync 로 지급


## 완료: LocalNotificationService — 알림 데이터·연 알림·첫 권한 결과·게임 저장소 (0.16.0)

BlockAway·BigTopSmash 의 LocalNotifications 를 기능 손실 없이 옮기기 위해 필요한 것들.

LocalNotificationService 테스트
- [x] 알림에 실은 데이터를 그대로 예약한다
- [x] Start하면 알림을 눌러 연 것을 한 번만 알린다
- [x] 앱이 포커스를 되찾으면 새로 누른 알림을 알린다
- [x] 알림으로 열지 않았으면 알리지 않는다
- [x] 연 알림을 읽다 예외가 나도 예약은 한다
- [x] 처음 물을 때 이미 권한이 있으면 AlreadyGranted를 알린다
- [x] 권한 창에서 허용하면 Granted, 거절하면 Denied를 알린다
- [x] 설정 화면에서 다시 물은 결과는 알리지 않는다

PlayerPrefsLocalNotificationStorage 테스트
- [x] 처음 보는 알림만 연 것으로 기록하고 새 인스턴스에서도 기억한다
- [x] 데이터가 없는 알림은 기록하지 않는다

등록 테스트
- [x] 게임이 저장소를 먼저 등록했으면 그것을 쓴다
- [x] 채널 옵션은 알림 창구를 처음 만들 때 바꾼다

실기 확인
- [ ] Android·iOS: 알림을 눌러 열면 Opened 가 한 번 오고, 다시 켜도 오지 않는다


## 완료: ConsentService — 네이티브 약관 창 (본문 속 링크)

시스템 알림창 모양의 약관 창에서 본문 속 "이용약관"·"개인정보 처리방침" 글자를 링크로 만든다.
iOS는 커스텀 뷰 컨트롤러(Liquid Glass), Android는 AlertDialog. `Use Native Prompt`로 켠다.

PolicyMessageFormatter 테스트
- [x] 자리표시자를 라벨로 바꾸고 그 자리에 링크를 건다
- [x] 자리표시자가 없으면 본문에 있는 라벨 첫 위치에 링크를 건다
- [x] 본문에 라벨이 없으면 줄을 바꿔 붙이고 링크를 건다
- [x] URL이 비어 있으면 라벨만 넣고 링크를 걸지 않는다

NativePolicyAgreementPrompt 테스트
- [x] 링크가 걸린 본문으로 네이티브 창을 띄우고 동의하면 완료된다
- [x] 네이티브 창을 못 띄우면 대체 창을 쓴다
- [x] 닫으면 네이티브 창을 정리하고 늦게 온 동의는 무시한다

PolicyContentSelector 테스트 (Localized Texts)
- [x] 기기 언어와 같은 항목의 문구를 쓴다
- [x] 맞는 언어가 없으면 기본 문구를 쓴다
- [x] 항목의 빈 칸은 기본값으로 채운다
- [x] 중국어는 간체·번체·통합 항목끼리 서로 대신한다
- [x] 중국어는 정확히 맞는 항목을 먼저 쓴다

실기 확인
- [ ] iOS 26+: Liquid Glass 카드, 링크 탭 → Safari, OK → 다음 단계(UMP·ATT)
- [ ] iOS 25 이하: 블러 카드 폴백
- [ ] Android: 링크 탭 → 브라우저, 뒤로가기·바깥 탭으로 닫히지 않음, OK → 다음 단계
- [ ] Android R8(minify) 빌드에서 창이 뜸

## 완료: AnalyticsService — Firebase Test Lab(Play 사전 출시 보고서) 기기 제외

사전 출시 보고서의 Test Lab 기기가 GA4 신규 사용자·Adjust 인스톨로 잡혀 리텐션을 흐린다.
`ITestLabDetector`로 판별해 동의 거부처럼 수집을 막고, 빌드 후처리가 Firebase 자동 수집 기본값을 끈다.

- [x] Test Lab 기기면 이벤트를 보내지 않고 SDK 수집을 끈다
- [x] Test Lab 기기면 동의를 묻지 않는다
- [x] Test Lab 기기면 flush 훅을 부르지 않는다
- [x] Test Lab 기기면 게임이 수집을 켜도 켜지지 않는다
- [x] Test Lab 기기가 아니면 평소대로 보낸다
- [x] Test Lab 제외가 켜져 있으면 동의를 기다리지 않아도 Firebase 수집을 기본으로 끈다

## 완료: ConsentService (약관 + UMP + ATT) — 0.12.0

상세 계획: `docs/superpowers/plans/2026-10-14-consent-service.md` (Task 0~19).
각 Task의 테스트를 이 목록에 옮겨 적고 `/go` → `/green` → `/refactor` → `/commit`으로 진행한다.

- [x] Task 1 [STRUCTURAL] IMainThreadDispatcher 추출
- [x] Task 2 [STRUCTURAL] ATT를 ConsentService로 이동
- [x] Task 3 타입·저장소
- [x] Task 4 분석 동의 판정
- [x] Task 5 약관 단계
- [x] Task 6 UMP 단계·선행 작업
- [x] Task 7 ATT 단계
- [x] Task 8 견고성
- [x] Task 9 설정·등록
- [x] Task 10 AdService 연동
- [x] Task 11 AnalyticsService 동의 게이트
- [x] Task 12 분석 SDK 선행 초기화
- [x] Task 13 Adjust DMA 번역
- [x] Task 14 기본 약관 창 UI
- [x] Task 15 UMP Android 브리지
- [x] Task 16 UMP iOS 브리지·팩토리
- [x] Task 17 UMP 의존성 XML
- [x] Task 18 빌드 후처리
- [x] Task 19 문서·버전

## 완료: iOS ATT 요청이 Inactive 구간에서 무시되는 문제를 고친다

App Review 2.1 리젝(iOS 27에서 ATT 요청을 찾을 수 없음). iOS 15+는 앱이 Active가 아닐 때의 요청을 팝업 없이
무시하는데, Unity 6.3 UIScene 트램펄린은 첫 씬을 Inactive 구간에서 로드한다(`sceneDidBecomeActive`보다 앞).
첫 씬 Awake의 `InitializeAsync`가 그 구간에서 요청을 보내 버린다. Active를 기다렸다 요청하고, 무시되면 재요청한다.

단계
- [x] 1. [STRUCTURAL] 호스트에 ios-support 1.0.1을 설치하고 바인딩 호출을 `IAttBinding` seam으로 뺀다 + 심볼 게이트 테스트 어셈블리
- [x] 2. [BEHAVIORAL] 네이티브 헬퍼(`FDI_Att_IsApplicationActive`/`FDI_Att_ResignActiveCount`) + `IAppActivity` seam
- [x] 3. [BEHAVIORAL] 요청 흐름을 Active 대기 → 안정화 → 요청 → 무시 판정·재요청으로 바꾼다 (아래 목록)
- [x] 4. [STRUCTURAL] README 6장·CLAUDE.md

AttTrackingAuthorization 테스트
- [x] 지원하지 않으면 묻지 않고 현재 상태로 즉시 답한다
- [x] 진행 중에 다시 부르면 현재 상태로 즉시 답한다
- [x] Inactive 동안에는 요청하지 않는다
- [x] Active가 되고 안정화 대기를 거친 뒤에 요청한다
- [x] 안정화 대기 중 다시 Inactive가 되면 요청하지 않고 Active를 다시 기다린다
- [x] 이미 확정된 상태면 Active를 기다리지 않고 완료한다
- [x] 확정 상태가 되면 즉시 완료하고 더 요청하지 않는다
- [x] 팝업 없이 NotDetermined가 유지되면 점증 간격으로 재요청한다
- [x] 재요청은 3회까지만 하고 그 뒤 무시되면 현재 상태로 완료한다
- [x] Inactive를 거쳐 Active로 돌아왔는데도 NotDetermined면 재요청한다
- [x] 팝업이 떠 있는(Inactive) 동안에는 무시로 판정하지 않는다
- [x] 전체 타임아웃이 지나면 현재 상태로 완료한다

## 완료: IAPService를 Unity IAP 직접 사용 헬퍼로 바꾼다 (0.11.0)

provider 추상화·Dummy·자체 카탈로그를 걷어내고 Unity IAP를 직접 호출한다. 활성화는 다른 서드파티처럼
`FOUNDATIONDI_UNITYIAP` 심볼로만. SDK와 맞닿은 번역 계층까지 Unity 인터페이스 대체로 단위 테스트한다.

스펙: `docs/superpowers/specs/2026-10-05-iapservice-unity-iap-direct-design.md`

단계
- [x] 1. [STRUCTURAL] IAP 코드·테스트를 심볼 게이트 어셈블리로 옮긴다
- [x] 2. [BEHAVIORAL] UnityIAPService를 TDD로 만든다 (아래 목록)
- [x] 3. [BEHAVIORAL] 등록을 UnityIAPService로 바꾸고 카탈로그를 IAP Catalog로 옮긴다
- [x] 4. [STRUCTURAL] 옛 provider 계층·Dummy·설정 SO를 지우고 UnityIAPService를 IAPService로 바꾼다
- [x] 5. [BEHAVIORAL] 상품 상수 생성기의 입력을 IAP Catalog로, 출력 위치를 기억·질문 방식으로 바꾼다
- [x] 6. [STRUCTURAL] 문서·호스트·버전 0.11.0

UnityIAPService 테스트
- [x] 카탈로그를 공용 ID와 플랫폼 스토어 ID로 조회한다
- [x] 구독 상품은 경고 후 카탈로그에서 뺀다
- [x] 구독을 끝낸 뒤 연결 → 상품 조회 → 구매 조회 순서로 초기화한다
- [x] 초기화하면 조회된 상품이 노출된다
- [x] 연결이 끊기면 초기화가 실패한다
- [x] 상품 조회가 실패하면 초기화가 실패한다
- [x] 구매 조회가 실패해도 초기화는 성공한다
- [x] 초기화 전 구매는 NotReady다
- [x] InitializeAsync는 재진입해도 한 번만 연결한다
- [x] 구매가 검증·지급·확정 순서로 진행된다
- [x] 지급이 실패하면 확정하지 않는다
- [x] 지급이 예외를 던져도 확정하지 않고 서비스가 살아있다
- [x] 영수증 검증에 실패하면 지급도 확정도 하지 않는다
- [x] 비소모성은 확정 후 소유로 기록되고 소모성은 아니다
- [x] 사용자 취소와 그 외 실패를 구분한다
- [x] 다른 상품의 실패는 대기 중인 구매를 끝내지 않는다
- [x] 이미 소유한 비소모성은 스토어를 거치지 않는다
- [x] 구매가 진행 중이면 두 번째 호출은 즉시 NotReady다
- [x] 카탈로그에 없는 상품 구매는 NotReady다
- [x] 트랜잭션 ID가 없는 주문은 건너뛴다
- [x] 보류된 구매는 지급하지 않고 Deferred를 반환한다
- [x] 미확정 구매는 초기화 때 지급되고 확정된다
- [x] 카탈로그에 없는 상품의 미확정 구매는 확정하지 않고 경고한다
- [x] 확정 주문의 비소모성이 소유로 기록되고 OwnedChanged가 발행된다
- [x] 조회 결과에 없는 비소모성 소유는 회수된다
- [x] 소유 상태가 그대로면 OwnedChanged를 발행하지 않는다
- [x] 소모성과 카탈로그에 없는 상품은 소유 목록에서 무시한다
- [x] 지급 중인 주문이 다음 조회에 또 와도 두 번 지급하지 않는다
- [x] 이번 세션에 확정한 주문이 조회에 미확정으로 와도 다시 지급하지 않고 소유로 센다
- [x] 복원은 콜백과 뒤따르는 조회가 모두 도착해야 끝난다
- [x] 복원은 스토어가 확인한 비소모성 개수를 보고한다
- [x] 복원은 미확정 구매를 지급하고 개수에 포함한다
- [x] 복원이 실패하면 Success가 거짓이다
- [x] 복원 뒤의 조회가 실패하면 Success가 거짓이다
- [x] 복원이 진행 중이면 두 번째 복원은 즉시 실패한다
- [x] 초기화 전 복원은 실패한다
- [x] Dispose하면 구독이 풀리고 이후 구매는 NotReady다
- [x] Dispose하면 대기 중인 구매·복원이 매달리지 않는다
- [x] Codeless 자동 초기화가 켜진 카탈로그면 에러를 남긴다
- [x] 스토어가 구매를 동기로 끝내도 결과를 돌려준다 (플레이 모드 확인 중 발견)
- [x] 확정이 실패하면 경고를 남긴다 (플레이 모드 확인 중 발견)

구현만 있고 단위 테스트가 없는 항목: 기본 생성자의 StoreController·카탈로그 로드(에디트 모드에서 StoreController를
만들 수 없다 — 플레이 모드 스모크로 확인), 상수 생성기의 폴더 선택 창. 복원은 에디터 FakeStore가 지원하지 않아 기기 확인이 필요하다.

---

## 완료: IAPService 소유 상태를 스토어 확정 목록으로 맞춘다

비소모성 소유를 PlayerPrefs 캐시만 보고 판단했고, 어댑터는 `FetchPurchases`의 `PendingOrders`만
읽고 `ConfirmedOrders`를 버렸다. 그래서 세 가지가 깨져 있었다.

- **재설치·기기 변경 후 소유가 사라진다.** 이미 확정된 구매는 `ConfirmedOrders`로만 온다.
- **복원 버튼이 아무것도 되살리지 못한다.** Unity IAP 5의 `RestoreTransactions`는 성공하면
  `FetchPurchases()`를 다시 부르고 결과는 `OnPurchasesFetched`로 온다(`PurchaseService.cs:643`).
  게다가 콜백이 조회 완료 전에 불려 `RestoreAsync`가 결과 도착 전에 끝났다.
- **환불이 반영되지 않는다.** 캐시를 끄는 경로가 없었다.

조회가 성공할 때마다 provider가 확정된 비소모성 목록을 `OwnedProductsFetched`로 보고하고,
정책 계층은 그 목록을 진실로 삼아 캐시를 맞춘다(없는 것은 회수). iOS는 `Transaction.currentEntitlements`
라 환불분이 빠지고, Google Play는 소비되지 않은 구매만 온다. 조회가 실패하면(오프라인) 이벤트가
없으므로 캐시가 그대로 답한다. 확정된 구매는 지급을 다시 거치지 않는다 — 이미 지급했고, 소유는
`IsOwned`/`OwnedChanged`로 전달된다.

- [x] 스토어가 확인한 비소모성 소유가 기록되고 OwnedChanged가 발행된다
- [x] 스토어 목록에 없는 비소모성 소유는 회수된다
- [x] 소유 상태가 그대로면 OwnedChanged를 발행하지 않는다
- [x] 소모성과 카탈로그에 없는 상품은 소유 목록에서 무시한다
- [x] 복원은 스토어가 확인한 비소모성 개수를 보고한다
- [x] Dummy는 초기화 때 확정된 비소모성 목록을 보고한다
- [x] Dummy 복원은 지급을 다시 거치지 않고 소유 목록을 보고한다

구현만 있고 단위 테스트가 없는 항목(스모크로 검증): Unity IAP 어댑터의 `ConfirmedOrders` 보고,
복원이 뒤따르는 조회까지 기다리기, 같은 세션에 이미 처리한 미확정 주문의 재발행 차단.

---

## 완료: iOS 수출 규정 관리 문서를 빌드 후처리로 신고한다

TestFlight에 올린 뒤 App Store Connect가 "수출 규정 관리 문서 누락"을 띄우면 그 빌드는
손으로 암호화 질문에 답하기 전까지 제출할 수 없다. 빌드마다 반복되는 수작업이고, 잊으면
배포가 멈춘다. `Info.plist`의 `ITSAppUsesNonExemptEncryption`이 있으면 그 질문 자체가
사라지므로 Xcode 후처리로 못 박는다 — 유니티 플레이어 설정에는 이 키를 넣을 자리가 없다.

값은 `false`다. HTTPS와 OS 기본 암호화만 쓰는 앱에 해당하는 신고이며, 패키지를 쓰는
대부분의 게임이 여기 속한다. 자체 암호화(세이브 파일 AES 등)를 넣은 프로젝트에는 이 신고가
거짓이 되므로 빠져나갈 구멍을 둔다 — `IosExportCompliance.Enabled = false`.

스위치를 스크립팅 심볼이나 설정 에셋이 아니라 **정적 프로퍼티**로 둔 이유는 빌드 스크립트가
제어 지점이기 때문이다. `BuildPipeline.BuildPlayer` 앞에 한 줄 대입하면 같은 도메인에서
후처리까지 이어진다. 심볼이면 껐다 켤 때마다 도메인 리로드를 기다려야 하고, 에셋이면
로드·수정·저장이 필요하다.

- [x] plist 키 이름은 애플이 요구하는 그대로다
- [x] 기본값은 신고를 주입하는 쪽이다
- [x] Enabled를 끄면 신고하지 않는다
- [x] 이미 신고된 plist는 덮지 않는다
- [x] 신고할 값은 면제 대상(false)이다

> 2026-10-05 UnityMCP 재연결 후 `IosExportComplianceTest` 5개 통과를 확인했다.

---

## 완료: iOS ATT 동의를 AdService 초기화 앞에서 받는다

iOS 14부터 IDFA 접근에는 ATT(App Tracking Transparency) 동의가 필요하다. 광고 SDK는
초기화 시점의 ATT 상태를 보고 타게팅 가능 여부를 결정하므로, 동의 요청은 provider 초기화
**앞에** 끝나 있어야 한다. 그래서 `AdService.InitializeAsync`가 `_provider.InitializeAsync`
직전에 한 번 요청한다.

바인딩은 `com.unity.ads.ios-support`(iOS 14 Advertising Support)의 `ATTrackingStatusBinding`
이다. 코어가 이 패키지를 참조할 수 없으므로(설치되지 않은 프로젝트가 깨진다) 다른 SDK와
같은 모양으로 나눈다 — 코어는 `ITrackingAuthorization` seam과 레지스트리만 갖고, 옵셔널
어셈블리 `FoundationDI.iOSSupport`가 `[RuntimeInitializeOnLoadMethod]`에서 자신을 등록한다.
심볼 `FOUNDATIONDI_IOSSUPPORT`는 `SdkDefineTable`에 한 줄 넣어 자동 관리에 얹는다.

`NSUserTrackingUsageDescription`은 유니티 플레이어 설정에 필드가 없어 Xcode 후처리로 넣는다.
문구가 없으면 iOS가 다이얼로그 자체를 띄우지 않고 앱 심사도 리젝된다.

- [x] 등록된 구현이 없으면 레지스트리는 지원하지 않는 구현을 돌려준다
- [x] 초기화는 provider보다 먼저 추적 권한을 요청한다
- [x] 이미 답을 받은 상태에서는 다시 묻지 않는다
- [x] 설정이 꺼져 있으면 요청하지 않는다
- [x] 권한 요청이 실패해도 광고 초기화는 계속된다
- [x] 후처리는 지정된 문구로 NSUserTrackingUsageDescription을 채운다

---

## 완료: 정리된 PoolData는 반환을 스스로 거부한다

`PoolManager.Release`의 `_disposed` 가드는 매니저를 거치는 경로만 막는다. `IPoolItem.Release`가
public이라 아이템 쪽에서 직접 부르면(예약해 둔 지연 반환 포함) 가드를 우회해 같은 NRE가 그대로
난다. 정리된 상태를 아는 것은 `PoolData` 자신이므로 여기서 거부하는 편이 맞다.

`_pool`은 `Clear()`에서만 null이 되고 `Clear()`는 `Dispose()`에서만 불리므로, `_pool == null`이
곧 "이 풀은 이미 정리됐다"는 뜻이다. `Get`은 가드하지 않는다 — 호출자가 `PoolManager.Get`뿐이고
거기에 이미 `_disposed` 가드가 있으며, 여기서 null을 돌려주면 `item.GO`에서 오히려 더 나쁜
자리에 NRE가 난다.

- [x] Clear된 PoolData에 들어온 Release는 예외 없이 무시된다

---

## 완료: Dispose된 PoolManager의 Release가 NRE를 낸다

`PoolManager.Get`에는 `if (_disposed) return null;` 가드가 있지만 `Release`에는 없다. 이 비대칭이
플레이 모드 종료 시 `NullReferenceException`으로 드러난다.

Reflex의 `DisposableCollection`은 `Stack`이라 resolve 순서의 역순(LIFO)으로 Dispose한다.
`UINavigator`가 먼저 resolve되고 `PoolManager`가 나중에 resolve되므로 **`PoolManager`가 먼저
Dispose된다** — `PoolData.Clear()`가 `_pool`을 null로 만든 뒤에 `UINavigator.Dispose()` →
`ClearContent()` → 게임 쪽 정리 → `PoolManager.Release(go)`가 들어온다. `PoolItem.DoRelease`의
`PD == null` 가드는 **PD 객체 자체는 살아 있어** 통과하고, `PoolData.Release`의 `_pool.Release`가
터진다.

EditMode에서는 재현되지 않는다 — `DestroyImmediate`가 즉시 돌아 아이템이 fake-null이 되고
`Release`의 `item == null`에서 조기 반환된다. PlayMode는 `Destroy`가 프레임 끝까지 지연되므로
Dispose 직후에도 아이템이 살아 있어 안쪽까지 들어간다. 그래서 PlayMode 테스트로 잡는다.

- [x] Dispose된 뒤에 들어온 Release는 예외 없이 무시된다

---

## 완료: AspectFillImage Fit 기준 위치

`AspectFillImage`의 Fit은 종횡비를 유지해 부모 안에 맞추므로 한 축에 여백이 남는데, `pivot`과
`anchoredPosition`이 중앙 고정이라 그 여백이 항상 양쪽에 균등하게 나뉘었다. 배경 이미지의 위쪽을
살리고 아래를 잘라내는 식의 배치를 할 수 없다.

9분할 기준 위치를 지정할 수 있게 한다. 앵커 구조(부모 스트레치)는 그대로 두고 `anchoredPosition`만
옮긴다 — Fit의 `sizeDelta`는 "부모보다 얼마나 작은가"라 음수이고 그 절댓값이 곧 여백이므로,
중앙(0.5)에서 벗어난 비율을 곱하면 이동량이 나온다. 꽉 찬 축은 `sizeDelta`가 0이라 자동으로
움직이지 않는다.

**Cover는 제외한다** — 여백이 아니라 넘침이라 몰아 줄 것이 없고, 중앙을 유지해야 잘림이 양쪽에
균등하게 일어난다. 기준 위치 타입은 유니티의 `TextAnchor`를 그대로 쓴다(`LayoutGroup.childAlignment`가
같은 개념으로 쓰는 public enum이라 자체 enum을 만들 이유가 없다). 기본값 `MiddleCenter`가 기존
동작과 동일해 이미 배치된 오브젝트는 영향을 받지 않는다.

- [x] Fit에서 세로 여백이 기준 위치의 반대쪽으로 몰린다
- [x] Fit에서 가로 여백이 기준 위치의 반대쪽으로 몰린다
- [x] Cover에서는 기준 위치를 무시하고 중앙에 둔다
- [x] 기준 위치의 기본값은 중앙이다

---

## 완료: 2D 사운드 같은 프레임 중복 재생 방지

`Sound.Play()`는 논루프 재생에서 이전 재생을 멈추지 않고 매번 새 소스를 받아 겹쳐 재생한다.
2D(`spatialBlend = 0`)는 거리 감쇠가 없어 볼륨이 항상 1.0이고 두 소스의 위치·패닝이 동일하므로,
같은 프레임에 같은 클립이 겹치면 **샘플 단위로 완전히 일치**해 진폭이 정확히 2배가 된다.
유니티 믹서는 float이라 그 단계에서는 안 깨지지만 출력 단계에서 [-1,1]로 클램프되며 왜곡된다.
UI 클릭음처럼 노멀라이즈된 클립이 특히 위험하다.

같은 프레임에 같은 클립이 이미 재생을 시작했다면 스킵한다. 판정은 **클립 단위로 전역**이다
(서로 다른 버튼이 같은 클릭음을 같은 프레임에 내는 것도 같은 문제라 `Sound` 인스턴스별로는
막을 수 없다). **루프는 제외한다** — 루프의 `Play()`는 이전 재생을 `Stop()`하고 교체하므로
겹치지 않고, 여기서 스킵하면 정지만 되고 새 재생이 막혀 소리가 사라진다.

`Time.frameCount`는 EditMode에서 테스트가 제어할 수 없어 `ISoundFrameClock` seam으로 감싼다.

- [x] 2D 사운드는 같은 프레임에 같은 클립을 두 번 재생하지 않는다
- [x] 프레임이 바뀌면 같은 클립을 다시 재생한다
- [x] 2D라도 클립이 다르면 같은 프레임에 함께 재생한다
- [x] 3D 사운드는 같은 프레임에 같은 클립을 겹쳐 재생한다
- [x] 서로 다른 Sound 인스턴스도 같은 클립이면 같은 프레임에 스킵된다
- [x] 루프 2D 사운드는 같은 프레임 재시작이 막히지 않는다

---

## 완료: SoundService 설정 단순화

Output 설정에 손으로 하는 단계가 많고(믹서 그룹의 Volume을 우클릭 → Expose to script →
노출 파라미터 이름을 그룹명과 정확히 일치시키기), 틀려도 컴파일 에러가 없고 볼륨만 조용히
안 먹는다. 기본 Output이 비면 믹서를 통째로 우회하는 함정도 같은 뿌리다.

유니티는 노출 파라미터를 다루는 공개 API를 주지 않지만, `UnityEditor.Audio`의 내부 타입으로
전 과정을 자동화할 수 있음을 확인했다(`AudioMixerController.AddExposedParameter` +
`AudioMixerGroupController.GetGUIDForVolume`). **파라미터 이름은 그룹명을 직접 써야 한다** —
`ResolveExposedParameterPath`는 `" (of BGM)"` 같은 값을 돌려줘 쓸 수 없다.

- [x] 믹서 내부 API 리플렉션 바인딩이 성립한다
- [x] 기본 믹서를 만들면 Master 아래에 BGM/SFX 그룹이 생긴다
- [x] 그룹 Volume을 노출하면 AudioMixer.GetFloat(그룹명)이 성공한다
- [x] 공백이 있는 그룹명은 공백을 제거한 이름으로 노출된다
- [x] 이미 올바르게 노출된 그룹은 다시 노출하지 않는다
- [x] 믹서가 없는 설정에는 기본 믹서와 기본 Output을 채워 준다
- [x] 믹서가 이미 지정된 설정에는 기본 믹서를 만들지 않는다

오클루전 11개 파라미터를 폴드아웃으로 접는 작업은 순수 UI 변경이라(EditorPrefs에 접힘 상태
저장) 검증할 로직이 없어 테스트 목록에 넣지 않는다. `SoundServiceSettings`는 건드리지 않아
기존 `.asset`이 그대로 유효하다.

---

## 완료: VContainer → Reflex 마이그레이션

설계: `docs/superpowers/specs/2026-09-08-vcontainer-to-reflex-design.md`
계획: `docs/superpowers/plans/2026-09-08-vcontainer-to-reflex.md`

- [x] IServiceResolver seam과 ReflexServiceResolver 어댑터가 Resolve/TryResolve/Inject/InjectGameObject를 위임한다
- [x] IServiceResolver가 루트·씬 컨테이너 양쪽에 자동 등록되고 씬 컨테이너의 것은 씬 스코프 바인딩을 본다
- [x] 등록 확장 11개가 Reflex ContainerBuilder를 받는다
- [x] WithParameter가 없으므로 RegisterPoolManager가 root를 팩토리로 넘긴다
- [x] internal 생성자를 가진 UINavigator를 RegisterFactory로 등록한다
- [x] IAPService의 선택 등록 폴백이 HasBinding + Resolve로 동작한다
- [x] SoundService의 ISoundService/ISoundEngine이 같은 인스턴스를 돌려준다
- [x] 씬 컴포넌트 4개가 [Inject] Construct(IServiceResolver) + TryResolve로 선택 주입받는다
- [x] InjectorService/InjectableBehaviour가 삭제되고 씬 주입은 ContainerScope가 담당한다
- [x] 호스트 루트/씬 인스톨러와 ReflexSettings로 Play 모드에서 UI가 표시된다
- [x] VContainer 의존이 코드·asmdef·manifest에서 사라진다

---

## 완료: Adjust 첫 세션에 글로벌 콜백 파라미터 싣기

Adjust는 첫 세션(=인스톨) 패키지를 `InitSdk` 시점에 만들어 보낸다. 그래서 그 뒤에 붙인
`AddGlobalCallbackParameter`는 첫 세션에 실리지 않는다 — A/B 그룹, 설치 버전, 유저 ID 같은
"유입 코호트" 파라미터가 정작 인스톨 레코드에만 빠진다. Adjust v5의 first session delay가 이걸
위한 기능이고, 지연을 걸었으면 누군가 `EndFirstSessionDelay()`로 풀어 줘야 한다.

문제는 그 "풀어 줄 시점"이 어댑터 혼자서는 알 수 없다는 것이다. 코어가 버퍼된 유저 상태를
flush하는 것은 `provider.InitializeAsync()`를 await한 **뒤**라, 어댑터 입장에서는 InitSdk 직후에
파라미터가 아직 오지 않았다는 사실만 안다. 프레임을 세어 짐작하는 대신(EditMode에서 검증도
안 된다) 코어가 "버퍼를 다 내보냈다"를 알려 주는 선택적 seam을 둔다.

- [x] 초기화 flush가 끝나면 훅을 구현한 provider에 알린다
- [x] 훅은 유저 상태와 버퍼된 이벤트가 모두 전달된 뒤에 온다
- [x] 훅을 구현하지 않은 provider가 섞여 있어도 팬아웃이 깨지지 않는다
- [x] 초기화에 실패한 provider에는 훅이 가지 않는다
- [x] 훅에서 예외가 나도 나머지 provider는 훅을 받는다
- [x] 초기화가 두 번 성공해도 훅은 한 번만 온다

Adjust 어댑터 쪽(설정 토글 → `IsFirstSessionDelayEnabled`, 훅 → `EndFirstSessionDelay`)은
`FOUNDATIONDI_ADJUST`로 게이트된 옵셔널 어셈블리라 EditMode에서 참조할 수 없다. 코어 seam만
테스트로 고정하고 어댑터는 실기 빌드로 확인한다.

---

## 완료: IL2CPP 빌드에서 옵셔널 어댑터 어셈블리 보존

코어가 어댑터를 참조할 수 없어(순환 참조) 어댑터는 참조 그래프상 섬이 되고, IL2CPP 링커가
닿지 않는 어셈블리를 통째로 걷어내면 `[RuntimeInitializeOnLoadMethod]` 등록 자체가 일어나지
않아 AdService·AnalyticsService·IAPService가 모두 조용히 Dummy provider로 떨어졌다.

**link.xml 파일을 패키지에 두는 것만으로는 안 된다.** 에디터가 사용자 link.xml을 수집하는 곳은
`AssemblyStripper.GetUserBlacklistFiles` 하나뿐이고 그 구현이
`Directory.GetFiles("Assets", "link.xml", SearchOption.AllDirectories)`라, UPM으로 설치된
패키지(`Library/PackageCache/`)의 link.xml은 영원히 읽히지 않는다. 그래서 위치와 무관하게
동작하는 `IUnityLinkerProcessor.GenerateAdditionalLinkXmlFile`로 생성해 넘긴다.

어댑터만 보존해서는 부족하다 — MAX/LevelPlay/Adjust는 네이티브가 `UnitySendMessage`로 이름을
찍어 관리 코드를 되부르므로 링커가 그 사용을 볼 수 없다. SDK 어셈블리도 함께 보존한다.

런타임 스트리핑은 EditMode에서 재현할 수 없다. 대신 재발할 실패 모드("어댑터를 추가하고 표에
넣는 것을 잊는다")를 asmdef와 대조해 잡는다.

- [x] 어댑터 어셈블리는 모두 보존표에 있다
- [x] 어댑터가 참조하는 SDK 어셈블리는 모두 보존표에 있다
- [x] 어댑터 폴더마다 AlwaysLinkAssembly가 있다
- [x] 생성된 link.xml은 표의 모든 어셈블리를 보존한다
- [x] 모든 항목에 ignoreIfMissing이 붙는다
- [x] 같은 어셈블리를 두 번 쓰지 않는다
- [x] 링커에 넘길 파일을 Assets 밖에 쓰고 절대경로를 돌려준다

실제 보존 여부는 실기 빌드의 `global-metadata.dat`에서 타입 이름을 grep해 확인한다
(각 서비스 README의 "IL2CPP 빌드에서의 어댑터 보존" 참고).

---

## 완료: UIScaleButton

호버하면 커지고 누르면 작아졌다가 떼면 다시 커지는 버튼. 커서가 벗어나면 원래 크기로 돌아온다.

핵심 제약 두 가지다.

1. **히트 영역이 변하면 안 된다.** uGUI의 레이캐스트 영역은 `Graphic`의 rect에 트랜스폼 스케일이
   곱해진 것이라, 버튼 자신을 축소하면 히트 영역도 줄어 경계에서 exit→확대→enter→축소 진동이 난다.
   그래서 스케일은 `_scaleTarget`(자식 `RectTransform`)에만 걸고 버튼 자신의 트랜스폼은 건드리지
   않는다. 레이캐스트를 받는 `Graphic`은 버튼 본체에 남는다.
2. **`SelectionState`를 쓰지 않는다.** uGUI의 우선순위는 `Pressed > Selected > Highlighted`라
   PC에서 클릭 후 마우스를 떼면 `Selected`가 되어 `Highlighted`로 돌아오지 않는다(`UISwapButton`이
   `_deselectOnClick`을 둔 이유). 대신 `OnPointerEnter/Exit/Down/Up`으로 `_pointerInside`/
   `_pointerDown`을 직접 추적해 "떼면 다시 커진다"가 PC·모바일 양쪽에서 그대로 나오게 한다.

보간은 `Awaitable`이 아니라 `Update` → `Tick(deltaTime)`이다. EditMode에서 프레임 펌프 없이
보간 전체를 검증하기 위해서다. `localScale`은 직렬화 프로퍼티라 에디터에서 값이 구워지지 않도록
쓰기는 `Application.isPlaying`일 때만 한다.

- [x] 포인터 상태(호버/누름/이탈)에 따라 목표 배율이 정해진다
- [x] 비활성이면 Disabled 배율을 쓰고 오버라이드가 없으면 기본 배율로 떨어진다
- [x] 지정한 시간 동안 커브로 보간하고 끝나면 정확히 목표 배율이 된다
- [x] 보간 도중 목표가 바뀌면 현재 배율에서 이어서 보간한다
- [x] 스케일은 지정한 자식에만 걸리고 버튼 자신의 크기는 변하지 않는다
- [x] 스케일 타깃이 없어도 예외 없이 동작한다

런타임 배선(`Update`/`OnEnable`/`OnDisable`/`DoStateTransition`)은 `Application.isPlaying` 가드가
걸려 있어 EditMode에서 돌지 않는다 — 플레이 확인으로 대신한다.

---

## 완료: UINavigator 전환 중 입력 차단

Show/Hide 전환이 진행되는 동안 UI 입력이 열려 있어 버튼 연타가 그대로 큐에 쌓인다.
`RefreshInputBlocking()`은 팝업 모달 계층만 모델링하고 큐의 busy 상태를 보지 않는다.
루트 캔버스의 `GraphicRaycaster`를 큐 busy 동안 끄는 것으로 막는다 — 레이캐스트 자체가
사라지므로 `CanvasGroup.interactable`이 못 막는 커스텀 `IPointerClickHandler`까지 차단된다.
캔버스 단위라 레이어별 예외(AboveOverlay만 살리기)는 불가능하고, 중첩 캔버스를 가진 View
프리팹과 게임패드 `OnSubmit` 경로는 막지 못한다 — README "표시 흐름과 OperationQueue" 참고.

- [x] 전환 요청 즉시 입력이 차단되고 큐가 비면 복원된다
- [x] 큐에 전환이 연달아 쌓여도 모두 끝날 때까지 차단이 유지된다

---

## 완료: UINavigator 씬 수명 전환

UIService를 씬 LifetimeScope가 소유하는 UINavigator로 바꿨다. 캔버스가 활성 씬에
귀속되고, 정리 경로가 Dispose 하나로 줄었다.

세부: `docs/superpowers/specs/2026-08-30-ui-navigator-scene-lifetime-design.md`
계획: `docs/superpowers/plans/2026-08-30-ui-navigator-scene-lifetime.md`

- [x] 캔버스는 상주씬이 아니라 활성씬에 속한다
- [x] 활성씬이 바뀌어도 표시중인 UI를 스스로 리셋하지 않는다
- [x] Dispose 이후 Hide요청이 캔버스를 되살리지 않는다
- [x] Dispose하면 캔버스GO가 파괴된다
- [x] Dispose하면 활성presenter가 OnAfterHide까지 teardown된다
- [x] 캔버스가 먼저 파괴된 뒤 Dispose해도 예외가 없다

---

## 완료: UIButton / UISwapButton

uGUI Button을 상속한 피드백 버튼(사운드+햅틱)과, 상태별로 여러 Image/Text를 스왑하는 버튼.
스왑 세트는 Selectable을 모르는 순수 타입이라 EditMode에서 단독으로 테스트된다.

세부: `docs/superpowers/specs/2026-08-30-ui-button-design.md`
계획: `docs/superpowers/plans/2026-08-30-ui-button.md`

- [x] 상태가 필드를 오버라이드하면 그 상태의 값을 쓴다
- [x] 상태가 오버라이드하지 않으면 Normal 값으로 떨어진다
- [x] Normal도 오버라이드하지 않으면 그 필드를 건드리지 않는다
- [x] Selected를 지정하지 않으면 Normal로 떨어진다
- [x] 색만 오버라이드하면 스프라이트는 원본 그대로다
- [x] 타깃이 null이면 예외 없이 아무 일도 하지 않는다
- [x] Visible 오버라이드는 타깃의 enabled를 바꾼다
- [x] TMP 타깃의 문자열이 바뀐다
- [x] 레거시 Text 타깃의 문자열이 바뀐다
- [x] 색은 타깃 종류와 무관하게 Graphic.color에 들어간다
- [x] TMP 머티리얼은 fontSharedMaterial에 들어간다
- [x] 레거시 Text 머티리얼은 material에 들어간다
- [x] 텍스트 세트도 Selected 미지정이면 Normal로 떨어진다
- [x] 텍스트 타깃이 null이면 예외 없이 아무 일도 하지 않는다
- [x] 서비스가 하나도 등록되지 않아도 클릭이 예외를 내지 않는다
- [x] 햅틱서비스가 등록되지 않아도 주입이 예외를 내지 않는다
- [x] 사운드서비스가 등록되면 클릭시 지정한 SFX로 사운드를 만든다
- [x] SFX를 지정하지 않으면 사운드를 만들지 않는다
- [x] 햅틱을 켜면 클릭시 지정한 강도로 Impact를 부른다
- [x] 햅틱을 끄면 클릭해도 Impact를 부르지 않는다
- [x] SFX가 지정됐는데 사운드서비스가 없으면 한 번만 경고한다
- [x] ApplyState에 각 상태를 넣으면 세트가 그 상태로 적용된다
- [x] interactable을 끄면 Disabled 세트가 적용된다
- [x] interactable을 다시 켜면 Normal 세트가 적용된다
- [x] 세트가 비어도 상태 전이가 예외를 내지 않는다
- [x] 텍스트 세트도 함께 적용된다

EditMode 범위 밖: Pressed/Highlighted/Selected 매핑은 EventSystem 포인터 시뮬레이션이
필요하다. Disabled 경로로 switch 배선은 확인되고, 나머지는 플레이 모드 확인으로 대신한다.

---

## 완료: InjectorService/PoolManager 주입 실패 격리

`UIButton` 설계 중 발견한 기존 결함이다. `[Inject]` 필드를 든 컴포넌트가 미등록 서비스를
요구하면 `PoolManager.cs:154`(`InjectGameObject`)와 `InjectorService.Start()` 둘 다
`try/catch`가 없어 피해가 번진다. 전자는 풀 생성 중 예외로 인스턴스가 씬에 고아로 남고,
후자는 VContainer가 `EntryPointExceptionHandler` 미등록 시 그대로 rethrow하므로
나머지 pending 컴포넌트가 영영 주입을 못 받는다.

세부: `docs/superpowers/specs/2026-08-30-ui-button-design.md` "결정 사항과 근거 > 5"

- [x] 주입이 실패한 컴포넌트가 있어도 나머지 pending이 모두 주입된다
- [x] 즉시 주입이 실패해도 예외가 호출자에게 전파되지 않는다
- [x] 풀 생성 중 주입이 실패해도 인스턴스가 씬에 고아로 남지 않는다

격리는 예외를 삼키는 게 아니라 치명적이지 않게 만든다 — `Debug.LogException`으로 콘솔에는
그대로 남는다. 저장소에 이미 있는 `OperationQueue.ProcessLoop`와 같은 패턴이다.

## 완료: SoundService 기본 Output

`UIButton` 설계 중 확인한 구조적 빈틈이다. SoundService에는 "기본 Output" 개념이 전혀 없다 —
`SoundServiceSettings`에도 `SoundData`에도 없다. 그래서 Output을 비워 두면
`Sound.SetOutput`이 `null`을 넘기고 `SoundSource.cs:308`이 `outputAudioMixerGroup = null`로
세팅해 **믹서를 통째로 우회한다**. 결과적으로 유저가 효과음 볼륨을 0으로 내려도 소리가 그대로 난다.

`SoundServiceSettings`에 `DefaultOutput`을 두고, Output이 비면 SoundService가 그걸로 해석하게 한다.
`Sound`/`Music`/`Playlist`/`DynamicMusic` 전부가 대상이라 별도 스펙·계획이 필요하다.

- [x] Output을 지정하지 않으면 설정의 기본 Output으로 해석된다
- [x] 기본 Output도 지정되지 않으면 이전처럼 믹서를 우회한다
- [x] 명시한 Output이 기본 Output보다 우선한다

해석 정책은 `SoundService.ResolveOutput`(internal) 순수 메서드로 분리해 AudioMixer 에셋 없이
EditMode에서 검증한다. 실제 `AudioMixerGroup` 조회가 붙는 경로는 실기 확인 대상이다.

## 대기: UISwapButton 복원 기준값

스왑 세트가 복원 기준을 갖고 있지 않아 생기는 문제 두 가지를 함께 푼다. 뿌리가 같다 —
직렬화 필드(`Image.sprite`/`color`/`enabled`)를 되돌릴 기준 없이 직접 쓴다.

1. `Normal`이 오버라이드하지 않는 필드를 다른 상태가 오버라이드하면, 그 상태를 벗어나도
   원래 값으로 돌아오지 않는다. 지금은 인스펙터 경고로만 막고 있다.
2. `Selectable`이 `[ExecuteAlways]`라 에디터에서도 `OnValidate` → `DoStateTransition`이 돌고
   (`Selectable.cs:578-586`), 우리 스왑은 uGUI의 `overrideSprite`/`CanvasRenderer`와 달리
   직렬화 필드를 직접 쓴다. 인스펙터에서 `interactable`을 껐다 켜면 Disabled 값이 프리팹에 구워진다.

- [x] Normal이 오버라이드하지 않는 필드도 상태를 벗어나면 원래 값으로 돌아온다
- [x] 아무 상태도 오버라이드하지 않는 필드는 계속 건드리지 않는다
- [x] 기준값은 한 번만 캡처되어 재사용시에도 첫 값을 유지한다
- [ ] 에디터에서 상태를 미리 보아도 프리팹에 값이 구워지지 않는다

**1번(복원)은 해결됐다.** 첫 `Apply` 시점의 타깃 값을 `[NonSerialized]` 기준값으로 캡처하고
해석을 4단으로 바꿨다. 인스펙터의 "복원되지 않음" 경고는 하자가 사라졌으므로 함께 제거했다.

**2번(에디터 값 굽기)은 남는다.** 싼 답이 없다 — `ApplyState`를 플레이 모드로 제한하면 EditMode
테스트가 깨지고, 근본 해법은 필드마다 다르다: `Sprite`는 `Image.overrideSprite`(`[NonSerialized]`),
`Color`는 `canvasRenderer.SetColor()`로 옮길 수 있지만 `Visible`(`Graphic.enabled`)과
`TMP_Text.text`/`fontSharedMaterial`에는 대응하는 비직렬화 채널이 없다. `Visible`의 의미까지
바꾸는 결정이 필요해 별도 스펙 대상이다.

---

## 완료: AnalyticsService — Adjust 어댑터

Firebase 어댑터와 같은 모양으로 Adjust(MMP) 어댑터를 붙인다. Adjust는 이벤트 "이름"이 아니라
대시보드 발급 토큰을 요구하므로(README 2.3), 이름→토큰 매핑표는 **어댑터 자기 설정**이 든다.
그래서 코어에 "어댑터 고유 설정"을 실어 나르는 seam 하나가 먼저 필요하다.

- [x] provider 설정 목록에서 요청한 타입을 찾아 준다
- [x] provider 설정 목록에 없는 타입을 요청하면 null을 준다
- [x] 기본 생성한 컨텍스트에 설정을 요청해도 예외가 나지 않는다
- [x] 팩토리가 provider 설정을 creator에게 그대로 넘긴다
- [x] 설정에 담긴 provider 설정 목록이 등록 경로를 타고 creator까지 간다
- [x] 관리 대상 표가 Adjust를 AdjustSdk.Scripts 어셈블리로 판정한다

이후는 `FoundationDI.Adjust` 어셈블리(FOUNDATIONDI_ADJUST 게이트) 안이라 EditMode에서
테스트할 수 없다 — Firebase 어댑터와 같은 이유다. 컴파일과 실기 검증으로 대신한다.

---

## 완료: TutorialManager — 조건 기반 튜토리얼 진행 엔진

게임 조건(레벨 시작, 아이템 등장 등)에 따라 발동하는 튜토리얼 시퀀스를 `ITutorialManager` 하나로
진행·영속화한다. 진행 규칙은 순수 C#(EditMode 테스트 가능), 씬 오써링은 얇은 MonoBehaviour 어댑터.
시퀀스는 순차 리스트가 아니라 조건부 후보 집합이고, 진행도는 인덱스가 아니라 시퀀스 ID로 저장한다.

세부: `docs/superpowers/specs/2026-08-24-tutorial-manager-design.md`
계획: `docs/superpowers/plans/2026-08-24-tutorial-manager.md`

- [x] 타깃참조가 비어있으면 IsEmpty가 참이다
- [x] 키만 채우면 HasKey가 참이고 비어있지 않다
- [x] 공백문자열 키는 키가 없는 것으로 본다
- [x] 직접참조를 채우면 비어있지 않고 키는 없다
- [x] 직접참조가 파괴되면 다시 비어있는 것으로 본다
- [x] 직접참조가 키보다 우선한다
- [x] 저장한적 없는 시퀀스는 NotStarted다
- [x] 상태를 저장하면 새 인스턴스에서도 읽힌다
- [x] 시퀀스마다 상태가 독립적이다
- [x] 스텝인덱스를 저장하면 새 인스턴스에서도 읽힌다
- [x] AllSkipped는 기본이 거짓이고 저장하면 유지된다
- [x] Clear는 상태와 스텝인덱스와 AllSkipped를 모두 지운다
- [x] 저장키가 다르면 진행도가 섞이지 않는다
- [x] 가짜트리거는 Arm되기 전에 발동해도 아무일이 없다
- [x] 가짜트리거는 Arm 후 Fire하면 콜백을 부른다
- [x] 가짜트리거는 Disarm되면 Fire해도 콜백을 부르지 않는다
- [x] 가짜시계는 대기를 즉시 끝낸다
- [x] 가짜모듈은 Show와 Hide 횟수를 센다
- [x] 가짜레지스트리는 등록된 타깃을 즉시 돌려준다
- [x] 타깃핸들은 대상이 바뀌면 Changed를 쏜다
- [x] 타깃핸들은 같은 대상으로 다시 설정하면 Changed를 쏘지 않는다
- [x] 타깃핸들은 대상이 파괴되면 Current가 null이다
- [x] 타깃핸들은 Dispose 후 Changed를 쏘지 않는다
- [x] 스텝은 트리거가 없으면 Auto로 채운다
- [x] 스텝은 음수 지연을 0으로 보정한다
- [x] 스텝은 null 모듈을 걸러낸다
- [x] 시퀀스는 스텝이 없으면 빈 목록을 갖는다
- [x] 시퀀스는 null 스텝을 걸러낸다
- [x] 시퀀스는 음수 타임아웃을 0으로 보정한다
- [x] 트리거어웨이터는 발동하면 완료된다
- [x] 트리거어웨이터는 취소되면 Disarm하고 취소예외를 던진다
- [x] 트리거어웨이터는 두번 발동해도 한번만 완료된다
- [x] 시작트리거가 발동해야 시퀀스가 시작된다
- [x] 스텝이 시작트리거-모듈Show-종료트리거-모듈Hide 순서로 진행된다
- [x] 여러 스텝이 순서대로 진행된다
- [x] 시퀀스가 완료되면 Completed로 기록되고 이벤트가 발행된다
- [x] 완료된 시퀀스는 등록해도 트리거를 arm하지 않는다
- [x] AllSkipped면 어떤 시퀀스도 arm하지 않는다
- [x] 중복 시퀀스ID는 무시된다
- [x] Unregister하면 트리거가 Disarm된다
- [x] Dispose하면 대기중인 트리거가 모두 Disarm된다
- [x] Auto트리거는 Arm 즉시 발동한다
- [x] Manual트리거는 같은 ID로 Fire해야 발동한다
- [x] Manual트리거는 Disarm되면 발동하지 않는다
- [x] Message트리거는 Match를 통과한 메시지에만 발동한다
- [x] Message트리거는 Match를 오버라이드하지 않으면 모든 메시지에 발동한다
- [x] Message트리거는 Disarm하면 구독이 해제된다
- [x] Message트리거는 한번 발동한 뒤 다시 발동하지 않는다
- [x] ButtonClick트리거는 타깃 버튼을 누르면 발동한다
- [x] ButtonClick트리거는 Disarm하면 리스너가 제거된다
- [x] ButtonClick트리거는 타깃이 없으면 발동하지 않고 예외도 없다
- [x] 직접참조는 등록없이 해석된다
- [x] 등록되지 않은 키는 해석되지 않는다
- [x] 등록한 키가 해석된다
- [x] 같은 키를 두번 등록하면 마지막 등록이 이긴다
- [x] 마지막 등록을 해제하면 이전 등록으로 돌아간다
- [x] 이미 등록된 타깃은 즉시 해석된다
- [x] 나중에 등록되는 타깃을 기다린다
- [x] 해석된 핸들은 타깃이 해제되면 null이 된다
- [x] 해석된 핸들은 타깃이 다시 등록되면 복귀한다
- [x] 핸들을 Dispose하면 등록해도 영향받지 않는다
- [x] 타임아웃이 지나면 null을 돌려준다
- [x] 빈 참조는 null 대상의 핸들을 즉시 돌려준다
- [x] 실행중 다른 시퀀스가 발동하면 대기열에 들어간다
- [x] 대기열은 Order 오름차순으로 실행된다
- [x] 기본 재개모드는 시퀀스 처음부터 시작한다
- [x] ResumeFromStep이면 저장된 스텝부터 시작한다
- [x] Running 상태여도 시작트리거를 기다린다
- [x] 스텝 지연이 시계를 통해 대기된다
- [x] 모듈이 예외를 던져도 다음 모듈과 스텝이 진행된다
- [x] 타깃을 못찾으면 시퀀스가 중단되고 NotStarted로 되돌아간다
- [x] Skip은 현재 시퀀스만 완료처리한다
- [x] SkipAll은 AllSkipped를 세우고 모든 트리거를 Disarm한다
- [x] Dispose하면 진행중인 시퀀스가 취소되고 완료로 기록되지 않는다
- [x] 등록하면 ITutorialManager를 해결할 수 있다
- [x] 등록하면 타깃 레지스트리도 함께 해결된다
- [x] ITutorialManager는 싱글톤이다
- [x] 저장소를 직접 주입하면 그것이 쓰인다
- [x] 타깃이 null이면 실패한다
- [x] RectTransform은 코너로 rect를 만든다
- [x] 렌더러가 없는 일반 Transform은 점 rect를 만든다
- [x] 렌더러가 있으면 바운즈로 rect를 만든다
- [x] 카메라가 없으면 일반 Transform은 실패한다
- [x] 시퀀스ID를 비우면 게임오브젝트 이름을 쓴다
- [x] 스텝ID를 비우면 게임오브젝트 이름을 쓴다
- [x] 자식 스텝을 계층 순서대로 모은다
- [x] 손자 스텝은 모으지 않는다
- [x] 스텝을 안 붙이면 빈 시퀀스가 만들어진다
- [x] 기본 트리거는 Auto다
- [x] (PlayMode) 씬에 배치한 시퀀스가 주입받아 스스로 등록되고 완료된다
- [x] (PlayMode) 완료된 시퀀스는 앱을 다시 켜도 시작하지 않는다

---

## 완료: IAPService — 모바일 인앱 구매 서비스

게임 코드가 `IIAPService` 하나로 Google Play / App Store의 소모성·비소모성 상품을 구매·복원한다.
Unity IAP 5.4.2는 `FOUNDATIONDI_UNITYIAP` 심볼이 걸린 옵셔널 어셈블리에 격리하고, 코어는 Dummy provider로 완전히 동작한다.

세부: `docs/superpowers/specs/2026-08-23-iapservice-design.md`
계획: `docs/superpowers/plans/2026-08-23-iap-service.md`

- [x] IAPProductId가 플랫폼 오버라이드를 고르고 비면 공용 ID로 폴백한다
- [x] 구매결과의 IsSuccess가 성공 결과에서만 참이다
- [x] 초기화하면 provider 상품이 노출된다
- [x] 초기화 전 구매는 NotReady다
- [x] InitializeAsync는 재진입해도 provider를 한 번만 초기화한다
- [x] 구매가 검증·지급·확정 순서로 진행된다
- [x] 지급이 실패하면 확정하지 않는다
- [x] 지급이 예외를 던져도 확정하지 않고 서비스가 살아있다
- [x] 영수증 검증에 실패하면 지급도 확정도 하지 않는다
- [x] 비소모성은 확정 후 소유로 기록되고 소모성은 아니다
- [x] 사용자 취소와 그 외 실패를 구분한다
- [x] 이미 소유한 비소모성은 스토어를 거치지 않는다
- [x] 구매가 진행 중이면 두 번째 호출은 즉시 NotReady다
- [x] provider가 구매 시작을 거부하면 Failed다
- [x] 카탈로그에 없는 상품 구매는 NotReady다
- [x] 미확정 구매는 초기화 때 지급되고 확정된다
- [x] 복원은 비소모성 소유를 되살리고 개수를 보고한다
- [x] 복원이 실패하면 Success가 거짓이다
- [x] 보류된 구매는 지급하지 않고 Deferred를 반환한다
- [x] Dispose하면 provider가 해제되고 이후 구매는 NotReady다
- [x] 저장한 소유 상태가 다시 읽힌다
- [x] IAPProviderFactory가 강제 더미·미가용 심볼·미등록 creator를 처리한다
- [x] RegisterIAPService로 IIAPService가 싱글턴 등록된다

구현만 있고 단위 테스트가 없는 항목(스모크로 검증): Unity IAP 어댑터. 상수 생성기는 순수 함수만 단위 테스트.

---

## 완료: AnalyticsService — 다중 분석/MMP 팬아웃 서비스

Firebase Analytics를 기본으로 하되 MMP(AppsFlyer/Adjust/Singular/Airbridge)를 추가해도
게임 코드는 `IAnalyticsService` API를 한 번만 호출하면 등록된 모든 provider로 브로드캐스트된다.

세부: `docs/superpowers/specs/2026-08-23-analyticsservice-design.md`
계획: `docs/superpowers/plans/2026-08-23-analytics-service.md`

- [x] 컬렉션 초기화가 파라미터의 순서와 타입을 보존한다
- [x] 이벤트를 발행하면 모든 provider가 각각 한 번씩 받는다
- [x] 한 provider가 예외를 던져도 나머지 provider는 호출된다
- [x] 초기화 전 이벤트는 버퍼링됐다가 초기화 후 순서대로 전달된다
- [x] 초기화 전 SetUserProperty는 같은 키의 마지막 값만 전달된다
- [x] 초기화 시 유저 상태가 버퍼된 이벤트보다 먼저 전달된다
- [x] provider 하나가 초기화에 실패해도 초기화는 성공하고 실패한 provider에는 전달되지 않는다
- [x] 모든 provider가 초기화에 실패하면 false를 반환하고 버퍼는 유지된다
- [x] InitializeAsync는 재진입해도 초기화를 두 번 시작하지 않는다
- [x] CollectionEnabled가 false면 어떤 provider에도 전달되지 않는다
- [x] CollectionEnabled를 바꾸면 모든 provider에 전파되고 같은 값 재설정은 전파되지 않는다
- [x] Dispose하면 모든 provider가 Dispose되고 이후 호출은 무시된다
- [x] AnalyticsProviderFactory는 creator가 없는 provider만 건너뛰고 나머지를 생성한다
- [x] RegisterAnalyticsService로 IAnalyticsService가 싱글턴 등록된다

구현만 있고 단위 테스트가 없는 항목(스모크로 검증): Debug provider, Firebase 어댑터.

---

## 완료: MessageService — MessagePipe 의존성 제거

MessagePipe 래퍼를 폐기하고 `Dictionary<Type, Delegate>` 기반 자체 구현으로 교체한다.
`IMessageService : IDisposable` (동기 `Publish` / `IDisposable` 반환 `Subscribe`)만 남기고,
비동기 API와 `where T : struct` 제약은 제거한다. 메인 스레드 전제.

- [x] 구독한 핸들러가 발행된 메시지를 받고 다른 타입은 받지 않는다
- [x] 같은 타입에 여러 핸들러를 구독하면 모두 호출된다
- [x] 구독을 Dispose하면 더 이상 수신하지 않고 중복 Dispose도 안전하다
- [x] 발행 중 구독/해제가 일어나도 현재 발행은 스냅샷으로 완주한다
- [x] 핸들러가 예외를 던져도 나머지 핸들러가 호출된다
- [x] 서비스를 Dispose하면 모든 구독이 해제되고 이후 사용은 거부된다
- [x] null 핸들러 구독은 거부된다
- [x] RegisterMessageService로 IMessageService가 싱글턴 등록된다

---

## 완료: ADService — 광고 네트워크 중립 서비스

세부: `docs/superpowers/specs/2026-08-20-adservice-design.md`

- [x] 재시도 정책이 지수 백오프와 상한을 계산한다
- [x] 로드 실패 시 지수 백오프로 재시도하고 한도를 넘으면 중단한다
- [x] ShowAsync가 광고제거·중복호출·미준비를 구분해 즉시 반환한다
- [x] 보상을 래치하고 닫힘에서 유예 프레임 후 확정한다
- [x] 닫힘이 보상보다 먼저 와도 보상을 잃지 않는다
- [x] 광고가 닫히거나 표시에 실패하면 다음 광고를 자동 로드한다
- [x] 배너가 숨김/파괴/재부착과 높이 중계를 처리한다
- [x] 광고제거 상태가 전면·배너를 차단하고 보상은 통과시키며 영속화된다
- [x] AdService가 어댑터와 provider 전역 임프레션을 하나의 Paid로 합류시킨다
- [x] UnityAdDispatcher가 메인스레드 마샬링·지연·프레임 대기를 제공한다
- [x] Dummy provider가 지연·실패·보상·임프레션을 시뮬레이션한다
- [x] 설정과 스크립팅 심볼로 provider를 고르고 없으면 Dummy로 폴백한다

**후속 예정**: AdMob 어댑터 (spec의 3사 매핑표 참조). AppLovin MAX·LevelPlay 어댑터는 구현
완료 — 다만 두 SDK 모두 이 리포지토리에 미설치라 어댑터 어셈블리가 컴파일된 적이 없다.
컴파일·실기 검증과 테스트 어셈블리 추가는 SDK 설치 시점의 과제로 남아 있다.

---

## 완료: SoundService 리뉴얼 — 태그 기반 오디오 시스템

`SoundCatalogSO` 기반 SFX/BGM 서비스를 폐기하고, 태그 기반 오디오 시스템으로 전면 재작성했다.

- [x] SoundData/컬렉션이 태그 하나에 여러 클립을 묶고 인덱스/무작위로 클립을 고른다
- [x] SoundServiceSettings가 데이터 컬렉션과 오클루전 파라미터를 DI로 공급한다
- [x] SoundService가 AudioSource를 풀링하고 Dispose 시 정리한다
- [x] Sound/Music/Playlist/DynamicMusic 빌더가 체이닝으로 재생을 구성한다
- [x] 페이드 인/아웃, 루프 사이클·트랙 전환 콜백, 일시정지/재개가 동작한다
- [x] id로 참조 없이 Pause/Stop/Resume과 일괄 제어가 가능하다
- [x] AudioMixer Output 볼륨이 ISoundVolumeStorage로 영속화·복원된다
- [x] 레이캐스트 기반 3D 오클루전이 로우패스와 볼륨에 반영된다
- [x] Audio Creator/Collection/Output Manager/Settings 에디터 창이 데이터를 편집한다
- [x] 태그 목록에서 SFX/Track/Output 유사 enum 코드를 생성하고 asmref로 런타임 어셈블리에 합류시킨다
- [x] MusicZone/SoundButton/OutputVolumeSlider/VolumeSlider 씬 컴포넌트를 제공한다

---

## 완료: UIManager Screen Space - Camera + Sorting Layer 정렬

세부: `docs/superpowers/plans/2026-07-27-uimanager-screenspace-camera-sorting.md`

- [x] UIManagerSettings는 SortingLayerName/SortingOrder/PlaneDistance를 설정값으로 반환한다
- [x] UIRoot는 카메라가 있으면 Canvas를 ScreenSpaceCamera와 지정 정렬/거리로 구성한다
- [x] UIRoot는 카메라가 없으면 Canvas를 ScreenSpaceOverlay로 폴백한다
- [x] UIRoot의 Canvas GO는 생성 시점 active 씬에 소속된다(DontDestroyOnLoad 아님)
- [x] active 씬이 바뀌면 활성 presenter가 teardown되고 풀 View가 파괴된다
- [x] 씬 전환 후 Page 재요청 시 새 씬에서 정상적으로 Show까지 도달한다

## 완료: docs/TODO.md 기능 추가 요청 (1~5) — 0.13.0

### 1. `IPoolManager.Prewarm`
- [x] 처음 보는 키를 Prewarm하면 프리팹을 한 번 로드하고 비활성 인스턴스를 count개 풀 루트 아래에 만든다
- [x] Prewarm한 뒤 Get은 새로 만들지 않고 대기 인스턴스를 꺼낸다
- [x] 대기 인스턴스가 이미 count 이상이면 Prewarm은 아무것도 만들지 않는다
- [x] count가 0 이하면 Prewarm은 아무 일도 하지 않는다
- [x] 빈 키로 Prewarm하면 에러를 남긴다
- [x] Dispose 뒤 Prewarm은 아무 일도 하지 않는다
- [x] Prewarm으로 만든 인스턴스도 한 번 주입하고 OnGetItem 없이 OnCreateItem → OnReleaseItem 순서로 콜백을 받는다

### 2. `RegisterResourceService`
- [x] Resources 백엔드로 등록하면 IResourceService는 ResourceService, IResourceProvider는 ResourcesProvider로 해석된다
- [x] Addressables 백엔드로 등록하면 IResourceProvider는 AddressablesProvider로 해석된다
- [x] 두 번 해석하면 같은 인스턴스를 돌려준다

### 3. 배너 높이를 실제로 그려진 배너 뷰 기준으로
- [x] 더미 배너는 표시하면 실제로 그려진 높이를 보고한다
- [x] ShowBanner는 캔버스 스케일이 반영된 실제 화면 높이를 돌려준다
- [x] 뷰 높이를 잴 수 있으면 요청 크기 대신 잰 높이를 알린다
- [x] 뷰 높이를 잴 수 없는 플랫폼이면 요청 크기를 화면 밀도로 환산해 즉시 알린다
- [x] 레이아웃 전이라 아직 잴 수 없으면 다시 재고, 끝내 못 재면 요청 크기로 떨어진다
- [x] 다시 표시할 때는 높이가 같아도 알린다
- [x] 숨기거나 해제하면 대기 중인 재측정을 취소한다

### 4. 플레이 모드를 끝내도 Dummy 광고 캔버스가 남지 않게
- [x] 플레이 모드에서 만든 루트는 DontSave 없이 DontDestroyOnLoad 씬에 둔다 (PlayMode)
- [x] 에디트 모드에서 만든 루트는 HideAndDontSave로 둔다

### 5. 영수증 검증기가 Unity IAP 5의 `GooglePlayTangle`을 찾게
- [x] 네임스페이스 안의 GooglePlayTangle만 있어도 찾는다
- [x] 전역 GooglePlayTangle만 있어도 찾는다(예전 IAP 호환)
- [x] 둘 다 있으면 네임스페이스 안의 것을 먼저 쓴다
- [x] 둘 다 없으면 null
- [x] 링커 보존 XML은 존재하는 Tangle 타입만 그 어셈블리에 preserve="all"로 넣는다
- [x] Tangle 타입이 없으면 빈 linker를 만든다

## 완료: LocalNotificationService · ReviewService (BlockAway 참고) — 0.14.0

범위(사용자 결정 2026-10-26): 알림은 **엔진만**(일정은 게임이 `ILocalNotificationPlanner`로 공급),
리뷰는 **OS 창구만**(언제 부를지는 게임이 정함), Play In-App Review 의존성 XML은 설정 토글로 생성·삭제.

### LocalNotificationService
- [x] Reschedule는 예약을 지운 뒤 모든 planner의 알림을 예약한다
- [x] 권한이 없으면 지우기만 한다
- [x] 꺼져 있으면 지우기만 한다
- [x] 지난 시각의 알림은 예약하지 않는다
- [x] planner 하나가 예외를 던져도 나머지는 예약한다
- [x] 알림 창구는 처음 쓸 때 만든다
- [x] Start 뒤 앱이 포커스를 잃으면 다시 예약하고, Dispose 뒤에는 하지 않는다
- [x] 끄면 예약을 지우고 상태를 저장한다, 켜면 다시 예약한다
- [x] 권한을 처음 물을 때만 창을 띄우고 허용되면 예약한다
- [x] 이미 권한이 있으면 창 없이 예약만 한다
- [x] 등록하면 planner들을 모아 서비스를 만든다

### ReviewService
- [x] Request는 OS 창구에 요청을 넘긴다
- [x] OS 창구가 예외를 던지면 false를 돌려주고 경고만 남긴다
- [x] Prepare가 예외를 던져도 삼킨다
- [x] Play In-App Review 의존성 XML은 설정을 켜면 만들고 끄면 지운다
- [x] 등록하면 IReviewService가 해석된다

## 완료: 동의 판정 미완료 시 광고 초기화 옵션 — 0.19.0

배경(2026-11-15): BlockAway 1.1.4 캐나다 신규 유저 대부분이 광고 SDK를 초기화하지 못했다. 첫 실행에서
UMP 갱신이 실패·시간 초과하면 상태가 Unknown이라 `canRequestAds`가 false고, AdService가 provider를
초기화하지 않는다. 판정이 끝나지 않은 경우만(답변 필요·GDPR 지역은 그대로 막는다) 옵션으로 개인 맞춤을
끈 채 초기화한다. 기본값은 지금 동작(꺼짐).

### ConsentService
- [x] 결과에 UMP 상태를 싣는다
- [x] UMP를 쓰지 않으면 결과의 UMP 상태는 NotRequired다

### ConsentResult
- [x] 약관을 수락했고 UMP 상태가 Unknown이며 광고를 요청할 수 없으면 판정 미완료다
- [x] 답변이 필요한 상태(Required)는 판정 미완료가 아니다
- [x] GDPR 적용 신호가 있으면 판정 미완료가 아니다
- [x] 약관을 수락하지 않았으면 판정 미완료가 아니다

### AdProviderContext
- [x] 개인 맞춤 제한을 실으면 추적이 허용이어도 프라이버시 제한으로 본다
- [x] 추적 거부·제한도 프라이버시 제한으로 본다

### AdService
- [x] 옵션이 켜져 있고 판정 미완료면 개인 맞춤을 끈 채 provider를 초기화한다
- [x] 옵션이 꺼져 있으면 판정 미완료여도 초기화하지 않는다
- [x] 옵션이 켜져 있어도 답변이 필요하면 초기화하지 않는다
- [x] 설정의 옵션이 AdServiceOptions로 넘어간다
- [x] 전면을 끄면 초기화해도 전면을 로드하지 않는다
- [x] 보상형을 끄면 보여 달라고 해도 광고를 요청하지 않고 실패한다
- [x] 배너를 끄면 표시해도 배너를 그리지 않는다
