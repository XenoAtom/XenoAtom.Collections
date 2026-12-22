// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using BenchmarkDotNet.Attributes;

namespace XenoAtom.Collections.Bench;

[GenericTypeArguments(typeof(int))]
[GenericTypeArguments(typeof(string))]
public class BenchListOperations<T>
{
    private const int Count = 16;

    private UnsafeList<T> _list = new(Count);
    private UnsafeList<T>.N16 _list16;
    private readonly T _item;

    public BenchListOperations()
    {
        for (int i = 0; i < Count; i++)
        {
            var item = (T)Convert.ChangeType(i, typeof(T));
            _list.Add(item);
            _list16.Add(item);
        }
        _item = _list[Count - 1];
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public T Indexer()
    {
        ref var list = ref _list;
        T item = default!;
        for (int i = 0; i < list.Count; i++)
        {
            item = list[i];
        }
        return item;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public T Foreach()
    {
        T last = default!;
        foreach (var item in _list)
        {
            last = item;
        }
        return last;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public T Foreach_N16()
    {
        T last = default!;
        foreach (var item in _list16)
        {
            last = item;
        }
        return last;
    }

    [Benchmark]
    public void RemoveAt_Insert()
    {
        ref var list = ref _list;
        var item = list[2];
        list.RemoveAt(2);
        list.Insert(2, item);
    }

    [Benchmark]
    public void RemoveAt_Insert_N16()
    {
        ref var list = ref _list16;
        var item = list[2];
        list.RemoveAt(2);
        list.Insert(2, item);
    }

    [Benchmark]
    public void Pop_Push()
    {
        ref var list = ref _list;
        list.Push(list.Pop());
    }

    [Benchmark]
    public void RemoveLast_Add()
    {
        ref var list = ref _list;
        list.RemoveLast();
        list.Add(_item);
    }

    [Benchmark]
    public nint IndexOf() => _list.IndexOf(_item);

    [Benchmark]
    public nint IndexOf_N16() => _list16.IndexOf(_item);
}
