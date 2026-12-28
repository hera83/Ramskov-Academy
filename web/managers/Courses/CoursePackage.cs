using System.IO.Compression;

namespace web.Managers.Courses;

/// <summary>Én kursusmappe i en ZIP. Stierne er relative til mappen og har altid /.</summary>
public class CoursePackage
{
    public string FolderName { get; set; } = string.Empty;
    public Dictionary<string, ZipArchiveEntry> Files { get; } = new(StringComparer.Ordinal);

    /// <summary>Stier, der findes mere end én gang, uden forskel på store og små bogstaver.</summary>
    public List<string> DuplicatePaths { get; } = [];

    /// <summary>Åbner en fil. Den kan aldrig levere mere, end ZIP-filen oplyser, så en falsk størrelse ikke kan fylde disken.</summary>
    public Stream OpenRead(string path)
    {
        var entry = Files[path];
        return new LimitedStream(entry.Open(), entry.Length);
    }

    private sealed class LimitedStream(Stream inner, long limit) : Stream
    {
        private long _read;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _read; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Count(await inner.ReadAsync(buffer, cancellationToken));

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing) inner.Dispose();
            base.Dispose(disposing);
        }

        private int Count(int read)
        {
            _read += read;
            return _read <= limit ? read : throw new InvalidDataException("Filen fylder mere, end ZIP-filen oplyser.");
        }
    }
}
