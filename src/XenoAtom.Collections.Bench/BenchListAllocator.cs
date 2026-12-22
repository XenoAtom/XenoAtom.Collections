// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;

namespace XenoAtom.Collections.Bench;

/// <summary>
/// The operations of a list used by an allocator such as XenoAtom.Allocators: a list of large structs (chunks) and a list of arrays (blocks).
/// </summary>
[MemoryDiagnoser]
public class BenchListAllocator
{
    private const int ChunkCount = 12; // UnsafeGetOrCreate of 1.2.0 doubles the capacity for each new item, so this can't be larger

    private UnsafeList<Chunk> _chunks = new(ChunkCount);
    private UnsafeList<Chunk> _filledChunks = new(ChunkCount);
    private UnsafeList<int[]> _blocks = new(ChunkCount);

    public BenchListAllocator()
    {
        for (int i = 0; i < ChunkCount; i++)
        {
            _filledChunks.Add(new Chunk() { Id = (ulong)i });
            _blocks.Add([i]);
        }
    }

    [Benchmark(OperationsPerInvoke = ChunkCount)]
    public void GetOrCreate_New()
    {
        var chunks = new UnsafeList<Chunk>();
        for (int i = 0; i < ChunkCount; i++)
        {
            chunks.UnsafeGetOrCreate(i).Id = (ulong)i;
        }
        _chunks = chunks;
    }

    [Benchmark(OperationsPerInvoke = ChunkCount)]
    public ulong GetOrCreate_Existing()
    {
        ref var chunks = ref _filledChunks;
        ulong sum = 0;
        for (int i = 0; i < ChunkCount; i++)
        {
            sum += chunks.UnsafeGetOrCreate(i).Id;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = ChunkCount)]
    public ulong UnsafeGetRefAt()
    {
        ref var chunks = ref _filledChunks;
        ulong sum = 0;
        for (int i = 0; i < ChunkCount; i++)
        {
            sum += chunks.UnsafeGetRefAt(i).Id;
        }
        return sum;
    }

    [Benchmark(OperationsPerInvoke = ChunkCount)]
    public int UnsafeGetRefAt_Array()
    {
        ref var blocks = ref _blocks;
        int sum = 0;
        for (int i = 0; i < ChunkCount; i++)
        {
            sum += blocks.UnsafeGetRefAt(i)[0];
        }
        return sum;
    }

    [Benchmark]
    public int AddAndGrow_1000()
    {
        var chunks = new UnsafeList<Chunk>();
        for (int i = 0; i < 1000; i++)
        {
            chunks.Add(new Chunk() { Id = (ulong)i });
        }
        return chunks.Count;
    }

    [Benchmark]
    public int AddByRefAndGrow_1000()
    {
        var chunks = new UnsafeList<Chunk>();
        var chunk = new Chunk();
        for (int i = 0; i < 1000; i++)
        {
            chunk.Id = (ulong)i;
            chunks.AddByRef(chunk);
        }
        return chunks.Count;
    }

    /// <summary>
    /// Same size and kind of fields (no references) as the chunk of the TLSF allocator of XenoAtom.Allocators.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Size = 40)]
    private struct Chunk
    {
        public ulong Id;
    }
}
