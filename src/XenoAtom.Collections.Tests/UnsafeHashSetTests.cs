// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System.Collections;

namespace XenoAtom.Collections.Tests;

[TestClass]
public class UnsafeHashSetTests
{
    [TestMethod]
    public void TestAdd()
    {
        var set = new UnsafeHashSet<int>();
        Assert.IsTrue(set.Add(1));
        Assert.IsFalse(set.Add(1));
        Assert.IsTrue(set.Contains(1));
        Assert.IsFalse(set.Contains(2));
    }

    [TestMethod]
    public void TestAddRemove()
    {
        var set = new UnsafeHashSet<int>();
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
    }

    [TestMethod]
    public void TestAddRemoveAdd()
    {
        var set = new UnsafeHashSet<int>();
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
    }

    [TestMethod]
    public void TestAddRemoveAddRemove()
    {
        var set = new UnsafeHashSet<int>();
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
    }

    [TestMethod]
    public void TestAddRemoveAddRemoveAdd()
    {
        var set = new UnsafeHashSet<int>();
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
    }

    [TestMethod]
    public void TestAddRemoveAddRemoveAddRemove()
    {
        var set = new UnsafeHashSet<int>();
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
        set.Add(1);
        Assert.IsTrue(set.Contains(1));
        set.Remove(1);
        Assert.IsFalse(set.Contains(1));
    }

    [TestMethod]
    public void TestMultipleAdds()
    {
        var set = new UnsafeHashSet<int>();
        for (int i = 0; i < 1000; i++)
        {
            Assert.IsTrue(set.Add(i));
            Assert.IsFalse(set.Add(i));
            Assert.IsTrue(set.Contains(i));
        }
        Assert.AreEqual(1000, set.Count);
    }

    [TestMethod]
    public void TestNullItemInNewSet()
    {
        var set = new UnsafeHashSet<string>();
        CheckNullItem(ref set);
        Assert.AreEqual(0, set.EnsureCapacity(0), "The storage must not be allocated");
    }

    [TestMethod]
    public void TestNullItemInUsedSet()
    {
        var set = new UnsafeHashSet<string>();
        set.Add("a");
        set.Add("b");
        set.Remove("b"); // The free slot is not the first one
        CheckNullItem(ref set);

        // The buckets, the entries and the free list are still valid
        CollectionAssert.AreEqual(new[] { "a" }, set.ToArray());
        Assert.IsTrue(set.Contains("a"));
        Assert.IsFalse(set.Add("a"));
        Assert.IsTrue(set.Add("c"));
        CollectionAssert.AreEqual(new[] { "a", "c" }, set.ToArray());
        Assert.IsTrue(set.Remove("a"));
        CollectionAssert.AreEqual(new[] { "c" }, set.ToArray());

        set.Clear();
        CheckNullItem(ref set);
    }

    private static void CheckNullItem(ref UnsafeHashSet<string> set)
    {
        var count = set.Count;
        CheckThrows("item", ref set, static (ref UnsafeHashSet<string> s) => s.Contains(null!));
        CheckThrows("equalValue", ref set, static (ref UnsafeHashSet<string> s) => s.TryGetValue(null!, out _));
        CheckThrows("item", ref set, static (ref UnsafeHashSet<string> s) => s.Add(null!));
        CheckThrows("item", ref set, static (ref UnsafeHashSet<string> s) => s.Remove(null!));
        Assert.AreEqual(count, set.Count);
    }

    private delegate bool SetFunc(ref UnsafeHashSet<string> set);

    // A lambda can't capture a ref parameter, so Assert.ThrowsExactly can't be used
    private static void CheckThrows(string paramName, ref UnsafeHashSet<string> set, SetFunc func)
    {
        try
        {
            func(ref set);
        }
        catch (ArgumentNullException ex)
        {
            Assert.AreEqual(paramName, ex.ParamName);
            return;
        }

        Assert.Fail($"ArgumentNullException expected for {paramName}");
    }

