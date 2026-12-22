// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace XenoAtom.Collections;

/// <summary>
/// A key of a dictionary or of a set that compares objects by reference.
/// </summary>
/// <typeparam name="T">The type of the object.</typeparam>
/// <param name="Value">The object.</param>
[DebuggerDisplay("{Value,nq}")]
public readonly record struct ReferenceEqualityKey<T>(T Value) where T: class
{
    /// <inheritdoc />
    public bool Equals(ReferenceEqualityKey<T> other) => ReferenceEquals(Value, other.Value);

    /// <inheritdoc />
    public override int GetHashCode() => RuntimeHelpers.GetHashCode(Value);

    /// <summary>
    /// Converts an object to a key.
    /// </summary>
    /// <param name="value">The object.</param>
    public static implicit operator ReferenceEqualityKey<T>(T value) => new(value);
}


