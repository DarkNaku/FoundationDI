#if FOUNDATIONDI_REFLEX
using Reflex.Attributes;
#endif
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkNaku.FoundationDI
{
    /// <summary>
    /// 클릭 시 사운드와 햅틱을 내는 uGUI 버튼.
    /// 서비스는 선택적으로 주입된다 — 등록되지 않은 서비스는 그 기능만 조용히 꺼진다.
    /// </summary>
    [AddComponentMenu("FoundationDI/UI Button")]
    public class UIButton : Button, IServiceResolverReceiver
    {
        [Header("Sound")]
        [SerializeField] private SFX _sfx;
        [SerializeField] private Output _output;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;
        [SerializeField] private bool _randomPitch;

        [Header("Haptic")]
        [SerializeField] private bool _useHaptic = true;
        [SerializeField] private HapticImpact _hapticImpact = HapticImpact.Light;

        [Header("Hold To Repeat")]
        [SerializeField, Tooltip("누르고 있으면 클릭을 반복한다(구매 버튼 등).")]
        private bool _repeatWhileHeld;
        [SerializeField, Tooltip("반복이 시작되기까지 눌러야 하는 시간(초).")]
        private float _repeatDelay = 0.45f;
        [SerializeField, Tooltip("첫 반복 직후의 간격(초).")]
        private float _repeatIntervalStart = 0.16f;
        [SerializeField, Tooltip("가속이 끝난 뒤의 간격(초).")]
        private float _repeatIntervalEnd = 0.05f;
        [SerializeField, Tooltip("이 횟수만큼 반복하는 동안 간격이 시작값에서 끝값으로 줄어든다.")]
        private int _repeatAccelerationCount = 20;

        private bool _holding;
        private bool _repeatedThisPress;
        private float _heldTime;
        private float _nextRepeat;
        private int _repeats;

        private ISoundService _soundService;
        private IHapticService _hapticService;

        private Sound _sound;
        private bool _warnedSound;

        // 인스턴스가 아니라 세션당 한 번만 경고한다: 이 경고는 전역 IHapticService 미등록을
        // 보고하는 것이라 어떤 버튼이 눌렀는지는 의미가 없다. 풀링된 View가 많은 화면에서
        // 인스턴스별로 두면 같은 문구가 수십 번 찍힌다.
        private static bool _warnedHaptic;

        /// <summary>
        /// 개별 서비스가 아니라 리졸버를 받는다. [Inject] 필드로 서비스를 직접 받으면
        /// 미등록 시 Reflex의 FieldInjector가 예외를 던지는데, 씬 주입 경로
        /// (GameObjectInjector.InjectRecursive)에는 컴포넌트별 try/catch가 없어
        /// 그 뒤 순번 전체의 주입이 막힌다.
        /// IServiceResolver는 ServiceResolverBootstrap이 루트·씬 양쪽에 항상 등록한다.
        /// </summary>
#if FOUNDATIONDI_REFLEX
        [Inject]
#endif
        public void Construct(IServiceResolver resolver)
        {
            if (resolver == null) return;

            // 해석에 성공했을 때만 바꾼다 — 서비스가 덜 담긴 리졸버로 다시 와도(Reflex 주입 뒤 손 주입) 받은 것을 잃지 않는다.
            if (resolver.TryResolve(out ISoundService sound)) _soundService = sound;
            if (resolver.TryResolve(out IHapticService haptic)) _hapticService = haptic;
        }

        protected override void Awake()
        {
            base.Awake();

            // 주입은 Reflex가 담당한다 - 씬 배치분은 ContainerScope가 어떤 Awake보다도 먼저,
            // 런타임 생성분은 PoolManager/UINavigator가 InjectGameObject로 채운다.

            // Button.Press()가 OnPointerClick/OnSubmit 양쪽에서 호출되므로
            // 리스너 하나로 마우스·터치·게임패드 Submit이 전부 커버된다.
            onClick.AddListener(PlayFeedback);
        }

        // 하위 버튼(UIScaleButton 등)이 override하고 base를 부른다. private으로 두면 하위의
        // Update가 이것을 가려 Unity가 하나만 호출한다.
        protected virtual void Update()
        {
            // Selectable이 [ExecuteAlways]라 에디터에서도 돈다.
            if (!Application.isPlaying) return;

            // 일시정지(timeScale 0) 중 상점 팝업에서도 반복돼야 한다.
            TickRepeat(Time.unscaledDeltaTime);
        }

        public bool RepeatWhileHeld
        {
            get => _repeatWhileHeld;
            set => _repeatWhileHeld = value;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);

            _repeatedThisPress = false;
            if (!_repeatWhileHeld || eventData.button != PointerEventData.InputButton.Left || !IsInteractable()) return;

            _holding = true;
            _heldTime = 0f;
            _nextRepeat = _repeatDelay;
            _repeats = 0;
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            _holding = false;
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            _holding = false;
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            // 누르고 있는 동안 이미 반복했으면 떼는 순간의 클릭은 한 번 더 사는 것이 된다.
            if (_repeatedThisPress)
            {
                _repeatedThisPress = false;
                return;
            }

            base.OnPointerClick(eventData);
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            // 풀링된 View가 누른 상태로 다음 표시에 재사용되지 않게 한다.
            _holding = false;
            _repeatedThisPress = false;
        }

        // Update가 부른다. internal인 이유는 EditMode 테스트가 프레임 없이 시간을 흘리기 위해서다
        // (UIScaleButton.Tick과 같은 방식, 이름이 겹치지 않게 TickRepeat).
        internal void TickRepeat(float unscaledDeltaTime)
        {
            if (!_holding) return;

            // 돈이 부족해져 비활성화되면 멈춘다. 다시 활성화돼도 손을 떼고 다시 누르기 전까지는 재개하지 않는다.
            if (!IsInteractable())
            {
                _holding = false;
                return;
            }

            _heldTime += unscaledDeltaTime;
            if (_heldTime < _nextRepeat) return;

            _repeats++;
            _repeatedThisPress = true;
            float t = _repeatAccelerationCount > 0 ? Mathf.Clamp01(_repeats / (float)_repeatAccelerationCount) : 1f;
            _nextRepeat += Mathf.Lerp(_repeatIntervalStart, _repeatIntervalEnd, t);

            // 클릭과 같은 경로(onClick)로 내보내 사운드·햅틱도 매번 난다.
            onClick.Invoke();
        }

        /// <summary>
        /// 클릭 피드백을 재생한다.
        /// <c>onClick.RemoveAllListeners()</c>를 부른 뒤 다시 배선할 수 있도록 공개한다.
        /// </summary>
        public void PlayFeedback()
        {
            PlaySound();
            PlayHaptic();
        }

        private void PlaySound()
        {
            if (_sfx.IsNull) return;

            if (_soundService == null)
            {
                if (!_warnedSound)
                {
                    _warnedSound = true;
                    Debug.LogWarning($"[UIButton] SFX '{_sfx}'가 지정됐지만 ISoundService가 등록되지 않았습니다.", this);
                }
                return;
            }

            if (_sound == null)
            {
                var created = _soundService.CreateSound(_sfx);
                if (created == null) return; // 서비스가 null을 돌려줄 수 있다(대체품/테스트) — 빌더 체인 NRE 방지

                // UI 버튼은 스크린 공간에 있어 3D 감쇠가 의미 없다. 켜면 리스너 위치에 따라
                // 클릭음 볼륨이 달라지는 버그로만 나타나므로 항상 끈다.
                _sound = created
                    .SetVolume(_volume)
                    .SetSpatialSound(false)
                    .SetOutput(_output);
            }

            if (_randomPitch) _sound.SetRandomPitch();

            _sound.Play();
        }

        private void PlayHaptic()
        {
            if (!_useHaptic) return;

            if (_hapticService == null)
            {
                if (!_warnedHaptic)
                {
                    _warnedHaptic = true;
                    Debug.LogWarning("[UIButton] 햅틱이 켜져 있지만 IHapticService가 등록되지 않았습니다.", this);
                }
                return;
            }

            // IHapticService.Enabled(유저 설정)는 서비스가 이미 전역 게이트한다.
            // 여기서 이중으로 막지 않는다.
            _hapticService.Impact(_hapticImpact);
        }

        internal void ConfigureForTest(SFX sfx, Output output, bool useHaptic, HapticImpact impact)
        {
            _sfx = sfx;
            _output = output;
            _useHaptic = useHaptic;
            _hapticImpact = impact;
        }

        internal void ConfigureRepeatForTest(bool repeat, float delay, float intervalStart, float intervalEnd, int accelerationCount)
        {
            _repeatWhileHeld = repeat;
            _repeatDelay = delay;
            _repeatIntervalStart = intervalStart;
            _repeatIntervalEnd = intervalEnd;
            _repeatAccelerationCount = accelerationCount;
        }

        internal void SetServicesForTest(ISoundService sound, IHapticService haptic)
        {
            _soundService = sound;
            _hapticService = haptic;
        }
    }
}
