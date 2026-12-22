// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using BenchmarkDotNet.Attributes;

namespace XenoAtom.Collections.Bench;

[GenericTypeArguments(typeof(int))]
[GenericTypeArguments(typeof(string))]
public class BenchHashOperations<T> where T : IEquatable<T>
{
    private const int Count = 1000;

    private readonly T[] _keys;
    private readonly T[] _missingKeys;
    private UnsafeDictionary<T, int> _dictionary;
    private UnsafeDictionary<T, int> _dictionaryToFill;
    private UnsafeHashSet<T> _hashSet;
    private UnsafeHashSet<T> _hashSetToFill;

    public BenchHashOperations()
    {
        var random = new Random(0);
        var values = Enumerable.Range(0, Count * 2).Select(_ => random.Next()).Distinct().Select(value => (T)Convert.ChangeType(value, typeof(T))).ToArray();
        _keys = values[..Count];
        _missingKeys = values[Count..];
        _dictionary = new();
        _dictionaryToFill = new(Count);
        _hashSet = new();
        _hashSetToFill = new(Count);
        foreach (var key in _keys)
        {
            _dictionary.Add(key, 1);
            _hashSet.Add(key);
        }
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int Dictionary_TryGetValue()
    {
        int sum = 0;
        foreach (var key in _keys)
        {
            if (_dictionary.TryGetValue(key, out var value)) sum += value;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int Dictionary_ContainsKey_Missing()
    {
        int sum = 0;
        foreach (var key in _missingKeys)
        {
            if (_dictionary.ContainsKey(key)) sum++;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int Dictionary_GetValueRefOrNullRef()
    {
        int sum = 0;
        foreach (var key in _keys)
        {
            ref var value = ref _dictionary.GetValueRefOrNullRef(key, out var exists);
            if (exists) sum += value;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public void Dictionary_AddRemove()
    {
        ref var dictionary = ref _dictionaryToFill;
        foreach (var key in _keys)
        {
            dictionary.Add(key, 1);
        }
        foreach (var key in _keys)
        {
            dictionary.Remove(key);
        }
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int Dictionary_Foreach()
    {
        int sum = 0;
        foreach (var pair in _dictionary)
        {
            sum += pair.Value;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int HashSet_Contains()
    {
        int sum = 0;
        foreach (var key in _keys)
        {
            if (_hashSet.Contains(key)) sum++;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public void HashSet_AddRemove()
    {
        ref var hashSet = ref _hashSetToFill;
        foreach (var key in _keys)
        {
            hashSet.Add(key);
        }
        foreach (var key in _keys)
        {
            hashSet.Remove(key);
        }
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int HashSet_Foreach()
    {
        int sum = 0;
        foreach (var _ in _hashSet)
        {
            sum++;
        }
        return sum;
    }
}
