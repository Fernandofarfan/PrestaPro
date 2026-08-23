using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs.Documentos;
using PrestaPro.Storage;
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
        public async Task<IActionResult> Subir([FromForm] SubirDocumentoRequestDTO request, CancellationToken cancellationToken)
        {
            try
            {
                await _service.SubirAsync(request, cancellationToken);
                return Ok(new { message = "Documento subido correctamente." });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al subir el documento." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] string entidadTipo,
            [FromQuery] int entidadId,
            CancellationToken cancellationToken)
        {
            try
            {
                var docs = await _service.ListarAsync(entidadTipo, entidadId, cancellationToken);
                return Ok(docs);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al listar documentos." });
            }
        }

        [HttpGet("{idDocumento}/download")]
        public async Task<IActionResult> Descargar(int idDocumento, CancellationToken cancellationToken)
        {
            try
            {
                var archivo = await _service.DescargarAsync(idDocumento, cancellationToken);
                return File(
                    archivo.Stream,
                    archivo.ContentType,
                    archivo.NombreOriginal);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al descargar el documento." });
            }
        }

        [HttpDelete("{idDocumento}")]
        public async Task<IActionResult> Eliminar(int idDocumento, CancellationToken cancellationToken)
        {
            try
            {
                await _service.EliminarAsync(idDocumento, cancellationToken);
                return NoContent();
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al eliminar el documento." });
            }
        }
    }
