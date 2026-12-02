// SIGH - Hospital General Monster Salud
// Taller 4: Asignar usuarios a perfil con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Seguridad
using Microsoft.EntityFrameworkCore;
using SIGH_DOTNET_GR07.Data;
using SIGH_DOTNET_GR07.Dtos;
using SIGH_DOTNET_GR07.Models;

namespace SIGH_DOTNET_GR07.Services;

/// <summary>
/// Lógica de la opción S004 «Asignar usuarios a perfil» (tabla XEUXP_USUPE). Mismas reglas que la versión Java:
///  - Cada usuario tiene un solo perfil vigente: al asignarlo a otro perfil, el anterior se retira con
///    fecha (XEUXP_FECRET) y queda en el historial; nunca se borra la fila.
///  - Un usuario retirado del perfil queda «sin perfil» y no puede iniciar sesión hasta recibir uno.
///  - El administrador no puede cambiar su propio perfil ni dejar el perfil ADM sin usuarios.
///  - No se asignan perfiles a cuentas inactivas.
/// </summary>
public class AsignacionPerfilServicio(SighDbContext db, AuditoriaServicio auditoria)
{
    public const string PerfilAdmin = "ADM";

    /// <summary>Perfiles para la lista lateral, con cuántos usuarios vigentes tiene cada uno.</summary>
    public async Task<List<PerfilResumenDto>> PerfilesAsync() =>
        await db.Perfiles.AsNoTracking()
            .OrderBy(p => p.CodigoPerfil)
            .Select(p => new PerfilResumenDto(p.CodigoPerfil, p.DescripcionPerfil, p.Observaciones,
                p.Usuarios.Count(up => up.FechaRetiro == null)))
            .ToListAsync();

    /// <summary>Arma las dos listas del picklist para un perfil.</summary>
    public async Task<AsignacionPerfilDto> PicklistAsync(string codigoPerfil)
    {
        Perfil perfil = await BuscarPerfilAsync(codigoPerfil);
        var usuarios = await ConDatos().AsNoTracking().OrderBy(u => u.CodigoUsuario).ToListAsync();
        var disponibles = new List<UsuarioAsignacionDto>();
        var asignados = new List<UsuarioAsignacionDto>();
        foreach (Usuario u in usuarios)
        {
            UsuPer? vigente = PerfilVigente(u);
            (vigente?.CodigoPerfil == perfil.CodigoPerfil ? asignados : disponibles).Add(AItem(u, vigente));
        }
        return new AsignacionPerfilDto(perfil.CodigoPerfil, perfil.DescripcionPerfil, disponibles, asignados);
    }

