// SIGH - Hospital General Monster Salud
// Talleres Login, CRUD MVC y Reportes con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Personal
using Microsoft.EntityFrameworkCore;
using SIGH_DOTNET_GR07.Data;
using SIGH_DOTNET_GR07.Models;

namespace SIGH_DOTNET_GR07.Services;

/// <summary>Subir, consultar y quitar la foto del empleado. Solo acepta JPG, PNG o WEBP de hasta 2 MB.</summary>
public class FotoEmpleadoServicio(SighDbContext db, AuditoriaServicio auditoria)
{
    public const long TamanoMaximo = 2L * 1024 * 1024;

    public Task<FotoEmpleado?> BuscarAsync(string codigoEmpleado) =>
        db.Set<FotoEmpleado>().AsNoTracking().FirstOrDefaultAsync(f => f.CodigoEmpleado == codigoEmpleado);

    public async Task GuardarAsync(string codigoEmpleado, IFormFile? archivo, string actor, string? ip)
    {
        Empleado e = await db.Empleados.FirstOrDefaultAsync(x => x.CodigoEmpleado == codigoEmpleado)
            ?? throw new ReglaNegocioException("No existe el empleado " + codigoEmpleado + ".");
        if (archivo is null || archivo.Length == 0)
        {
            throw new ReglaNegocioException("Seleccione una imagen para la foto del empleado.");
        }
        if (archivo.Length > TamanoMaximo)
        {
            throw new ReglaNegocioException("La foto no puede superar 2 MB.");
        }
        using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria);
        byte[] bytes = memoria.ToArray();
        string tipo = TipoReal(bytes)
            ?? throw new ReglaNegocioException("Formato no permitido. Use una imagen JPG, PNG o WEBP.");

        FotoEmpleado? f = await db.Set<FotoEmpleado>().FirstOrDefaultAsync(x => x.CodigoEmpleado == codigoEmpleado);
        if (f is null)
        {
            f = new FotoEmpleado { CodigoEmpleado = e.CodigoEmpleado };
            db.Add(f);
        }
        f.Imagen = bytes;
        f.Tipo = tipo;
        f.Fecha = DateTime.Now;
        await auditoria.RegistrarAsync(EmpleadoServicio.Modulo, actor, "SUBIR FOTO EMPLEADO", "EXITOSO",
            "Se cargó la foto del empleado " + e.CodigoEmpleado + " - " + e.Apellidos + " " + e.Nombres
            + " (" + tipo + ", " + (bytes.Length / 1024) + " KB)", ip);
        await db.SaveChangesAsync();
    }

    public async Task QuitarAsync(string codigoEmpleado, string actor, string? ip)
    {
        FotoEmpleado? f = await db.Set<FotoEmpleado>().FirstOrDefaultAsync(x => x.CodigoEmpleado == codigoEmpleado);
        if (f is null)
        {
            return;
        }
        db.Remove(f);
        await auditoria.RegistrarAsync(EmpleadoServicio.Modulo, actor, "QUITAR FOTO EMPLEADO", "EXITOSO",
            "Se quitó la foto del empleado " + codigoEmpleado, ip);
        await db.SaveChangesAsync();
    }

    /// <summary>Revisa los primeros bytes del archivo (no se confía en la extensión ni en el tipo que envía el navegador).</summary>
    private static string? TipoReal(byte[] b)
    {
        if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G') return "image/png";
        if (b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
            && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        return null;
    }
}
