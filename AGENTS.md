# XenoAtom.Collections

Struct-based collections for .NET (`UnsafeList<T>`, `UnsafeDictionary<TKey, TValue>`, `UnsafeHashSet<T>`) with high performance and low memory usage.

Paths/commands below are relative to this directory.

## Orientation

- Library: `src/XenoAtom.Collections/`
- Tests: `src/XenoAtom.Collections.Tests/` (MSTest)
- Benchmarks: `src/XenoAtom.Collections.Bench/` (BenchmarkDotNet)
- Generated code: `*.gen.cs` files come from the T4 template (`*.gen.tt`) next to them. Change the template and the generated file together.
- Docs to keep in sync with behavior: `readme.md` and the docs under `doc/` (e.g., `doc/**/*.md`)

## Build & Test

```sh
# from the project root (this folder)
cd src
dotnet build -c Release
dotnet test -c Release
```

All tests must pass and docs must be updated before submitting.

## Contribution Rules (Do/Don't)

- Keep diffs focused; avoid drive-by refactors/formatting and unnecessary dependencies.
- Follow existing patterns and naming; prefer clarity over cleverness.
- New/changed behavior requires tests; bug fix = regression test first, then fix.
- All public APIs require XML docs (avoid CS1591) and should document thrown exceptions.

## C# Conventions (Project Defaults)

- Naming: `PascalCase` public/types/namespaces, `camelCase` locals/params, `_camelCase` private fields, `I*` interfaces.
- Style: file-scoped namespaces; `using` outside namespace (`System` first); `var` when the type is obvious.
- Nullability: enabled — respect annotations; use `ArgumentNullException.ThrowIfNull()`; prefer `is null`/`is not null`; don't suppress warnings without a justification comment.
- Exceptions: validate inputs early; throw specific exceptions (e.g., `ArgumentException`/`ArgumentNullException`) with meaningful messages. On hot paths, throw through `ThrowHelper` so that the caller stays small and can be inlined.

## Unsafe Code

- The collections are mutable structs: never copy them by accident (`readonly` fields, `in` parameters, captured values).
- Only methods prefixed by `Unsafe` may skip checks. Their XML docs state what the caller must guarantee.
- Clear the slots of removed items when `T` is or contains a reference, so that the collection does not keep objects alive.
- Test with value types, reference types and structs that contain references: they take different paths.

## Performance / AOT / Trimming

- Performance is the purpose of this library: back a change of a hot path with a benchmark before and after, and check the machine code (`DOTNET_JitDisasm` or the disassembly diagnoser of BenchmarkDotNet).
- Growth must stay amortized, and an operation that fits in the current capacity must not allocate.
- Keep the fast path small and move the growth and the exceptions out of line (`[MethodImpl(MethodImplOptions.NoInlining)]`).
- Keep code AOT/trimmer-friendly: avoid reflection.

## API Design

- Follow .NET guidelines; keep APIs small and hard to misuse.
- The package is stable and used by other `XenoAtom` libraries: keep source and binary compatibility within a major version.
- Prefer overloads over optional parameters (binary compatibility); consider `Try*` methods alongside throwing versions.
- Mark APIs `[Obsolete("message", error: false)]` before removal.

## Git / Pre-Submit

- Commits: commit after each self-contained logical step; imperative subject, < 72 chars; one logical change per commit; reference issues when relevant; don't delete unrelated local files.
- Commit subjects must start with a dotnet-releaser autolabel prefix: `Breaking Change`, `Add`, `Fix`/`Bugfix`, `Enhance`/`Refactor`, `Improve Perf`, `Add`/`Improve`/`Fix`/`Update` followed by `ci`/`doc`/`test`/`example`/`translation`/`accessibility`, or `Update Depend...`/`Bump <dependency>` for dependencies. Put any GitHub issue reference at the end in parentheses, e.g. `Fix parser error (#18)`.
- Checklist: each self-contained step is committed; build+tests pass; docs updated if behavior changed; public APIs have XML docs; changes covered by unit tests.

## Local References

- Other `XenoAtom` libraries can be available locally at `..` for code inspection. `../XenoAtom.Allocators/` is a user of this library: its TLSF allocator keeps its chunks and blocks in `UnsafeList<T>`.