    /// <summary>
    /// Guarda el picklist: la lista recibida es la que debe quedar a la derecha. Se compara con los
    /// asignados actuales para saber a quién asignar y a quién retirar; todo se guarda en un solo SaveChanges.
    /// </summary>
    public async Task<AsignacionResultadoDto> GuardarAsync(string codigoPerfil, List<string>? usuarios, string actor, string? ip)
    {
        Perfil perfil = await BuscarPerfilAsync(codigoPerfil);
        var destino = (usuarios ?? new List<string>())
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .ToHashSet();

        var todos = await ConDatos().ToListAsync();
        var actuales = todos.Where(u => PerfilVigente(u)?.CodigoPerfil == perfil.CodigoPerfil)
            .Select(u => u.CodigoUsuario)
            .ToHashSet();

        var porAsignar = destino.Where(u => !actuales.Contains(u)).ToList();
        var porRetirar = actuales.Where(u => !destino.Contains(u)).ToList();

        if (porAsignar.Count == 0 && porRetirar.Count == 0)
        {
            throw new ReglaNegocioException("No hay cambios para guardar.");
        }
        if (perfil.CodigoPerfil == PerfilAdmin && destino.Count == 0)
        {
            throw new ReglaNegocioException("El perfil ADM debe tener al menos un usuario: el sistema no puede quedar sin administrador.");
        }
        if (porAsignar.Contains(actor) || porRetirar.Contains(actor))
        {
            throw new ReglaNegocioException("No puede cambiar su propio perfil.");
        }

        DateTime ahora = DateTime.Now;
        foreach (string codigo in porAsignar)
        {
            Usuario usuario = todos.FirstOrDefault(u => u.CodigoUsuario == codigo)
                ?? throw new ReglaNegocioException("La cuenta «" + codigo + "» no existe.");
            if (usuario.CodigoEstado == AutenticacionServicio.EstadoInactivo)
            {
                throw new ReglaNegocioException("La cuenta «" + codigo + "» está inactiva: actívela antes de asignarle un perfil.");
            }
            string anterior = PerfilVigente(usuario)?.CodigoPerfil ?? "sin perfil";
            Asignar(usuario, perfil, ahora);
            await auditoria.RegistrarAsync(actor, "ASIGNAR PERFIL", "EXITOSO",
                "Usuario " + codigo + ": " + anterior + " -> " + perfil.CodigoPerfil, ip);
        }
        foreach (string codigo in porRetirar)
        {
            Usuario usuario = todos.First(u => u.CodigoUsuario == codigo);
            foreach (UsuPer vigente in usuario.Perfiles.Where(up => up.FechaRetiro == null))
            {
                vigente.FechaRetiro = ahora;
            }
            usuario.FechaModificacion = ahora;
            await auditoria.RegistrarAsync(actor, "RETIRAR PERFIL", "EXITOSO",
                "Usuario " + codigo + " retirado del perfil " + perfil.CodigoPerfil + " (queda sin perfil)", ip);
        }
        await db.SaveChangesAsync();

        string mensaje = "Perfil " + perfil.CodigoPerfil + ": " + porAsignar.Count + " usuario(s) asignado(s) y "
            + porRetirar.Count + " retirado(s).";
        return new AsignacionResultadoDto(porAsignar.Count, porRetirar.Count, mensaje);
    }

    /// <summary>Retira el perfil vigente (fecha de retiro) y asigna el nuevo, conservando el historial.</summary>
    private static void Asignar(Usuario usuario, Perfil perfil, DateTime ahora)
    {
        foreach (UsuPer vigente in usuario.Perfiles.Where(up => up.FechaRetiro == null))
        {
            vigente.FechaRetiro = ahora;
        }
        UsuPer? asignacion = usuario.Perfiles.FirstOrDefault(up => up.CodigoPerfil == perfil.CodigoPerfil);
        if (asignacion is null)
        {
            asignacion = new UsuPer
            {
                CodigoUsuario = usuario.CodigoUsuario,
                CodigoPerfil = perfil.CodigoPerfil,
                Usuario = usuario,
                Perfil = perfil
            };
            usuario.Perfiles.Add(asignacion);
        }
        asignacion.FechaAsignacion = ahora;
        asignacion.FechaRetiro = null;
        usuario.FechaModificacion = ahora;
    }

    private IQueryable<Usuario> ConDatos() => db.Usuarios
        .Include(u => u.Empleado)
        .Include(u => u.Estado)
        .Include(u => u.Perfiles).ThenInclude(up => up.Perfil);

    private static UsuPer? PerfilVigente(Usuario usuario) =>
        usuario.Perfiles.Where(up => up.FechaRetiro == null).MaxBy(up => up.FechaAsignacion);

    private static UsuarioAsignacionDto AItem(Usuario u, UsuPer? vigente) =>
        new(u.CodigoUsuario, u.Empleado.Nombres + " " + u.Empleado.Apellidos, u.Empleado.Cedula,
            u.CodigoEstado, u.Estado.DescripcionEstado, vigente?.CodigoPerfil,
            vigente?.Perfil.DescripcionPerfil ?? "Sin perfil", vigente?.FechaAsignacion);

    private async Task<Perfil> BuscarPerfilAsync(string? codigoPerfil)
    {
        string codigo = SeguridadUtil.Texto(codigoPerfil).ToUpperInvariant();
        return await db.Perfiles.FirstOrDefaultAsync(p => p.CodigoPerfil == codigo)
            ?? throw new ReglaNegocioException("El perfil no existe.");
    }
}
