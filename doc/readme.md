# XenoAtom.Collections User Guide

The collections of this library have an API similar to the collections of .NET. This guide describes what is different.

## The collections are structs

`UnsafeList<T>`, `UnsafeDictionary<TKey, TValue>` and `UnsafeHashSet<T>` are mutable structs that hold a managed array. A copy of the struct shares the array but has its own count, so using both the original and the copy corrupts them: a lookup in a dictionary might even never end.

- Store them in fields that are not `readonly`, and pass them by `ref`.
- Create them with `new()`. A `default` list has no array and can't be used.
- Use `Clone()` to get an independent copy of a list.
- Prefer not to expose them in a public API.

## References to items

The indexer of the list, `Peek`, `UnsafeGetRefAt`, `UnsafeGetOrCreate`, `UnsafeFirstRef`, `UnsafeGetBatch`, `AsSpan`, and the `GetValueRef...` methods of the dictionary give access to the items without copying them. Don't use such a reference or span after an operation that adds or removes items or changes the capacity: it can point to a previous array.

```c#
var list = new UnsafeList<int>();
list.Add(1);
list[0]++; // The indexer returns a reference
```

## Lists

`UnsafeList<T>` doubles its capacity when it is full, and never reduces it. The lists with a fixed capacity, `UnsafeList<T>.N2` to `UnsafeList<T>.N1024`, contain their items without an array: adding an item to a full list throws an `InvalidOperationException`.

`Clear`, `RemoveAt`, `RemoveAtAndGet`, `RemoveLast` and `Pop` clear the removed items only if `T` is or contains a reference.

### Unsafe methods

Only the methods prefixed by `Unsafe` skip checks:

| Method | What it does | What the caller must guarantee |
|--------|--------------|--------------------------------|
| `UnsafeGetRefAt(index)` | Returns a reference to an item without checking the index. | The index is valid. |
| `UnsafeFirstRef` | Returns a reference to the first item. | The list is not empty. |
| `UnsafeSetCount(count)` | Changes the count, and grows the capacity if necessary. It neither initializes the added items nor clears the removed ones. | The count is not negative and, for a fixed capacity, not greater than the capacity. |
| `UnsafeGetBatch(additionalCount, marginCount)` | Adds `additionalCount` items, with room for `marginCount` more after them, and returns a reference to the first one. The items can contain old values. | The counts are not negative, and the total fits in an array. |
| `UnsafeGetOrCreate(index)` | Returns a reference to an item. If the index is after the last item, adds items up to this index: all of them have the default value. | An index that is negative or too large throws an `ArgumentOutOfRangeException`. |

## Sort by reference

`SortByRef` takes a comparer that receives the items by reference and that the JIT can inline. The sort is not stable.

`LessThan` must return `false` for equal items: use `<`, not `<=`. With an invalid comparer the order is undefined, but the sort never accesses the memory outside of the span. If the comparer throws an exception, the span can contain an item twice and miss another one.

```c#
struct Item
{
    public float Priority;
    public int Index;
}

readonly struct ItemComparer : IComparerByRef<Item>
{
    public bool LessThan(in Item left, in Item right) => left.Priority < right.Priority;
}

items.AsSpan().SortByRef(new ItemComparer());
```

## Dictionary and hash set

The keys of a dictionary and the items of a hash set must implement `IEquatable<T>`. They must not be null: the methods that find, add or remove one throw an `ArgumentNullException`. To compare objects by reference, use `ReferenceEqualityKey<T>` as their type.

- `GetValueRefOrNullRef` finds a value and never adds it: check `exists` before using the reference.
- `GetValueRefOrAddDefault` finds a value, or adds the key with a default value.
