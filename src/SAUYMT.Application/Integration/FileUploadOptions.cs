namespace SAUYMT.Application.Integration;

public sealed class FileUploadOptions
{
    public int VideoMaxMegabytes { get; set; } = 64;
    public long VideoLimit => Math.Clamp(VideoMaxMegabytes, 1, 100) * 1024L * 1024L;
}
