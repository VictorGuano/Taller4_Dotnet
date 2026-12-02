// SIGH - Hospital General Monster Salud
// Talleres Login y CRUD MVC con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Personal
using Microsoft.AspNetCore.Mvc;
using SIGH_DOTNET_GR07.Dtos;
using SIGH_DOTNET_GR07.Services;

namespace SIGH_DOTNET_GR07.Controllers;

/// <summary>API REST de Mantenimiento de empleados (opción P003). DELETE hace borrado lógico.</summary>
[ApiController]
[Route("personal/empleados/api")]
public class EmpleadosApiController(EmpleadoServicio servicio, CargoServicio cargos, FotoEmpleadoServicio fotos) : ControllerBase
{
    private string Actor => UsuarioSesion.Desde(User)!.CodigoUsuario;
    private string? Ip => SeguridadUtil.IpCliente(HttpContext);

    [HttpGet]
    public async Task<List<EmpleadoFichaDto>> Listar() => await servicio.ListarAsync();

    /// <summary>Combos del formulario y el código que tendrá el próximo empleado.</summary>
    [HttpGet("catalogos")]
    public async Task<object> Catalogos() => new
    {
        generos = await servicio.GenerosAsync(),
        estadosCiviles = await servicio.EstadosCivilesAsync(),
        tiposSangre = await servicio.TiposSangreAsync(),
        niveles = await servicio.NivelesAsync(),
        parentescos = await servicio.ParentescosAsync(),
        cargos = await cargos.ListarAsync(),
        siguienteCodigo = await servicio.SiguienteCodigoAsync()
    };

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] EmpleadoFormDto datos) =>
        StatusCode(StatusCodes.Status201Created, await servicio.CrearAsync(datos, Actor, Ip));

    [HttpPut("{codigo}")]
    public async Task<MensajeDto> Actualizar(string codigo, [FromBody] EmpleadoFormDto datos)
    {
        await servicio.ActualizarAsync(codigo, datos, Actor, Ip);
        return new MensajeDto("Empleado actualizado");
    }

    [HttpDelete("{codigo}")]
    public async Task<MensajeDto> Borrar(string codigo)
    {
        await servicio.BorrarAsync(codigo, Actor, Ip);
        return new MensajeDto("Empleado desactivado");
    }

    /// <summary>Foto del empleado (bytes de la imagen) o 404 si aún no tiene.</summary>
    [HttpGet("{codigo}/foto")]
    public async Task<IActionResult> Foto(string codigo)
    {
        var f = await fotos.BuscarAsync(codigo);
        if (f is null) return NotFound();
        Response.Headers.CacheControl = "no-cache";
        return File(f.Imagen, f.Tipo);
    }

    /// <summary>Sube o reemplaza la foto (multipart, campo «foto»).</summary>
    [HttpPost("{codigo}/foto")]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<MensajeDto> SubirFoto(string codigo, IFormFile? foto)
    {
        await fotos.GuardarAsync(codigo, foto, Actor, Ip);
        return new MensajeDto("Foto guardada");
    }

    [HttpDelete("{codigo}/foto")]
    public async Task<MensajeDto> QuitarFoto(string codigo)
    {
        await fotos.QuitarAsync(codigo, Actor, Ip);
        return new MensajeDto("Foto quitada");
    }
}
