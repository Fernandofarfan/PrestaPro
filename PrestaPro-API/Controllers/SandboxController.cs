using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using PrestaPro.Data;
using PrestaPro.Models;

namespace PrestaPro.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SandboxController : ControllerBase
    {
        private readonly PrestaProContext _context;
        private readonly IWebHostEnvironment _env;

        public SandboxController(PrestaProContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpPost("reset")]
        public async Task<IActionResult> ResetDemoData(CancellationToken cancellationToken = default)
        {
            if (!_env.IsDevelopment())
            {
                return StatusCode(StatusCodes.Status403Forbidden, new 
                { 
                    message = "El entorno Sandbox y el reseteo de datos sólo están permitidos en ambientes de Desarrollo/Staging." 
                });
            }

            var demoUser = await _context.Prestamistas.FirstOrDefaultAsync(p => p.Usuario == "demo", cancellationToken);
            
            if (demoUser != null)
            {
                var prestamos = await _context.Prestamos
                    .Where(p => p.IdPrestamista == demoUser.Id)
                    .ToListAsync(cancellationToken);

                if (prestamos.Any())
                {
                    _context.Prestamos.RemoveRange(prestamos);
                    await _context.SaveChangesAsync(cancellationToken);
                }
            }

            DbInitializer.Initialize(_context);

            return Ok(new { message = "Datos del entorno Sandbox restaurados correctamente." });
        }
    }
}

