// SIGH - Hospital General Monster Salud
// Taller 4: Asignar usuarios a perfil con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Seguridad
using Microsoft.AspNetCore.Mvc;
using SIGH_DOTNET_GR07.Dtos;
using SIGH_DOTNET_GR07.Services;

namespace SIGH_DOTNET_GR07.Controllers;

/// <summary>
/// API REST de la vista Asignacion (opción S004). Está bajo /seguridad/asignacion, así que el
/// SeguridadFiltro exige la opción S004 también para estas llamadas.
/// </summary>
[ApiController]
[Route("seguridad/asignacion/api")]
public class AsignacionPerfilApiController(AsignacionPerfilServicio servicio) : ControllerBase
{
    private string Actor => UsuarioSesion.Desde(User)!.CodigoUsuario;
    private string? Ip => SeguridadUtil.IpCliente(HttpContext);

    [HttpGet("perfiles")]
    public async Task<List<PerfilResumenDto>> Perfiles() => await servicio.PerfilesAsync();

    [HttpGet("{perfil}")]
    public async Task<AsignacionPerfilDto> Picklist(string perfil) => await servicio.PicklistAsync(perfil);

    [HttpPut("{perfil}")]
    public async Task<AsignacionResultadoDto> Guardar(string perfil, [FromBody] AsignacionFormDto datos) =>
        await servicio.GuardarAsync(perfil, datos.Usuarios, Actor, Ip);
}
