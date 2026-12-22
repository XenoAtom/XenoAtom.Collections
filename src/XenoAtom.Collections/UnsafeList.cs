// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace XenoAtom.Collections;

/// <summary>
/// Lightweight struct list with optimized behavior over <see cref="List{T}"/>:
/// - by ref on this[int index]
/// - AddByRef(in T item)
/// - RemoveAt returning remove item T
/// - Settable Count
/// - Underlying array accessible (pinnable...etc.)
/// - Push/Pop methods
/// </summary>
/// <typeparam name="T">Type of an item</typeparam>
[DebuggerTypeProxy(typeof(UnsafeList<>.DebugListView)), DebuggerDisplay("Count = {_count}")]
#pragma warning disable CS0618 // IUnsafeListBatch<T> is obsolete, but removing it from this type would break its users
public partial struct UnsafeList<T> : IEnumerable<T>, IUnsafeListBatch<T>
#pragma warning restore CS0618
{
    private const int DefaultCapacity = 4;
    private T[] _items;
    private int _count;

    public UnsafeList() : this(0)
    {
    }

    public UnsafeList(int capacity)
    {
        _count = 0;
        _items = capacity == 0 ? Array.Empty<T>() : new T[capacity];
    }

    public UnsafeList(T[] items)
    {
        _items = items;
        _count = items.Length;
    }
    
    public readonly int Count => _count;
    
    public int Capacity
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly get => _items.Length;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set
        {
            if (value <= _items.Length) return;
            EnsureCapacity(value);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UnsafeSetCount(int count)
    {
        Capacity = count;
        _count = count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UnsafeSetCount(int capacity, int count)
    {
        Capacity = capacity;
        _count = count;
    }

    public readonly ref T UnsafeFirstRef
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => ref MemoryMarshal.GetArrayDataReference(_items);
    }

    public readonly Span<T> AsSpan() => new(_items, 0, (int)_count);

    public readonly bool IsReadOnly => false;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear()
    {
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            Array.Clear(_items, 0, (int)_count);
        }
        _count = 0;
    }

    public readonly UnsafeList<T> Clone()
    {
        var items = (T[])_items.Clone();
        return new UnsafeList<T>() { _count = _count, _items = items };
    }

    public readonly bool Contains(T item) => _count > 0 && IndexOf(item) >= 0;

    public readonly void CopyTo(Span<T> array)
    {
        AsSpan().CopyTo(array);
    }

    public readonly void CopyTo(T[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (_count > 0)
        {
            System.Array.Copy(_items, 0, array, arrayIndex, _count);
        }
    }

    public readonly T[] ToArray()
    {
        var array = new T[_count];
        CopyTo(array, 0);
        return array;
    }

    public void Reset()
    {
        Clear();
        _count = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(T item)
    {
        var count = (nint)_count;
        var items = _items;
        if ((uint)count < (uint)items.Length)
        {
            Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), count) = item;
            _count++; // Don't reuse count as it generates another inc instruction on x86_64 and it performs worse than inc [memory]
        }
        else
        {
            ResizeAndAdd(item);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ResizeAndAdd(T item)
    {
        var count = _count;
        var items = EnsureCapacity(count + 1);
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), count) = item;
        _count = count + 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref T UnsafeGetOrCreate(nint index)
    {
        if ((nuint)index < (uint)_count)
        {
            return ref UnsafeGetRefAt(index);
        }

        return ref CreateAt(index);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ref T CreateAt(nint index)
    {
        if ((nuint)index >= (nuint)Array.MaxLength) ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.index);

        var count = _count;
        var items = _items;
        var newCount = index + 1;
        if (newCount > items.Length)
        {
            // The slots after count are already cleared in the new array
            items = EnsureCapacity(newCount);
        }
        else
        {
            // These slots can contain old values: Clear and RemoveAt don't clear the types without references
            MemoryMarshal.CreateSpan(ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), count), (int)newCount - count).Clear();
        }

        _count = (int)newCount;
        return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), index);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddByRef(in T item)
    {
        var count = (nint)_count;
        var items = _items;
        if ((uint)count < (uint)items.Length)
        {
            Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), count) = item;
            _count++; // Don't reuse count as it generates another inc instruction on x86_64 and it performs worse than inc [memory]
        }
        else
        {
            ResizeAndAdd(item); // By value: a reference would force the item of the caller to live in memory, also when there is room for it
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Insert(nint index, T item)
    {
        var count = _count;
        if ((nuint)index > (uint)count) ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.index);

        var items = _items;
        if (count == items.Length)
        {
            items = EnsureCapacity(count + 1);
        }
        if (index < count)
        {
            MoveItems(items, index, index + 1, count - (int)index);
        }
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), index) = item;
        _count++;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void InsertByRef(nint index, in T item) => Insert(index, item); // Copies the item, as it can be an item of this list that is about to move

    public bool Remove(T element)
    {
        var index = IndexOf(element);
        if (index >= 0)
        {
            RemoveAt(index);
            return true;
        }
        return false;
    }

    public void Sort(Comparison<T> comparison) => AsSpan().Sort(comparison);

    public void Sort<TComparer>() where TComparer : IComparer<T>, new() => Sort(new TComparer());
    
    public void Sort<TComparer>(TComparer comparer) where TComparer : IComparer<T>
    {
        AsSpan().Sort(comparer);
    }

    public void SortByRef<TComparer>(in TComparer comparer) where TComparer : struct, IComparerByRef<T>
    {
        AsSpan().SortByRef(comparer);
    }

    public readonly nint IndexOf(T element) => Array.IndexOf(_items, element, 0, (int)_count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RemoveAt(nint index)
    {
        var count = _count;

        if ((nuint)index >= (uint)count) ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.index);

        count--;
        var items = _items;

        if (index < count)
        {
            MoveItems(items, index + 1, index, count - (int)index);
        }

        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), count) = default!;
        }

        _count = count;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T RemoveAtAndGet(nint index)
    {
        var count = _count;

        if ((nuint)index >= (uint)count) ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.index);

        count--;
        var items = _items;

        var element = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), index);

        if (index < count)
        {
            MoveItems(items, index + 1, index, count - (int)index);
        }

        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), count) = default!;
        }

        _count = count;
        return element;
    }

    public T RemoveLast()
    {
        if (_count == 0) ThrowHelper.ThrowInvalidOperationRemoveOnEmptyList();

        _count--;
        ref var last = ref UnsafeGetRefAt(_count);
        var removed = last;
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            last = default!;
        }
        return removed;
    }

    public ref T this[nint index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if ((nuint)index >= (uint)_count) ThrowHelper.ThrowIndexOutOfRangeException(index);
            return ref UnsafeGetRefAt(index);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly ref T UnsafeGetRefAt(nint index) => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_items), index);

    public void Push(T element) => Add(element);

    public readonly ref T Peek()
    {
        var count = _count;
        if (count == 0) ThrowHelper.ThrowInvalidOperationPeekOnEmptyList();
        return ref UnsafeGetRefAt(count - 1);
    }

    public T Pop() => RemoveAtAndGet(_count - 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref T UnsafeGetBatch(int additionalCount, int marginCount)
    {
        var thisCount = (nint)_count;
        var items = _items;
        var newCapacity = thisCount + additionalCount + marginCount;
        if (items.Length < newCapacity)
        {
            return ref SlowUnsafeGetBatch(additionalCount, newCapacity);
        }

        _count = (int)(thisCount + additionalCount);
        return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), thisCount);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private ref T SlowUnsafeGetBatch(int additionalCount, nint newCapacity)
    {
        var thisCount = (nint)_count;
        var items = EnsureCapacity(newCapacity);
        _count = (int)(thisCount + additionalCount);
        return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(items), thisCount);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private T[] EnsureCapacity(nint min)
    {
        var items = _items;
        Debug.Assert(min > items.Length);
        nint num = (items.Length == 0) ? DefaultCapacity : 2 * (nint)items.Length;
        if ((nuint)num > (nuint)Array.MaxLength)
        {
            num = Array.MaxLength;
        }
        if (num < min)
        {
            num = min;
        }
        var destinationArray = new T[num];
        if (_count > 0)
        {
            MemoryMarshal.CreateReadOnlySpan(ref MemoryMarshal.GetArrayDataReference(items), _count).CopyTo(destinationArray);
        }
        _items  = items = destinationArray;
        return items;
    }

    // Faster than Array.Copy, which has to check the arrays and their types
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void MoveItems(T[] items, nint sourceIndex, nint destinationIndex, int count)
    {
        ref var first = ref MemoryMarshal.GetArrayDataReference(items);
        MemoryMarshal.CreateReadOnlySpan(ref Unsafe.Add(ref first, sourceIndex), count).CopyTo(MemoryMarshal.CreateSpan(ref Unsafe.Add(ref first, destinationIndex), count));
    }

    public Enumerator GetEnumerator() => new(this);

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public struct Enumerator : IEnumerator<T>
    {
        private readonly UnsafeList<T> _list;
        private nint _index;
        private T _current;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Enumerator(UnsafeList<T> list)
        {
            this._list = list;
            _index = 0;
            _current = default!;
        }

        public T Current => _current;

        object IEnumerator.Current => Current!;


        public void Dispose()
        {
        }

        public bool MoveNext()
        {
            if (_index < _list._count)
            {
                _current = _list.UnsafeGetRefAt(_index);
                _index++;
                return true;
            }
            return MoveNextRare();
        }

        private bool MoveNextRare()
        {
            _index = _list._count + 1;
            _current = default!;
            return false;
        }

        void IEnumerator.Reset()
        {
            _index = 0;
            _current = default!;
        }
    }

    [ExcludeFromCodeCoverage]
    private sealed class DebugListView(UnsafeList<T> collection)
    {
        private readonly UnsafeList<T> _collection = collection;

        [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
        public T[] Items
        {
            get
            {
                var array = new T[this._collection._count];
                _collection.CopyTo(array);
                return array;
            }
        }
    }
}