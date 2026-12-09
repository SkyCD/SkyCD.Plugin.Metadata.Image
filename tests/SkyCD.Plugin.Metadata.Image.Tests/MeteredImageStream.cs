using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SkyCD.Plugin.Metadata.Image.Tests;

internal sealed class MeteredImageStream(byte[] bytes, long budget = long.MaxValue) : MemoryStream(bytes, writable: false)
{
    public long ChargedBytes { get; private set; }

    public int ReadCount { get; private set; }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (count > budget - ChargedBytes)
            throw new InvalidOperationException("The read budget is exhausted.");

        ReadCount++;
        ChargedBytes += count;
        return base.Read(buffer, offset, count);
    }

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Read(buffer.Span));
    }
}
