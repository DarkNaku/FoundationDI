using System.Collections.Generic;

namespace DarkNaku.FoundationDI
{
    internal sealed class PopupController
    {
        private readonly List<UIPresenter> _stack = new();
        public IReadOnlyList<UIPresenter> All => _stack;
        public UIPresenter Current => _stack.Count > 0 ? _stack[^1] : null;
        public void Add(UIPresenter popup) => _stack.Add(popup);
        public bool Remove(UIPresenter popup) => _stack.Remove(popup);
        public bool Contains(UIPresenter popup) => _stack.Contains(popup);
        public void Clear() => _stack.Clear();
    }
}
