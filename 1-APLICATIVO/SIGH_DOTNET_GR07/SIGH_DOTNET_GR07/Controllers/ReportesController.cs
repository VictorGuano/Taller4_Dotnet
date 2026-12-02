// SIGH - Hospital General Monster Salud
// Taller 3: Reportes en ASP.NET Core con SQL Server - Grupo GR07
// Subsistema de Personal
using System.Net;
using Microsoft.AspNetCore.Mvc;
using SIGH_DOTNET_GR07.Data;
using SIGH_DOTNET_GR07.Services;
using Microsoft.EntityFrameworkCore;

namespace SIGH_DOTNET_GR07.Controllers;

/// <summary>
/// Módulo REPORTES (opción R001): pantalla con pestañas y archivos PDF / Excel de cada reporte.
///   GET /reportes                                      pantalla (Views/Reportes/Index.cshtml)
///   GET /reportes/empleados?formato=pdf&amp;estado=A       archivo con los mismos filtros de la vista previa
///   GET /reportes/ficha/EMP0000002?formato=excel       ficha de un empleado
/// Cada archivo generado queda en la auditoría (GENERAR REPORTE).
/// </summary>
public class ReportesController(
    ReporteServicio servicio,
    ReporteArchivoServicio archivos,
    AuditoriaServicio auditoria,
    SighDbContext db) : Controller
{
    private const string Pdf = "application/pdf";
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("/reportes")]
    public IActionResult Index()
    {
        ViewData["Titulo"] = "Reportes de personal";
        ViewData["Activo"] = "R001";
        return View();
    }

    [HttpGet("/reportes/{reporte}")]
    public async Task<IActionResult> Archivo(string reporte, [FromQuery] string formato = "pdf")
    {
        if (!ReporteServicio.Existe(reporte))
        {
            return NotFound();
        }
        bool excel = EsExcel(formato);
        FiltrosReporte f;
        try
        {
            f = await servicio.FiltrosAsync(reporte, Request.Query);
        }
        catch (ReglaNegocioException e)
        {
            return Error(e.Message);
        }
        var enc = new ReporteArchivoServicio.Encabezado(ReporteServicio.Titulos[reporte], f.Descripcion, Usuario);
        byte[] contenido;
        switch (reporte)
        {
            case "departamentos":
            {
                var filas = await servicio.ConsultaDepartamentos(f).ToListAsync();
                contenido = excel
                    ? archivos.Excel(enc, ["Código", "Departamento", "N.º de cargos", "Empleados activos"],
                        filas.Select(d => new object?[] { d.Codigo, d.Descripcion, d.Cargos, d.Empleados }),
                        ["Total", filas.Count + " departamentos", filas.Sum(d => d.Cargos), filas.Sum(d => d.Empleados)])
                    : archivos.PdfDepartamentos(filas, enc);
                break;
            }
            case "cargos":
            {
                var filas = await servicio.ConsultaCargos(f).ToListAsync();
                contenido = excel
                    ? archivos.Excel(enc, ["Departamento", "Código", "Cargo", "Empleados activos"],
                        filas.Select(c => new object?[] { c.Departamento, c.Codigo, c.Descripcion, c.Empleados }),
                        ["Total general", "", filas.Count + " cargos", filas.Sum(c => c.Empleados)])
                    : archivos.PdfCargos(filas, enc);
                break;
            }
            default:
            {
                var filas = await servicio.ConsultaEmpleados(f).ToListAsync();
                contenido = excel
                    ? archivos.Excel(enc, ["Código", "Cédula", "Apellidos", "Nombres", "Fecha de nacimiento", "Género", "Estado civil",
                            "Departamento", "Cargo", "Teléfono", "Email", "Estado"],
                        filas.Select(e => new object?[] { e.Codigo, e.Cedula, e.Apellidos, e.Nombres, e.FechaNacimiento.ToString("dd/MM/yyyy"),
                            e.Genero, e.EstadoCivil, e.Departamento, e.Cargo, e.Telefono, e.Email, e.Estado == "A" ? "Activo" : "Inactivo" }),
                        ["Total", filas.Count + " empleados", "", "", "", "", "", "", "", "", "", filas.Count(e => e.Estado == "A") + " activos"])
                    : archivos.PdfEmpleados(filas, enc);
                break;
            }
        }
        await Auditar(enc.Titulo, excel, f.Descripcion);
        return Entregar(contenido, excel, reporte);
    }

    [HttpGet("/reportes/ficha/{codigo}")]
    [HttpGet("/personal/empleados/ficha/{codigo}")] // botón Imprimir de Mantenimiento de empleados (opción P003)
    public async Task<IActionResult> Ficha(string codigo, [FromQuery] string formato = "pdf")
    {
        FichaReporte? ficha = codigo.Length <= 10 ? await servicio.FichaAsync(codigo.ToUpperInvariant()) : null;
        if (ficha is null)
        {
            return Error("El empleado " + codigo + " no existe.");
        }
        bool excel = EsExcel(formato);
        EmpleadoReporte e = ficha.Empleado;
        var enc = new ReporteArchivoServicio.Encabezado(ReporteServicio.Titulos["ficha"], "Empleado " + e.Codigo + " · " + e.Apellidos + " " + e.Nombres, Usuario);
        byte[] contenido = excel
            ? archivos.Excel(enc, ["Campo", "Valor"], new List<object?[]>
            {
                new object?[] { "Código", e.Codigo }, new object?[] { "Cédula", e.Cedula }, new object?[] { "Apellidos", e.Apellidos },
                new object?[] { "Nombres", e.Nombres }, new object?[] { "Fecha de nacimiento", e.FechaNacimiento.ToString("dd/MM/yyyy") },
                new object?[] { "Género", e.Genero }, new object?[] { "Estado civil", e.EstadoCivil ?? "" },
                new object?[] { "Tipo de sangre", e.CodigoTipoSangre ?? "" }, new object?[] { "Peso (kg)", e.Peso },
                new object?[] { "Estatura (m)", e.Estatura },
                new object?[] { "Departamento", e.Departamento }, new object?[] { "Cargo", e.Cargo },
                new object?[] { "Registro profesional", ficha.RegistroProfesional ?? "" },
                new object?[] { "Estado", e.Estado == "A" ? "Activo" : "Inactivo" }, new object?[] { "Email", e.Email },
                new object?[] { "Teléfono", e.Telefono ?? "" }, new object?[] { "Dirección", ficha.Direccion ?? "" },
                new object?[] { "Usuario", ficha.Usuario ?? "No tiene cuenta" }, new object?[] { "Estado de la cuenta", ficha.EstadoCuenta ?? "" },
                new object?[] { "Perfiles vigentes", string.Join(", ", ficha.Perfiles) }
            }.Concat(ficha.Academicos.Select((a, i) => new object?[] { "Dato académico " + (i + 1), a.Nivel + " · " + a.Institucion + " · " + a.Titulo }))
             .Concat(ficha.Familiares.Select((x, i) => new object?[] { "Familiar " + (i + 1), x.Parentesco + " · " + x.Apellidos + " " + x.Nombres + " · " + x.FechaNacimiento }))
             .ToList())
            : archivos.PdfFicha(ficha, enc);
        await Auditar(enc.Titulo, excel, enc.Filtros);
        return Entregar(contenido, excel, "ficha_" + e.Codigo);
    }

    /// <summary>Botón «Listado PDF» de Mantenimiento de empleados (opción P003): reporte de empleados con el filtro de estado.</summary>
    [HttpGet("/personal/empleados/reporte")]
    public Task<IActionResult> ListadoEmpleados([FromQuery] string formato = "pdf") => Archivo("empleados", formato);

    private string Usuario => UsuarioSesion.Desde(User)!.CodigoUsuario;

    private static bool EsExcel(string formato) =>
        formato.Equals("excel", StringComparison.OrdinalIgnoreCase) || formato.Equals("xlsx", StringComparison.OrdinalIgnoreCase);

    /// <summary>El PDF se muestra en el navegador (para verlo o imprimirlo); el Excel se descarga.</summary>
    private FileContentResult Entregar(byte[] contenido, bool excel, string nombre)
    {
        string archivo = "SIGH_" + nombre + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + (excel ? ".xlsx" : ".pdf");
        if (excel)
        {
            return File(contenido, Xlsx, archivo);
        }
        Response.Headers.ContentDisposition = "inline; filename=\"" + archivo + "\"";
        return File(contenido, Pdf);
    }

    /// <summary>Deja en la auditoría qué reporte se generó, en qué formato y con qué filtros.</summary>
    private async Task Auditar(string titulo, bool excel, string filtros)
    {
        string detalle = titulo + " (" + (excel ? "Excel" : "PDF") + ")" + (filtros.Length > 0 ? " · " + filtros : "");
        await auditoria.RegistrarAsync(ReporteServicio.Modulo, Usuario, "GENERAR REPORTE", "EXITOSO",
            detalle.Length > 240 ? detalle[..240] : detalle, SeguridadUtil.IpCliente(HttpContext));
        await db.SaveChangesAsync();
    }

    private ContentResult Error(string mensaje) => new()
    {
        StatusCode = StatusCodes.Status400BadRequest,
        ContentType = "text/html; charset=utf-8",
        Content = "<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Reporte no generado</title></head>" +
                  "<body style=\"font-family:Segoe UI,Arial,sans-serif;padding:32px;color:#082a52\"><h2>No se pudo generar el reporte</h2><p>" +
                  WebUtility.HtmlEncode(mensaje) + "</p></body></html>"
    };
}
