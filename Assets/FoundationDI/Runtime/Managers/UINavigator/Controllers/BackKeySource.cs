#if FOUNDATIONDI_INPUTSYSTEM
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
#if FOUNDATIONDI_INPUTSYSTEM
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
