using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if FOUNDATIONDI_REFLEX
using Reflex.Attributes;
#endif

namespace DarkNaku.FoundationDI
{
    /// <summary>
    /// AudioMixer Output 볼륨을 조절하는 UI 슬라이더. 마지막으로 저장된 볼륨으로 자동 복원한다.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class OutputVolumeSlider : MonoBehaviour, IServiceResolverReceiver
    {
        private ISoundService _soundService;

        // DI 없는 프로젝트는 Start 뒤에 Construct를 부르고, Reflex 주입 뒤 손 주입이 다시 올 수도 있다.
        private bool _hasStarted;
        private bool _hasApplied;

#if FOUNDATIONDI_REFLEX
        [Inject]
#endif
        public void Construct(IServiceResolver resolver)
        {
            if (resolver == null) return;

            // 해석에 성공했을 때만 바꾼다 — 서비스가 덜 담긴 리졸버로 다시 와도(Reflex 주입 뒤 손 주입) 받은 것을 잃지 않는다.
            if (resolver.TryResolve(out ISoundService sound)) _soundService = sound;

            if (_hasStarted) TryApplySavedVolume();
        }


        [Header("Settings")]
        [SerializeField] private Output _targetOutput;

        [Header("References")]
        [SerializeField] private TextMeshProUGUI _outputTitleLabel;
        [SerializeField] private TextMeshProUGUI _percentageLabel;

        private Slider _volumeSlider;

        private void Awake() => HandleAwake();

        private void Start() => HandleStart();

        internal void HandleAwake()
        {
            _volumeSlider = GetComponent<Slider>();
            _volumeSlider.onValueChanged.AddListener(ChangeVolume);
        }

        internal void HandleStart()
        {
            _hasStarted = true;

            if (_soundService == null)
            {
                Debug.LogWarning("[OutputVolumeSlider] ISoundService가 아직 주입되지 않았다. Construct를 기다린다.");
                return;
            }

            TryApplySavedVolume();
        }

        private void TryApplySavedVolume()
        {
            if (_hasApplied) return;
            if (_soundService == null) return;

            _hasApplied = true;

            if (_outputTitleLabel != null)
            {
                _outputTitleLabel.text = Regex.Replace(_targetOutput.ToString(), @"(\p{Ll})(\p{Lu})", "$1 $2");
            }

            SetLastSavedVolume();
        }

        /// <summary>Output 볼륨을 바꾸고 라벨을 갱신한다.</summary>
        public void ChangeVolume(float volume)
        {
            if (_soundService == null) return;

            _soundService.ChangeOutputVolume(_targetOutput, volume);

            RefreshPercentage(volume);
        }

        private void SetLastSavedVolume()
        {
            float volume = _soundService.GetSavedOutputVolume(_targetOutput.ToString());

            ChangeVolume(volume);

            _volumeSlider.SetValueWithoutNotify(volume);

            RefreshPercentage(volume);
        }

        private void RefreshPercentage(float volume)
        {
            if (_percentageLabel == null) return;

            _percentageLabel.text = $"{volume * 100:F0}%";
        }
    }
}