    [TestMethod]
    public void TestNullItemWithInterface()
    {
        ICollection<string> set = new UnsafeHashSet<string>();
        Assert.AreEqual("item", Assert.ThrowsExactly<ArgumentNullException>(() => set.Add(null!)).ParamName);
        Assert.AreEqual("item", Assert.ThrowsExactly<ArgumentNullException>(() => set.Contains(null!)).ParamName);
        Assert.AreEqual("item", Assert.ThrowsExactly<ArgumentNullException>(() => set.Remove(null!)).ParamName);
        Assert.AreEqual(0, set.Count);
        Assert.AreEqual(0, ((UnsafeHashSet<string>)set).EnsureCapacity(0), "The storage must not be allocated");
    }

    [TestMethod]
    public void TestStructWithNullReference()
    {
        // Only the item itself can't be null
        var set = new UnsafeHashSet<ReferenceEqualityKey<string>>();
        Assert.IsFalse(set.Contains(default));
        Assert.IsTrue(set.Add(default));
        Assert.IsTrue(set.Contains(default));
        Assert.IsTrue(set.TryGetValue(default, out _));
        Assert.IsTrue(set.Remove(default));
        Assert.AreEqual(0, set.Count);
    }

    [TestMethod]
    public void TestRemoveWhereWithPredicateThatChangesTheSet()
    {
        var set = new UnsafeHashSet<int>();
        for (int i = 0; i < 3; i++) set.Add(i);

        // Grows the storage
        Assert.AreEqual(1, set.RemoveWhere(item =>
        {
            for (int i = 3; i < 100; i++) set.Add(i);
            return item == 1;
        }));
        Assert.AreEqual(99, set.Count);
        Assert.IsFalse(set.Contains(1));

        // Reduces the storage
        set.RemoveWhere(item =>
        {
            for (int i = 10; i < 100; i++) set.Remove(i);
            set.TrimExcess();
            return false;
        });
        Assert.AreEqual(9, set.Count);

        Assert.AreEqual(0, set.RemoveWhere(item =>
        {
            set.Clear();
            return true;
        }));
        Assert.AreEqual(0, set.Count);
    }

    [TestMethod]
    public void TestSameAsHashSetWithInt() => CheckSameAsHashSet(i => i * 7919 - 1000);

    [TestMethod]
    public void TestSameAsHashSetWithString() => CheckSameAsHashSet(i => i.ToString());

    [TestMethod]
    public void TestSameAsHashSetWithStructWithReference() => CheckSameAsHashSet(i => (i, i.ToString()));

    // Applies the same random operations to the hash set of the .NET runtime
    private static void CheckSameAsHashSet<T>(Func<int, T> getItem) where T : IEquatable<T>
    {
        var random = new Random(0);
        var expected = new HashSet<T>();
        var set = new UnsafeHashSet<T>();

        for (int i = 0; i < 20000; i++)
        {
            // Grows and shrinks
            var item = getItem(random.Next((i / 1000 % 2) == 0 ? 1000 : 50));
            switch (random.Next(6))
            {
                case 0:
                case 1:
                    Assert.AreEqual(expected.Add(item), set.Add(item));
                    break;
                case 2:
                    Assert.AreEqual(expected.Remove(item), set.Remove(item));
                    break;
                case 3:
                    Assert.AreEqual(expected.Contains(item), set.Contains(item));
                    break;
                case 4:
                    Assert.AreEqual(expected.TryGetValue(item, out var expectedItem), set.TryGetValue(item, out var actualItem));
                    Assert.AreEqual(expectedItem, actualItem);
                    break;
                default:
                    if (random.Next(50) == 0) set.TrimExcess();
                    if (random.Next(50) == 0) set.EnsureCapacity(random.Next(3000));
                    if (random.Next(50) == 0)
                    {
                        Predicate<T> match = value => (value.GetHashCode() & 3) == 0;
                        Assert.AreEqual(expected.RemoveWhere(match), set.RemoveWhere(match));
                    }
                    if (random.Next(500) == 0)
                    {
                        expected.Clear();
                        set.Clear();
                    }
                    break;
            }
            Assert.AreEqual(expected.Count, set.Count);
        }

        Assert.IsTrue(set.Count > 0);
        var array = new T[set.Count];
        set.CopyTo(array);
        CollectionAssert.AreEquivalent(expected.ToArray(), array);
        CollectionAssert.AreEquivalent(expected.ToArray(), set.ToArray());
    }
}
