using System.IO;

namespace PrestaPro.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _basePath;

    public LocalFileStorage(IConfiguration config)
    {
        _basePath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    public async Task SubirAsync(Stream archivo, string ruta, string contentType, CancellationToken cancellationToken = default)
    {
        var fullPath = GetSafePath(ruta);
        var directory = Path.GetDirectoryName(fullPath);
        
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
        archivo.Position = 0;
        await archivo.CopyToAsync(fileStream, cancellationToken);
    }

    public async Task<Stream> DescargarAsync(string ruta, CancellationToken cancellationToken = default)
    {
        var fullPath = GetSafePath(ruta);
        
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("El archivo no existe.");
        }

        var memoryStream = new MemoryStream();
        using (var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
        {
            await fileStream.CopyToAsync(memoryStream, cancellationToken);
        }
        
        memoryStream.Position = 0;
        return memoryStream;
    }

    public Task EliminarAsync(string ruta, CancellationToken cancellationToken = default)
    {
        var fullPath = GetSafePath(ruta);
        
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
        
        return Task.CompletedTask;
    }

    private string GetSafePath(string ruta)
    {
        var baseFullPath = Path.GetFullPath(_basePath);
        var fullPath = Path.GetFullPath(
            Path.Combine(_basePath, ruta.Replace("/", Path.DirectorySeparatorChar.ToString())));

        if (!fullPath.StartsWith(baseFullPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && !fullPath.Equals(baseFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Ruta de archivo inválida.");
        }

        return fullPath;
    }
}
