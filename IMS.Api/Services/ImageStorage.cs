namespace IMS.Api.Services;

public interface IImageStorage
{
    Task<string> SaveAsync(Stream content, string originalFileName);
    Task<string> SaveBytesAsync(byte[] content, string extension);
    Stream? Open(string storedFileName);
    void Delete(string storedFileName);
}

public class LocalImageStorage : IImageStorage
{
    private readonly string _root;

    public LocalImageStorage(IConfiguration config, IWebHostEnvironment env)
    {
        var configured = config["ImageStorage:Path"] ?? "ImageStore";
        _root = Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string originalFileName)
    {
        var stored = $"{Guid.NewGuid():N}{Path.GetExtension(originalFileName).ToLowerInvariant()}";
        await using var file = File.Create(Path.Combine(_root, stored));
        await content.CopyToAsync(file);
        return stored;
    }

    public async Task<string> SaveBytesAsync(byte[] content, string extension)
    {
        var stored = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        await File.WriteAllBytesAsync(Path.Combine(_root, stored), content);
        return stored;
    }

    public Stream? Open(string storedFileName)
    {
        var path = Path.Combine(_root, Path.GetFileName(storedFileName));
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void Delete(string storedFileName)
    {
        var path = Path.Combine(_root, Path.GetFileName(storedFileName));
        if (File.Exists(path)) File.Delete(path);
    }
}
