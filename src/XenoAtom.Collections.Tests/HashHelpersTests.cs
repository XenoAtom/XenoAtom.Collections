// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

namespace XenoAtom.Collections.Tests;

[TestClass]
public class HashHelpersTests
{
    // The maximum capacity needs too much memory to be tested with a collection
    [TestMethod]
    [DataRow(0, 3)]
    [DataRow(3, 7)]
    [DataRow(1 << 30, HashHelpers.MaxPrimeArrayLength)]
    [DataRow(HashHelpers.MaxPrimeArrayLength - 1, HashHelpers.MaxPrimeArrayLength)]
    public void TestExpandPrime(int oldSize, int expectedSize) => Assert.AreEqual(expectedSize, HashHelpers.ExpandPrime(oldSize));

    [TestMethod]
    [DataRow(HashHelpers.MaxPrimeArrayLength)]
    [DataRow(int.MaxValue)]
    public void TestExpandPrimeAtMaximumCapacity(int oldSize) => Assert.ThrowsExactly<InvalidOperationException>(() => HashHelpers.ExpandPrime(oldSize));
}
