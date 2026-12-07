using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RuTeams.Application.Abstractions;

namespace RuTeams.Infrastructure.Files;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IOptions<FileStorageOptions> options, IHostEnvironment environment) =>
        _rootPath = Path.IsPathRooted(options.Value.RootPath)
            ? options.Value.RootPath
            : Path.Combine(environment.ContentRootPath, options.Value.RootPath);

    public async Task<string> SaveAsync(Stream content, string relativePath, CancellationToken ct)
    {
        var fullPath = ResolvePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var destination = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(destination, ct);

        return relativePath;
    }

    public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct)
    {
        var fullPath = ResolvePath(relativePath);
        Stream? stream = File.Exists(fullPath)
            ? new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;

        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string relativePath, CancellationToken ct)
    {
        try
        {
            File.Delete(ResolvePath(relativePath));
        }
        catch (FileNotFoundException)
        {
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(string relativePath) => Path.Combine(_rootPath, relativePath);
}