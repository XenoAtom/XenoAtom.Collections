// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

namespace XenoAtom.Collections;

/// <summary>
/// Compares two items passed by reference.
/// </summary>
/// <typeparam name="T">The type of an item.</typeparam>
public interface IComparerByRef<T>
{
    /// <summary>
    /// Checks if an item is before another one.
    /// </summary>
    /// <param name="left">The first item.</param>
    /// <param name="right">The second item.</param>
    /// <returns><c>true</c> if <paramref name="left"/> is before <paramref name="right"/>. It must be <c>false</c> if they are equal.</returns>
    bool LessThan(in T left, in T right);
}