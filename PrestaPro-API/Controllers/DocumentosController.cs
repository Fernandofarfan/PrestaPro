using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs.Documentos;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

[Authorize]
[Route("api/documents")]
[ApiController]
public class DocumentosController : ControllerBase
{
    private readonly IDocumentoService _service;

    public DocumentosController(IDocumentoService service)
    {
        _service = service;
    }

    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Subir([FromForm] SubirDocumentoRequestDTO request, CancellationToken cancellationToken)
    {
        await _service.SubirAsync(request, cancellationToken);
        return Ok(new { message = "Documento subido correctamente." });
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] string entidadTipo,
        [FromQuery] int entidadId,
        CancellationToken cancellationToken)
    {
        var docs = await _service.ListarAsync(entidadTipo, entidadId, cancellationToken);
        return Ok(docs);
    }

    [HttpGet("{idDocumento}/download")]
    public async Task<IActionResult> Descargar(int idDocumento, CancellationToken cancellationToken)
    {
        var archivo = await _service.DescargarAsync(idDocumento, cancellationToken);
        return File(archivo.Stream, archivo.ContentType, archivo.NombreOriginal);
    }

    [HttpDelete("{idDocumento}")]
    public async Task<IActionResult> Eliminar(int idDocumento, CancellationToken cancellationToken)
    {
        await _service.EliminarAsync(idDocumento, cancellationToken);
        return NoContent();
    }
}
