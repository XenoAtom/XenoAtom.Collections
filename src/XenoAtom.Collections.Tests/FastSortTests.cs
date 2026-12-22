// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace XenoAtom.Collections.Tests;


[TestClass]
public class FastSortTests
{
    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(8)]
    [DataRow(15)]
    [DataRow(16)]
    [DataRow(17)]
    [DataRow(256)]
    [DataRow(512)]
    [DataRow(64 * 1024)]
    public void TestSort(int size)
    {
        // Reverse order
        {
            var data = Enumerable.Range(0, size).Select(i => new Item(1024.0f - i, i)).ToArray();
            var copy = data.ToArray();
            AssertSort(data, copy);
        }

        // Random order with multiple seed
        for (int j = 0; j < 10; j++)
        {
            var random = new Random(j);
            var data = Enumerable.Range(0, size).Select(i => new Item(random.NextSingle(), i)).ToArray();
            var copy = data.ToArray();
            AssertSort(data, copy);
        }

        static void AssertSort(Item[] data, Item[] copy)
        {
            var span = data.AsSpan();
            span.SortByRef(new ItemComparer());
            var result1 = span.ToArray();

            copy.AsSpan().CopyTo(data);
            span.Sort((IComparer<Item>)new ItemComparer());
            var result2 = span.ToArray();

            if (data.Length < 32)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    Console.WriteLine($"[{i}] {result1[i]} <---> {result2[i]} (Original: {copy[i]})");
                }
            }

            // The sorts are not stable: the items with the same priority can be in a different order
            CollectionAssert.AreEqual(result2.Select(item => item.Priority1).ToArray(), result1.Select(item => item.Priority1).ToArray());
            CollectionAssert.AreEqual(result2.OrderBy(item => item.Index).ToArray(), result1.OrderBy(item => item.Index).ToArray());
        }
    }

    [TestMethod]
    [DataRow(17)]
    [DataRow(64)]
    [DataRow(1000)]
    public void TestSortWithInvalidComparerStaysInTheSpan(int size)
    {
        // LessThan must return false for equal items. An invalid comparer gives an undefined order, but must not access the memory outside of the span.
        var data = new int[size * 3];
        for (int seed = 0; seed < 10; seed++)
        {
            var random = new Random(seed);
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = i < size || i >= size * 2 ? (seed & 1) * 1000 : random.Next(seed + 1);
            }
            var expected = data.ToArray();

            data.AsSpan(size, size).SortByRef(new LessThanOrEqualComparer());
            AssertSameItems();
            data.AsSpan(size, size).SortByRef(new AlwaysTrueComparer());
            AssertSameItems();

            void AssertSameItems()
            {
                CollectionAssert.AreEqual(expected[..size], data[..size]);
                CollectionAssert.AreEqual(expected[(size * 2)..], data[(size * 2)..]);
                CollectionAssert.AreEquivalent(expected[size..(size * 2)], data[size..(size * 2)]);
            }
        }
    }

    [TestMethod]
    public void TestSortWithNaN()
    {
        var data = new float[1000];
        var random = new Random(0);
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = random.Next(4) == 0 ? float.NaN : random.NextSingle();
        }
        var expected = data.ToArray();
        Array.Sort(expected);
        data.AsSpan().Sort();
        CollectionAssert.AreEqual(expected, data);
    }

    [TestMethod]
    public void TestSortFallbackToHeapSort()
    {
        // An adversary comparer (M. D. McIlroy, "A Killer Adversary for Quicksort") decides the values while the sort runs
        // so that each partition is as unbalanced as possible, until the sort switches to the heap sort.
        const int count = 2000;
        var adversary = new Adversary(count);
        var indices = Enumerable.Range(0, count).ToArray();
        indices.AsSpan().SortByRef(new AdversaryComparer(adversary));

        // The same values again, frozen
        var values = adversary.Values.ToArray();
        var expected = values.ToArray();
        Array.Sort(expected);
        values.AsSpan().Sort();
        CollectionAssert.AreEqual(expected, values);
        CollectionAssert.AreEqual(expected, indices.Select(i => adversary.Values[i]).ToArray());
        // A quadratic sort needs about count * count / 4 comparisons
        Assert.IsTrue(adversary.ComparisonCount < count * 100, $"{adversary.ComparisonCount} comparisons");
    }

    private class Adversary(int count)
    {
        private readonly int _gas = count;
        private int _solidCount;
        private int _candidate;

        public int[] Values { get; } = Enumerable.Repeat(count, count).ToArray();

        public int ComparisonCount { get; private set; }

        public bool LessThan(int left, int right)
        {
            ComparisonCount++;
            if (Values[left] == _gas && Values[right] == _gas)
            {
                Values[left == _candidate ? left : right] = _solidCount++;
            }
            if (Values[left] == _gas) _candidate = left;
            else if (Values[right] == _gas) _candidate = right;
            return Values[left] < Values[right];
        }
    }

    private readonly struct AdversaryComparer(Adversary adversary) : IComparerByRef<int>
    {
        public bool LessThan(in int left, in int right) => adversary.LessThan(left, right);
    }

    private readonly struct LessThanOrEqualComparer : IComparerByRef<int>
    {
        public bool LessThan(in int left, in int right) => left <= right;
    }

    private readonly struct AlwaysTrueComparer : IComparerByRef<int>
    {
        public bool LessThan(in int left, in int right) => true;
    }

    public struct Item
    {
        public Item(float priority1, int index)
        {
            Priority1 = priority1;
            Index = index;
        }

        public float Priority1;

        public int Index;

        public override string ToString() => $"({Priority1}, {Index})";
    }

    private readonly struct ItemComparer : IComparerByRef<Item>, IComparer<Item>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool LessThan(in Item left, in Item right) => left.Priority1 < right.Priority1;

        public int Compare(Item x, Item y) => x.Priority1.CompareTo(y.Priority1);
    }
}
