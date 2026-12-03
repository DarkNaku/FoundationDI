// 패키지가 설치돼 있어도(FOUNDATIONDI_INPUTSYSTEM) Active Input Handling이 "Input Manager (Old)"면
// ENABLE_INPUT_SYSTEM이 없고 Keyboard.current가 null이다. 그때는 레거시 경로를 써야 한다.
#if FOUNDATIONDI_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    /// <summary>뒤로 키 감지 seam. 테스트가 키 입력 없이 UIRoot의 감지 경로를 검증한다.</summary>
    internal interface IBackKeySource
    {
        bool WasPressedThisFrame();
    }

    internal sealed class BackKeySource : IBackKeySource
    {
        // Input System은 Android 뒤로 버튼을 Escape 키로 보고한다.
        public bool WasPressedThisFrame()
        {
#if FOUNDATIONDI_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }
}
