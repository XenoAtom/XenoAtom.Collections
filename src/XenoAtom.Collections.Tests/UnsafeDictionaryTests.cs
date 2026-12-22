// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace XenoAtom.Collections.Tests;

[TestClass]
public class UnsafeDictionaryTests
{
    [TestMethod]
    public void TestAdd()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        Assert.IsTrue(dict.ContainsKey(1));
        Assert.AreEqual(1, dict[1]);
        Assert.AreEqual(1, dict.Count);
        
        dict.Add(2, 2);
        Assert.IsTrue(dict.ContainsKey(2));
        Assert.AreEqual(2, dict[2]);
        Assert.AreEqual(2, dict.Count);

        dict.Add(3, 3);
        Assert.IsTrue(dict.ContainsKey(3));
        Assert.AreEqual(3, dict[3]);
        Assert.AreEqual(3, dict.Count);

        dict.Add(4, 4);
        Assert.IsTrue(dict.ContainsKey(4));
        Assert.AreEqual(4, dict[4]);
        Assert.AreEqual(4, dict.Count);

        Assert.IsTrue(dict.ContainsKey(1));
        Assert.IsTrue(dict.ContainsKey(2));
        Assert.IsTrue(dict.ContainsKey(3));
        Assert.IsTrue(dict.ContainsKey(4));
    }

    [TestMethod]
    public void TestAddRemove()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        Assert.IsTrue(dict.ContainsKey(1));
        dict.Remove(1);
        Assert.IsFalse(dict.ContainsKey(1));

        Assert.AreEqual(0, dict.Count);
    }

    // Generate lots of different test cases with other methods

    [TestMethod]
    public void TestKeys()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        dict.Add(2, 2);
        dict.Add(3, 3);
        dict.Add(4, 4);

        var keys = dict.Keys;
        Assert.AreEqual(4, keys.Count);
        Assert.IsTrue(keys.Contains(1));
        Assert.IsTrue(keys.Contains(2));
        Assert.IsTrue(keys.Contains(3));
        Assert.IsTrue(keys.Contains(4));
    }

    [TestMethod]
    public void TestValues()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 5);
        dict.Add(2, 6);
        dict.Add(3, 7);
        dict.Add(4, 8);

        var values = dict.Values;
        Assert.AreEqual(4, values.Count);
        Assert.IsTrue(values.Contains(5));
        Assert.IsTrue(values.Contains(6));
        Assert.IsTrue(values.Contains(7));
        Assert.IsTrue(values.Contains(8));
    }

    [TestMethod]
    public void TestClear()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        dict.Add(2, 2);
        dict.Add(3, 3);
        dict.Add(4, 4);

        Assert.AreEqual(4, dict.Count);
        dict.Clear();
        Assert.AreEqual(0, dict.Count);
    }

    [TestMethod]
    public void TestTryGetValue()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        dict.Add(2, 2);
        dict.Add(3, 3);
        dict.Add(4, 4);

        Assert.IsTrue(dict.TryGetValue(1, out var value));
        Assert.AreEqual(1, value);

        Assert.IsTrue(dict.TryGetValue(2, out value));
        Assert.AreEqual(2, value);

        Assert.IsTrue(dict.TryGetValue(3, out value));
        Assert.AreEqual(3, value);

        Assert.IsTrue(dict.TryGetValue(4, out value));
        Assert.AreEqual(4, value);

        Assert.IsFalse(dict.TryGetValue(5, out _));
    }

    [TestMethod]
    public void TestContainsKey()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        dict.Add(2, 2);
        dict.Add(3, 3);
        dict.Add(4, 4);

        Assert.IsTrue(dict.ContainsKey(1));
        Assert.IsTrue(dict.ContainsKey(2));
        Assert.IsTrue(dict.ContainsKey(3));
        Assert.IsTrue(dict.ContainsKey(4));
        Assert.IsFalse(dict.ContainsKey(5));
    }

    [TestMethod]
    public void TestAddByRef()
    {
        var dict = new UnsafeDictionary<int, int>();
        dict.Add(1, 1);
        dict.Add(2, 2);
        dict.Add(3, 3);
        dict.Add(4, 4);

        ref var value = ref dict.GetValueRefOrAddDefault(5, out bool exists);
        Assert.IsFalse(exists);
        value = 6;
        Assert.IsTrue(dict.ContainsKey(5));
        Assert.AreEqual(6, dict[5]);


        ref var nullRef = ref dict.GetValueRefOrNullRef(6, out exists);
        Assert.IsFalse(exists);
        Assert.IsTrue(Unsafe.IsNullRef(ref nullRef));
    }

    [TestMethod]
    public void TestLookupDoesNotAllocate()
    {
        var dict = new UnsafeDictionary<int, int>();
        ref var nullRef = ref dict.GetValueRefOrNullRef(1, out var exists);
        Assert.IsFalse(exists);
        Assert.IsTrue(Unsafe.IsNullRef(ref nullRef));
        Assert.IsFalse(dict.ContainsKey(1));
        Assert.IsFalse(dict.TryGetValue(1, out _));
        Assert.IsFalse(dict.Remove(1));
        // EnsureCapacity(0) returns the current capacity
        Assert.AreEqual(0, dict.EnsureCapacity(0));

        dict.Add(1, 2);
        ref var value = ref dict.GetValueRefOrNullRef(1, out exists);
        Assert.IsTrue(exists);
        value++;
        Assert.AreEqual(3, dict[1]);
    }

    [TestMethod]
    public void TestExceptions()
    {
        var dict = new UnsafeDictionary<string, int>() { { "1", 1 } };
        Assert.ThrowsExactly<ArgumentException>(() => dict.Add("1", 2));
        Assert.IsFalse(dict.TryAdd("1", 2));
        Assert.ThrowsExactly<KeyNotFoundException>(() => dict["2"]);
        Assert.ThrowsExactly<ArgumentNullException>(() => dict.Add(null!, 2));
        Assert.ThrowsExactly<ArgumentNullException>(() => dict.ContainsKey(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => dict.Remove(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => { dict.GetValueRefOrNullRef(null!, out _); });
        Assert.ThrowsExactly<ArgumentNullException>(() => { dict.GetValueRefOrAddDefault(null!, out _); });
        Assert.AreEqual(1, dict["1"]);
    }

    [TestMethod]
    public void TestKeysContainsNull()
    {
        var keys = new UnsafeDictionary<string, int>().Keys;
        Assert.AreEqual("item", Assert.ThrowsExactly<ArgumentNullException>(() => keys.Contains(null!)).ParamName);
    }

    [TestMethod]
    public void TestSameAsDictionaryWithInt() => CheckSameAsDictionary(i => i * 7919 - 1000, i => i);

    [TestMethod]
    public void TestSameAsDictionaryWithString() => CheckSameAsDictionary(i => i.ToString(), i => i.ToString());

    [TestMethod]
    public void TestSameAsDictionaryWithStructWithReference() => CheckSameAsDictionary(i => (i, i.ToString()), i => (i.ToString(), i));

    // Applies the same random operations to the dictionary of the .NET runtime
    private static void CheckSameAsDictionary<TKey, TValue>(Func<int, TKey> getKey, Func<int, TValue> getValue) where TKey : IEquatable<TKey>
    {
        var random = new Random(0);
        var expected = new Dictionary<TKey, TValue>();
        var dict = new UnsafeDictionary<TKey, TValue>();

        for (int i = 0; i < 20000; i++)
        {
            // Grows and shrinks
            var key = getKey(random.Next((i / 1000 % 2) == 0 ? 1000 : 50));
            var value = getValue(random.Next(1000));
            switch (random.Next(8))
            {
                case 0:
                case 1:
                    Assert.AreEqual(expected.TryAdd(key, value), dict.TryAdd(key, value));
                    break;
                case 2:
                    expected[key] = value;
                    dict[key] = value;
                    break;
                case 3:
                    ref var expectedRef = ref CollectionsMarshal.GetValueRefOrAddDefault(expected, key, out var expectedExists);
                    ref var valueRef = ref dict.GetValueRefOrAddDefault(key, out var exists);
                    Assert.AreEqual(expectedExists, exists);
                    Assert.AreEqual(expectedRef, valueRef);
                    expectedRef = value;
                    valueRef = value;
                    break;
                case 4:
                    Assert.AreEqual(expected.Remove(key), dict.Remove(key));
                    break;
                case 5:
                    Assert.AreEqual(expected.Remove(key, out var expectedValue), dict.Remove(key, out var removedValue));
                    Assert.AreEqual(expectedValue, removedValue);
                    break;
                case 6:
                    Assert.AreEqual(expected.TryGetValue(key, out expectedValue), dict.TryGetValue(key, out var actualValue));
                    Assert.AreEqual(expectedValue, actualValue);
                    Assert.AreEqual(expected.ContainsKey(key), dict.ContainsKey(key));
                    break;
                default:
                    if (random.Next(50) == 0) dict.TrimExcess();
                    if (random.Next(50) == 0) dict.EnsureCapacity(random.Next(3000));
                    if (random.Next(500) == 0)
                    {
                        expected.Clear();
                        dict.Clear();
                    }
                    break;
            }
            Assert.AreEqual(expected.Count, dict.Count);
        }

        Assert.IsTrue(dict.Count > 0);
        foreach (var pair in expected)
        {
            Assert.AreEqual(pair.Value, dict[pair.Key]);
        }
        CollectionAssert.AreEquivalent(expected.ToArray(), dict.ToArray());
        CollectionAssert.AreEquivalent(expected.Keys.ToArray(), dict.Keys.ToArray());
        CollectionAssert.AreEquivalent(expected.Values.ToArray(), dict.Values.ToArray());
        CollectionAssert.AreEquivalent(expected.ToArray(), new UnsafeDictionary<TKey, TValue>((IDictionary<TKey, TValue>)expected).ToArray());
    }
}
