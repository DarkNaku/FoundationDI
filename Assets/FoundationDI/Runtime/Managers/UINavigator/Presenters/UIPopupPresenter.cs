namespace DarkNaku.FoundationDI
{
    public abstract class UIPopupPresenter<TView> : UIPresenterBuilder<TView>
        where TView : UIView
    {
        // 팝업의 뒤로 가기 기본 동작은 자기 닫기다.
        protected internal override bool OnBack()
        {
            Hide();
            return true;
        }
    }
}
