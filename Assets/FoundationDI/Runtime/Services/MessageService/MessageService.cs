using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public interface IMessageService : IDisposable
    {
        void Publish<T>(T message);
        IDisposable Subscribe<T>(Action<T> handler);
    }

    /// <summary>
    /// 타입을 채널로 삼는 인-메모리 pub-sub. 메시지 타입에 제약은 없다.
    /// 메인 스레드 전제이므로 여러 스레드에서 동시에 호출하면 안 된다.
    /// </summary>
    public class MessageService : IMessageService
    {
        // 값은 항상 Channel<key 타입>이다. 구독자가 0이 되면 키를 지운다.
        private readonly Dictionary<Type, object> _channels = new();

        private bool _disposed;

        public void Publish<T>(T message)
        {
            ThrowIfDisposed();

            if (!_channels.TryGetValue(typeof(T), out var channel)) return;

            // 구독자 배열은 구독/해제 때 통째로 새로 만들어 바꾼다(copy-on-write). 그래서 지금 배열을 쥐고 돌면
            // 핸들러 안에서 구독/해제가 일어나도 현재 발행이 흔들리지 않고, 발행마다 배열을 복사하지 않아 GC 할당도 없다.
            // 핸들러를 하나씩 호출해야 앞선 핸들러의 예외가 뒤따르는 핸들러를 막지 않는다.
            var handlers = ((Channel<T>)channel).Handlers;

            for (var i = 0; i < handlers.Length; i++)
            {
                try
                {
                    handlers[i].Invoke(message);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public IDisposable Subscribe<T>(Action<T> handler)
        {
            ThrowIfDisposed();

            if (handler == null) throw new ArgumentNullException(nameof(handler));

            if (!_channels.TryGetValue(typeof(T), out var channel))
            {
                channel = new Channel<T>();
                _channels[typeof(T)] = channel;
            }

            ((Channel<T>)channel).Add(handler);

            return new Subscription<T>(this, handler);
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _channels.Clear();
        }

        private void Unsubscribe<T>(Action<T> handler)
        {
            if (_disposed) return;

            if (!_channels.TryGetValue(typeof(T), out var channel)) return;

            var typed = (Channel<T>)channel;
            typed.Remove(handler);

            if (typed.Handlers.Length == 0)
            {
                _channels.Remove(typeof(T));
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(MessageService));
        }

        // 한 메시지 타입의 구독자. 배열은 바꾸지 않고 새로 만들어 교체한다 — 발행 중인 쪽은 이전 배열을 그대로 돈다.
        private sealed class Channel<T>
        {
            public Action<T>[] Handlers { get; private set; } = Array.Empty<Action<T>>();

            public void Add(Action<T> handler)
            {
                var next = new Action<T>[Handlers.Length + 1];
                Array.Copy(Handlers, next, Handlers.Length);
                next[Handlers.Length] = handler;
                Handlers = next;
            }

            // 같은 핸들러가 여러 번 구독됐으면 마지막 것 하나만 뺀다(멀티캐스트 델리게이트 '-'와 같은 규칙).
            public void Remove(Action<T> handler)
            {
                var index = Array.LastIndexOf(Handlers, handler);

                if (index < 0) return;

                var next = new Action<T>[Handlers.Length - 1];
                Array.Copy(Handlers, 0, next, 0, index);
                Array.Copy(Handlers, index + 1, next, index, Handlers.Length - index - 1);
                Handlers = next;
            }
        }

        // 해제에 필요한 정보를 직접 들고 있어 클로저를 만들지 않는다. 중복 Dispose는 무해하다.
        private sealed class Subscription<T> : IDisposable
        {
            private MessageService _service;
            private Action<T> _handler;

            public Subscription(MessageService service, Action<T> handler)
            {
                _service = service;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_service == null) return;

                _service.Unsubscribe(_handler);

                _service = null;
                _handler = null;
            }
        }
    }
}
