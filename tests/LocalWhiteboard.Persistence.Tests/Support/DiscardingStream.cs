namespace LocalWhiteboard.Persistence.Tests.Support;

/// <summary>A stream that throws away what is written to it, counting the bytes and how they arrived.</summary>
internal sealed class DiscardingStream : Stream
{
    public long TotalBytes { get; private set; }

    public int WriteCount { get; private set; }

    public int LargestWrite { get; private set; }

    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => true;

    public override long Length => TotalBytes;

    public override long Position
    {
        get => TotalBytes;
        set => throw new NotSupportedException();
    }

    public override void Write(byte[] bytes, int offset, int count) => Write(bytes.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> bytes)
    {
        TotalBytes += bytes.Length;
        WriteCount++;
        LargestWrite = Math.Max(LargestWrite, bytes.Length);
    }

    public override void Flush()
    {
    }

    public override int Read(byte[] bytes, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();
}
