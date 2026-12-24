using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using SAUYMT.Application.Abstractions;

namespace SAUYMT.Infrastructure.Files;

public sealed partial class LocalFileStorage : IFileStorage
{
    private readonly string root;
    public LocalFileStorage(IHostEnvironment environment)
    {
        root = Path.Combine(environment.ContentRootPath, "App_Data", "uploads");
        Directory.CreateDirectory(root);
    }
    public async Task<string> StoreAsync(Stream content, string extension, CancellationToken ct = default)
    {
        if (extension is not ".pdf" and not ".png" and not ".jpg") throw new InvalidOperationException("Unsupported extension.");
        var key = Guid.NewGuid().ToString("N") + extension;
        try
        {
            await using var output = new FileStream(Resolve(key), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var buffer = new byte[81920]; long total = 0; int read;
            while ((read = await content.ReadAsync(buffer, ct)) != 0)
            {
                total += read;
                if (total > 10 * 1024 * 1024) throw new InvalidOperationException("Dosya 10 MB sınırını aşıyor.");
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
            }
        }
        catch { File.Delete(Resolve(key)); throw; }
        return key;
    }
    public Task<Stream> OpenAsync(string key, CancellationToken ct = default) => Task.FromResult<Stream>(File.OpenRead(Resolve(key)));
    public Task DeleteAsync(string key, CancellationToken ct = default) { File.Delete(Resolve(key)); return Task.CompletedTask; }
    private string Resolve(string key)
    {
        if (!KeyPattern().IsMatch(key)) throw new InvalidOperationException("Invalid storage key.");
        return Path.Combine(root, key);
    }
    [GeneratedRegex("^[a-f0-9]{32}\\.(pdf|png|jpg)$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
