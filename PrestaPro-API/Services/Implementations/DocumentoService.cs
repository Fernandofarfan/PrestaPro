using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs.Documentos;
using PrestaPro.Storage;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class DocumentoService : IDocumentoService
    {
        private readonly PrestaProContext _context;
        private readonly IFileStorage _fileStorage;
        private readonly ICurrentUserService _currentUser;

        public DocumentoService(PrestaProContext context, IFileStorage fileStorage, ICurrentUserService currentUser)
        {
            _context = context;
            _fileStorage = fileStorage;
            _currentUser = currentUser;
        }

        public async Task SubirAsync(SubirDocumentoRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.EntidadId <= 0) throw new ArgumentException("El ID de la entidad es inv�lido.");
            if (string.IsNullOrWhiteSpace(request.EntidadTipo)) throw new ArgumentException("El tipo de entidad es obligatorio.");
            if (string.IsNullOrWhiteSpace(request.TipoDocumento)) throw new ArgumentException("El tipo de documento es obligatorio.");
            if (request.Archivo == null || request.Archivo.Length == 0) throw new ArgumentException("El archivo es obligatorio.");

            const long MAX_SIZE = 5 * 1024 * 1024; // 5MB
            if (request.Archivo.Length > MAX_SIZE)
                throw new ArgumentException("El archivo excede el tamaño máximo permitido (5MB).");

            var allowedTypes = new[] { "application/pdf", "image/jpeg", "image/png", "image/jpg" };
            if (!allowedTypes.Contains(request.Archivo.ContentType.ToLower()))
                throw new ArgumentException("Formato de archivo no válido. Solo PDF, JPEG y PNG.");

            var ext = Path.GetExtension(request.Archivo.FileName).ToLowerInvariant();
            var allowedExts = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            if (!allowedExts.Contains(ext))
                throw new ArgumentException("Extensión de archivo no permitida. Solo .pdf, .jpg, .jpeg y .png.");

            var tenantId = _currentUser.TenantId;
            var count = await _context.Documentos.CountAsync(d => d.SubidoPor == _currentUser.PrestamistaId && d.Activo, cancellationToken);
            if (count >= 100)
                throw new InvalidOperationException("Ha alcanzado el límite de archivos (100).");

            await ValidarEntidadAsync(request.EntidadTipo, request.EntidadId, cancellationToken);

            var nombreArchivo = Path.GetFileName(request.Archivo.FileName);
            if (string.IsNullOrWhiteSpace(nombreArchivo))
                throw new ArgumentException("El nombre del archivo es inválido.");

            var ruta = $"{request.EntidadTipo.ToLower()}/" +
                       $"{request.EntidadId}/" +
                       $"{request.TipoDocumento.ToLower()}/" +
                       $"{Guid.NewGuid()}_{nombreArchivo}";

            using var stream = request.Archivo.OpenReadStream();
            await _fileStorage.SubirAsync(stream, ruta, request.Archivo.ContentType, cancellationToken);

            var documento = new Documento
            {
                EntidadTipo = request.EntidadTipo,
                EntidadId = request.EntidadId,
                TipoDocumento = request.TipoDocumento,
                NombreOriginal = nombreArchivo,
                RutaStorage = ruta,
                ContentType = request.Archivo.ContentType,
                SubidoPor = request.UsuarioId,
                FechaSubida = DateTime.UtcNow,
                Activo = true
            };

            _context.Documentos.Add(documento);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<RespuestaDocumentoDto>> ListarAsync(string entidadTipo, int entidadId, CancellationToken cancellationToken = default)
        {
            if (entidadId <= 0) throw new ArgumentException("El ID de la entidad es inválido.");
            if (string.IsNullOrWhiteSpace(entidadTipo)) throw new ArgumentException("El tipo de entidad es obligatorio.");

            await ValidarEntidadAsync(entidadTipo, entidadId, cancellationToken);

            var documentos = await _context.Documentos
                .Where(d => d.EntidadTipo == entidadTipo && d.EntidadId == entidadId && d.Activo)
                .OrderByDescending(d => d.FechaSubida)
                .ToListAsync(cancellationToken);

            return documentos.Select(d => new RespuestaDocumentoDto
            {
                IdDocumento = d.IdDocumento,
                TipoDocumento = d.TipoDocumento,
                NombreOriginal = d.NombreOriginal,
                FechaSubida = d.FechaSubida
            }).ToList();
        }

        public async Task<(Stream Stream, string ContentType, string NombreOriginal)> DescargarAsync(int idDocumento, CancellationToken cancellationToken = default)
        {
            if (idDocumento <= 0) throw new ArgumentException("ID de documento inválido.");

            var documento = await _context.Documentos
                .FirstOrDefaultAsync(d => d.IdDocumento == idDocumento && d.Activo, cancellationToken);

            if (documento == null)
                throw new Exception("Documento no encontrado.");

            await ValidarEntidadAsync(documento.EntidadTipo, documento.EntidadId, cancellationToken);

            var stream = await _fileStorage.DescargarAsync(documento.RutaStorage, cancellationToken);

            return (stream, documento.ContentType, documento.NombreOriginal);
        }

        public async Task EliminarAsync(int idDocumento, CancellationToken cancellationToken = default)
        {
            if (idDocumento <= 0) throw new ArgumentException("ID de documento inválido.");

            var documento = await _context.Documentos
                .FirstOrDefaultAsync(d => d.IdDocumento == idDocumento, cancellationToken);

            if (documento == null)
                throw new Exception("Documento no encontrado.");

            await ValidarEntidadAsync(documento.EntidadTipo, documento.EntidadId, cancellationToken);

            _context.Documentos.Remove(documento);
            await _context.SaveChangesAsync(cancellationToken);

            await _fileStorage.EliminarAsync(documento.RutaStorage, cancellationToken);
        }

        private async Task ValidarEntidadAsync(string entidadTipo, int entidadId, CancellationToken cancellationToken)
        {
            var tipo = entidadTipo.Trim().ToLower();
            var tenantId = _currentUser.TenantId;

            switch (tipo)
            {
                case "prestatario":
                    {
                        var existe = await _context.Prestatarios.AnyAsync(p => p.Dni == entidadId && p.IdPrestamista == tenantId, cancellationToken);
                        if (!existe)
                            throw new Exception($"Prestatario con ID {entidadId} no encontrado.");
                        break;
                    }

                case "prestamo":
                    {
                        var existe = await _context.Prestamos.AnyAsync(p => p.IdPrestamo == entidadId && p.IdPrestamista == tenantId, cancellationToken);
                        if (!existe)
                            throw new Exception($"Préstamo con ID {entidadId} no encontrado.");
                        break;
                    }

                default:
                    throw new Exception($"Tipo de entidad '{entidadTipo}' no soportado.");
            }
        }
    }
}
