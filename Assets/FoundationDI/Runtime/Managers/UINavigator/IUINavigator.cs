using System;
using System.Collections.Generic;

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
        /// <summary>
        /// Popup(스택) 모드로 표시한다. <paramref name="reuse"/>가 false(기본)면 늘 새 팝업을 연다.
        /// true면 같은 타입 팝업이 열려 있거나 표시 대기 중일 때 그 인스턴스를 돌려주고 맨 위로 올린다
        /// (다시 표시하지 않는다). 닫기를 요청했거나 닫히는 중인 팝업은 재사용하지 않고 새로 연다. 없으면 새로 연다.
        /// </summary>
        T Popup<T>(bool reuse = false) where T : UIPresenter;

        /// <summary>열린 팝업 스택(아래 → 위). 표시가 시작될 때 들어가고, 숨김이 끝나면 빠진다.</summary>
        IReadOnlyList<UIPresenter> Popups { get; }

        /// <summary><see cref="Popups"/>가 바뀔 때(쌓임, 빠짐, 순서 바뀜). 알림 시점에 스택은 이미 반영돼 있다.</summary>
        event Action PopupsChanged;
        T Overlay<T>() where T : UIPresenter;

        /// <summary>
        /// <typeparamref name="T"/>의 View를 전용 풀에 비활성으로 <paramref name="count"/>개까지 미리 만들어 둔다.
        /// 처음 열 때 생성(Instantiate)·주입·Awake·OnInitializeView 비용이 들지 않는다.
        /// 이미 대기 중인 인스턴스가 count 이상이면 아무것도 하지 않는다. 에셋 로드는 동기다
        /// (끊김 없이 하려면 IResourceService로 먼저 비동기로 불러 둔다).
        /// </summary>
        void Prewarm<T>(int count = 1) where T : UIPresenter;
    }
}
