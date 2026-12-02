// SIGH - Hospital General Monster Salud
// Taller 3: Reportes en ASP.NET Core con SQL Server - Grupo GR07
// Subsistema de Personal
using Microsoft.AspNetCore.Mvc;
using SIGH_DOTNET_GR07.Services;

namespace SIGH_DOTNET_GR07.Controllers;

/// <summary>
/// API JSON del módulo de reportes (opción R001, la protege SeguridadFiltro por la URL /reportes):
///   GET /reportes/api/catalogos                        valores de los combos de filtros
///   GET /reportes/api/empleados?estado=A&amp;buscar=ana    vista previa paginada con los filtros
/// </summary>
[ApiController]
[Route("reportes/api")]
public class ReportesApiController(ReporteServicio servicio) : ControllerBase
{
    [HttpGet("catalogos")]
    public async Task<Dictionary<string, object>> Catalogos() => await servicio.CatalogosAsync();

    [HttpGet("{reporte}")]
    public async Task<VistaPreviaDto> VistaPrevia(string reporte, [FromQuery] int pagina = 1, [FromQuery] int tamano = 10)
    {
        if (!ReporteServicio.Existe(reporte))
        {
            throw new ReglaNegocioException("El reporte " + reporte + " no existe.");
        }
        return await servicio.VistaPreviaAsync(reporte, Request.Query, pagina, tamano);
    }
}
