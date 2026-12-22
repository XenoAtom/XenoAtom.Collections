# XenoAtom.Collections [![ci](https://github.com/XenoAtom/XenoAtom.Collections/actions/workflows/ci.yml/badge.svg)](https://github.com/XenoAtom/XenoAtom.Collections/actions/workflows/ci.yml) [![NuGet](https://img.shields.io/nuget/v/XenoAtom.Collections.svg)](https://www.nuget.org/packages/XenoAtom.Collections/)

<img align="right" width="160px" height="160px" src="https://raw.githubusercontent.com/XenoAtom/XenoAtom.Collections/main/img/XenoAtom.Collections.png">

This .NET library offers structure-based collections optimized for high performance and minimal memory usage. It features `UnsafeList<T>`, `UnsafeDictionary<TKey, TValue>`, and `UnsafeHashSet<T>`. These collections are implemented as value types backed by a managed array (except for fixed capacity list `UnsafeList<T>.N2` ... `UnsafeList<T>.N1024`), specifically designed for performance-critical scenarios where avoiding additional memory allocations for container objects is essential.

The code has been derived from the .NET Core runtime released under the MIT license.

> These collections contains unsafe methods (prefixed by Unsafe) and should be used with caution.

## ✨ Features

- Three main collections: `UnsafeList<T>`, `UnsafeDictionary<TKey, TValue>` and `UnsafeHashSet<T>`
  - Plus fixed capacity list for efficient stack allocation:
    - `UnsafeList<T>.N2`
    - `UnsafeList<T>.N4`
    - `UnsafeList<T>.N8`
    - `UnsafeList<T>.N16`
    - `UnsafeList<T>.N32`
    - `UnsafeList<T>.N64`
    - `UnsafeList<T>.N128`
    - `UnsafeList<T>.N256`
    - `UnsafeList<T>.N512`
    - `UnsafeList<T>.N1024`
- Faster access for Dictionary and HashSet by requiring the key to be `IEquatable<TKey>`
- Struct based collections to avoid an allocation for the container and improve locality
- Proper debugger support for collections with custom `DebuggerDisplay`
- A few advanced unsafe methods to avoid checks
    - e.g `UnsafeList<T>.UnsafeSetCount`, `UnsafeList<T>.UnsafeGetRefAt`...
- A fast sort by ref via `Span<T>.SortByRef` that can inline the comparer and avoid the copy to the stack of the value being compared.
- NativeAOT compatible
- `net8.0`+ support

## 📖 Usage

In general, the API is similar to the standard collections.

> It is recommended to not expose in public APIs these unsafe collections but instead use them internally for performance-critical scenarios.

See the [user guide](https://github.com/XenoAtom/XenoAtom.Collections/blob/main/doc/readme.md) for the differences with the standard collections. Here are some examples:


- `UnsafeList<T>`
  ```c#
  // UnsafeList is a struct, but the underlying array is a managed array
  var list = new UnsafeList<int>();
  list.Add(1);
  list.Add(2);
  list.Add(3);
  list.Add(4);
  var span = list.AsSpan();
  foreach(var value in span)
  {
      Console.WriteLine(value);
  }
  ```
- `UnsafeList<T>.N4`
  ```c#
  // UnsafeList is a struct, and the underlying array is a fixed size array (on the stack)
  var list = new UnsafeList<int>.N4();
  list.Add(1);
  list.Add(2);
  list.Add(3);
  list.Add(4);
  var span = list.AsSpan();
  foreach(var value in span)
  {
      Console.WriteLine(value);
  }
  ```
- `UnsafeDictionary<TKey, TValue>`
  ```c#
  // UnsafeDictionary is a struct, but the underlying array is a managed array
  var dictionary = new UnsafeDictionary<int, string>();
  dictionary.Add(1, "One");
  dictionary.Add(2, "Two");
  dictionary.Add(3, "Three");
  dictionary.Add(4, "Four");
  foreach(var pair in dictionary)
  {
      Console.WriteLine($"{pair.Key} = {pair.Value}");
  }
  ```
- `UnsafeHashSet<T>`
  ```c#
  // UnsafeHashSet is a struct, but the underlying array is a managed array
  var hashSet = new UnsafeHashSet<int>();
  hashSet.Add(1);
  hashSet.Add(2);
  hashSet.Add(3);
  hashSet.Add(4);
  foreach(var value in hashSet)
  {
      Console.WriteLine(value);
  }
  ```

## 📊 Benchmarks

Some benchmarks are available in the `src/XenoAtom.Collections.Bench` folder. The results below are for .NET 11.0.1 on an AMD Ryzen 9 9950X with Windows 11. They vary by about 10% between runs, and more for the dictionary.

Adding 9 items to a list, after a `Clear`:

| Method | Mean | StdDev | Ratio |
|--------|-----:|-------:|------:|
| `UnsafeList<int>.Add` | 3.667 ns | 0.381 ns | 0.83 |
| `UnsafeList<int>.N16.Add` | 1.999 ns | 0.025 ns | 0.45 |
| `List<int>.Add` | 4.419 ns | 0.089 ns | 1.00 |

Adding 9 items to a dictionary, after a `Clear`, and reading them:

| Method | Mean | StdDev | Ratio |
|--------|-----:|-------:|------:|
| `UnsafeDictionary<int, int>` | 42.782 ns | 9.868 ns | 0.94 |
| `Dictionary<int, int>` | 45.698 ns | 1.668 ns | 1.00 |

Sorting structs of 16 bytes. `SortByRef` does not allocate:

| Items | Order | `SortByRef` | `Span.Sort` | Ratio | Allocated by `Span.Sort` |
|------:|-------|------------:|------------:|------:|-------------------------:|
| 3 | Reversed | 3.9 ns | 12.5 ns | 0.31 | 56 B |
| 8 | Reversed | 23.0 ns | 28.7 ns | 0.80 | 56 B |
| 16 | Reversed | 55.8 ns | 69.8 ns | 0.80 | 56 B |
| 256 | Reversed | 687.9 ns | 1230.3 ns | 0.56 | 56 B |
| 3 | Random | 3.3 ns | 11.6 ns | 0.29 | 56 B |
| 8 | Random | 17.6 ns | 24.5 ns | 0.72 | 56 B |
| 16 | Random | 38.1 ns | 56.6 ns | 0.67 | 56 B |
| 256 | Random | 1031.0 ns | 1467.2 ns | 0.70 | 56 B |

## 🪪 License

This software is released under the [BSD-2-Clause license](https://opensource.org/licenses/BSD-2-Clause). 

## 🤗 Author

Alexandre Mutel aka [XenoAtom](https://xoofx.github.io).
