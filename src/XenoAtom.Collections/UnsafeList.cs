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

    /// <summary>
    /// Creates an empty list, which does not allocate.
    /// </summary>
    public UnsafeList() : this(0)
    {
    }

    /// <summary>
    /// Creates an empty list with an initial capacity.
    /// </summary>
    /// <param name="capacity">The number of items that the list can contain before it has to grow.</param>
    public UnsafeList(int capacity)
    {
        _count = 0;
        _items = capacity == 0 ? Array.Empty<T>() : new T[capacity];
    }

    /// <summary>
    /// Creates a list that uses the specified array, which is not copied.
    /// </summary>
    /// <param name="items">The array of items. All its items are part of the list. An array of a derived type (e.g a <c>string[]</c> for a list of <c>object</c>) is copied, as it can't contain all the items of type <typeparamref name="T"/>.</param>
    public UnsafeList(T[] items)
    {
        // The items are written without the type check of the arrays, so the array must be exactly a T[]
        if (!typeof(T).IsValueType && items.GetType() != typeof(T[]))
        {
            var copy = new T[items.Length];
            Array.Copy(items, copy, items.Length);
            items = copy;
        }
        _items = items;
        _count = items.Length;
    }
    
    /// <summary>
    /// Gets the number of items.
    /// </summary>
    public readonly int Count => _count;
    
    /// <summary>
    /// Gets or sets the number of items that the list can contain before it has to grow.
    /// </summary>
    /// <remarks>
    /// The capacity never decreases: setting a lower value has no effect. The new capacity can be larger than the requested value.
    /// </remarks>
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

    /// <summary>
    /// Sets the number of items, and grows the capacity if necessary.
    /// </summary>
    /// <param name="count">The new number of items.</param>
    /// <remarks>
    /// The caller must guarantee that the count is not negative. The items added by this method can contain old values,
    /// and the items removed by this method are not cleared: they can keep objects alive.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UnsafeSetCount(int count)
    {
        Capacity = count;
        _count = count;
    }

    /// <summary>
    /// Sets the number of items, and grows to the specified capacity if necessary.
    /// </summary>
    /// <param name="capacity">The minimum capacity.</param>
    /// <param name="count">The new number of items.</param>
    /// <remarks>
    /// The caller must guarantee that the count is not negative and not greater than <paramref name="capacity"/> or the current capacity.
    /// The items added by this method can contain old values, and the items removed by this method are not cleared: they can keep objects alive.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UnsafeSetCount(int capacity, int count)
    {
        Capacity = capacity;
        _count = count;
    }

    /// <summary>
    /// Gets a reference to the first item.
    /// </summary>
    /// <remarks>
    /// The caller must guarantee that the list is not empty, and must not use the reference after the list has grown.
    /// </remarks>
    public readonly ref T UnsafeFirstRef
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => ref MemoryMarshal.GetArrayDataReference(_items);
    }

    /// <summary>
    /// Gets a span over the items.
    /// </summary>
    /// <returns>A span that must not be used after an item is added or removed.</returns>
    public readonly Span<T> AsSpan() => new(_items, 0, (int)_count);

    /// <summary>
    /// Always <c>false</c>.
    /// </summary>
    public readonly bool IsReadOnly => false;

    /// <summary>
    /// Removes all the items. The capacity does not change.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear()
    {
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            Array.Clear(_items, 0, (int)_count);
        }
        _count = 0;
    }

    /// <summary>
    /// Creates a copy of this list with its own array.
    /// </summary>
    /// <returns>A copy of this list with the same capacity.</returns>
    public readonly UnsafeList<T> Clone()
    {
        var items = (T[])_items.Clone();
        return new UnsafeList<T>() { _count = _count, _items = items };
    }

    /// <summary>
    /// Checks if the list contains an item.
    /// </summary>
    /// <param name="item">The item to find.</param>
    /// <returns><c>true</c> if the list contains the item.</returns>
    public readonly bool Contains(T item) => _count > 0 && IndexOf(item) >= 0;

    /// <summary>
    /// Copies the items to a span.
    /// </summary>
    /// <param name="array">The destination.</param>
    /// <exception cref="ArgumentException">If the destination is shorter than this list.</exception>
    public readonly void CopyTo(Span<T> array)
    {
        AsSpan().CopyTo(array);
    }

    /// <summary>
    /// Copies the items to an array.
    /// </summary>
    /// <param name="array">The destination.</param>
    /// <param name="arrayIndex">The index in the destination of the first item.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="array"/> is null.</exception>
    /// <exception cref="ArgumentException">If the destination is too short.</exception>
    public readonly void CopyTo(T[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (_count > 0)
        {
            System.Array.Copy(_items, 0, array, arrayIndex, _count);
        }
    }

    /// <summary>
    /// Copies the items to a new array.
    /// </summary>
    /// <returns>A new array with the items of this list.</returns>
    public readonly T[] ToArray()
    {
        var array = new T[_count];
        CopyTo(array, 0);
        return array;
    }

    /// <summary>
    /// Same as <see cref="Clear"/>.
    /// </summary>
    public void Reset()
    {
        Clear();
        _count = 0;
    }

    /// <summary>
    /// Adds an item at the end.
    /// </summary>
    /// <param name="item">The item to add.</param>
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

    /// <summary>
    /// Gets a reference to the item at the specified index. If the index is after the last item, adds items up to this index.
    /// </summary>
    /// <param name="index">The index of the item.</param>
    /// <returns>A reference to the item. It must not be used after the list has grown.</returns>
    /// <exception cref="ArgumentOutOfRangeException">If <paramref name="index"/> is negative or too large for an array.</exception>
    /// <remarks>
    /// All the items added by this method, the ones before the index included, have the default value.
    /// </remarks>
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

    /// <summary>
    /// Adds an item, passed by reference, at the end.
    /// </summary>
    /// <param name="item">The item to add.</param>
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

    /// <summary>
    /// Inserts an item at the specified index.
    /// </summary>
    /// <param name="index">The index of the new item, from 0 to <see cref="Count"/>.</param>
    /// <param name="item">The item to insert.</param>
    /// <exception cref="ArgumentOutOfRangeException">If <paramref name="index"/> is out of range.</exception>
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

    /// <summary>
    /// Inserts an item at the specified index.
    /// </summary>
    /// <param name="index">The index of the new item, from 0 to <see cref="Count"/>.</param>
    /// <param name="item">The item to insert. It can be an item of this list.</param>
    /// <exception cref="ArgumentOutOfRangeException">If <paramref name="index"/> is out of range.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void InsertByRef(nint index, in T item) => Insert(index, item); // Copies the item, as it can be an item of this list that is about to move

    /// <summary>
    /// Removes the first occurrence of an item.
    /// </summary>
    /// <param name="element">The item to remove.</param>
    /// <returns><c>true</c> if the item was removed; <c>false</c> if the list does not contain it.</returns>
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

    /// <summary>
    /// Sorts the items.
    /// </summary>
    /// <param name="comparison">The comparison of two items.</param>
    public void Sort(Comparison<T> comparison) => AsSpan().Sort(comparison);

    /// <summary>
    /// Sorts the items.
    /// </summary>
    /// <typeparam name="TComparer">The type of the comparer.</typeparam>
    public void Sort<TComparer>() where TComparer : IComparer<T>, new() => Sort(new TComparer());
    
    /// <summary>
    /// Sorts the items.
    /// </summary>
    /// <typeparam name="TComparer">The type of the comparer.</typeparam>
    /// <param name="comparer">The comparer of two items.</param>
    public void Sort<TComparer>(TComparer comparer) where TComparer : IComparer<T>
    {
        AsSpan().Sort(comparer);
    }

    /// <summary>
    /// Sorts the items with a comparer that takes them by reference. The sort is not stable.
    /// </summary>
    /// <typeparam name="TComparer">The type of the comparer.</typeparam>
    /// <param name="comparer">The comparer of two items.</param>
    public void SortByRef<TComparer>(in TComparer comparer) where TComparer : struct, IComparerByRef<T>
    {
        AsSpan().SortByRef(comparer);
    }

    /// <summary>
    /// Finds the first occurrence of an item.
    /// </summary>
    /// <param name="element">The item to find.</param>
    /// <returns>The index of the item, or -1 if the list does not contain it.</returns>
    public readonly nint IndexOf(T element) => Array.IndexOf(_items, element, 0, (int)_count);

    /// <summary>
    /// Removes the item at the specified index.
    /// </summary>
    /// <param name="index">The index of the item.</param>
    /// <exception cref="ArgumentOutOfRangeException">If <paramref name="index"/> is out of range.</exception>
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
    
    /// <summary>
    /// Removes the item at the specified index and returns it.
    /// </summary>
    /// <param name="index">The index of the item.</param>
    /// <returns>The removed item.</returns>
    /// <exception cref="ArgumentOutOfRangeException">If <paramref name="index"/> is out of range.</exception>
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

    /// <summary>
    /// Removes the last item and returns it.
    /// </summary>
    /// <returns>The removed item.</returns>
    /// <exception cref="InvalidOperationException">If the list is empty.</exception>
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

    /// <summary>
    /// Gets a reference to the item at the specified index.
    /// </summary>
    /// <param name="index">The index of the item.</param>
    /// <returns>A reference to the item. It must not be used after the list has grown.</returns>
    /// <exception cref="IndexOutOfRangeException">If <paramref name="index"/> is out of range.</exception>
    public ref T this[nint index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if ((nuint)index >= (uint)_count) ThrowHelper.ThrowIndexOutOfRangeException(index);
            return ref UnsafeGetRefAt(index);
        }
    }

    /// <summary>
    /// Gets a reference to the item at the specified index, without a check of the index.
    /// </summary>
    /// <param name="index">The index of the item. The caller must guarantee that it is valid.</param>
    /// <returns>A reference to the item. It must not be used after the list has grown.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly ref T UnsafeGetRefAt(nint index) => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_items), index);

    /// <summary>
    /// Same as <see cref="Add"/>.
    /// </summary>
    /// <param name="element">The item to add.</param>
    public void Push(T element) => Add(element);

    /// <summary>
    /// Gets a reference to the last item.
    /// </summary>
    /// <returns>A reference to the last item. It must not be used after the list has grown.</returns>
    /// <exception cref="InvalidOperationException">If the list is empty.</exception>
    public readonly ref T Peek()
    {
        var count = _count;
        if (count == 0) ThrowHelper.ThrowInvalidOperationPeekOnEmptyList();
        return ref UnsafeGetRefAt(count - 1);
    }

    /// <summary>
    /// Removes the last item and returns it.
    /// </summary>
    /// <returns>The removed item.</returns>
    /// <exception cref="ArgumentOutOfRangeException">If the list is empty.</exception>
    public T Pop() => RemoveAtAndGet(_count - 1);

    /// <inheritdoc />
    /// <remarks>
    /// The items added by this method can contain old values. The caller must guarantee that the counts are not negative and that their sum with <see cref="Count"/> is not greater than <see cref="Array.MaxLength"/>.
    /// The returned reference must not be used after the list has grown.
    /// </remarks>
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

    /// <summary>
    /// Gets an enumerator of the items.
    /// </summary>
    /// <returns>An enumerator of the items. The list must not be modified while it is used.</returns>
    public Enumerator GetEnumerator() => new(this);

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Enumerates the items of an <see cref="UnsafeList{T}"/>.
    /// </summary>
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

        /// <summary>
        /// Gets the current item.
        /// </summary>
        public T Current => _current;

        object IEnumerator.Current => Current!;


        /// <summary>
        /// Does nothing.
        /// </summary>
        public void Dispose()
        {
        }

        /// <summary>
        /// Moves to the next item.
        /// </summary>
        /// <returns><c>true</c> if there is an item; <c>false</c> after the last one.</returns>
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