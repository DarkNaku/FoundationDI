using System;

namespace DarkNaku.FoundationDI
{
    public interface IUINavigator
    {
        bool IsPopupVisible { get; }

        /// <summary>
        /// 뒤로 가기를 처리한다: 맨 위 팝업 → (팝업이 없으면) 현재 페이지 순으로 OnBack을 묻는다.
        /// 아무도 소비하지 않으면 <see cref="BackUnhandled"/>를 내고 false를 돌려준다.
        /// 전환 중에는 입력을 삼키고 true를 돌려준다.
        /// </summary>
        bool Back();

        /// <summary>뒤로 가기를 아무 화면도 소비하지 않았을 때. 종료 확인 등은 게임이 여기서 처리한다.</summary>
        event Action BackUnhandled;
        T Page<T>() where T : UIPresenter;
        T Popup<T>() where T : UIPresenter;
        T Overlay<T>() where T : UIPresenter;
    }
}
