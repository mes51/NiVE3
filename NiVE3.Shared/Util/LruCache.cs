using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace NiVE3.Shared.Util
{
    public class LruCache<TKey, TValue> where TKey : IEquatable<TKey>
    {
        int MaxCount { get; }

        LinkedList<TKey> Keys { get; } = [];

        Dictionary<TKey, TValue> Values { get; } = [];

        bool RemoveWithDispose { get; }

        public TValue this[TKey key]
        {
            get
            {
                if (TryGetValue(key, out var value))
                {
                    return value;
                }
                else
                {
                    throw new KeyNotFoundException();
                }
            }
            set
            {
                if (Values.ContainsKey(key))
                {
                    Keys.Remove(key);
                    Keys.AddFirst(key);
                    Values[key] = value;
                }
                else
                {
                    throw new KeyNotFoundException();
                }
            }
        }

        public LruCache(int maxCount, bool removeWithDispose = false)
        {
            MaxCount = maxCount;
            RemoveWithDispose = removeWithDispose;
        }

        public void Add(TKey key, TValue value)
        {
            if (!Values.TryAdd(key, value))
            {
                Values[key] = value;
            }

            UpdateKeyOrder(key);
            if (Keys.Count > MaxCount && Keys.Last is LinkedListNode<TKey> last)
            {
                var lastValue = Values[last.Value];

                Values.Remove(last.Value);
                Keys.RemoveLast();

                if (RemoveWithDispose && lastValue is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        public bool Remove(TKey key)
        {
            if (Values.TryGetValue(key, out var value))
            {
                Keys.Remove(key);
                Values.Remove(key);

                if (RemoveWithDispose && value is IDisposable disposable)
                {
                    disposable.Dispose();
                }

                return true;
            }
            else
            {
                return false;
            }
        }

        public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            if (Values.TryGetValue(key, out value))
            {
                UpdateKeyOrder(key);
                return true;
            }
            else
            {
                return false;
            }
        }

        public void Clear()
        {
            Keys.Clear();
            Values.Clear();
        }

        void UpdateKeyOrder(TKey key)
        {
            Keys.Remove(key);
            Keys.AddFirst(key);
        }
    }
}
