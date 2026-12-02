// SIGH - Hospital General Monster Salud
// Taller 3: Reportes en ASP.NET Core con SQL Server - Grupo GR07
// Subsistema de Personal
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SIGH_DOTNET_GR07.Data;
using SIGH_DOTNET_GR07.Dtos;

namespace SIGH_DOTNET_GR07.Services;

/// <summary>Filtro de la pantalla: nombre en la URL y etiqueta que se imprime en el encabezado del reporte.</summary>
public record FiltroReporte(string Url, string Etiqueta);

/// <summary>Columna de la vista previa: propiedad de la fila (en camelCase, como llega al JSON) y título.</summary>
public record ColumnaReporte(string Campo, string Titulo);

/// <summary>Valores de los filtros ya validados. Vacío o null significa "todos".</summary>
public class FiltrosReporte
{
    public string Departamento { get; set; } = "";
    public string CargoDepartamento { get; set; } = "";
    public string Cargo { get; set; } = "";
    public string Estado { get; set; } = "";
    public string Genero { get; set; } = "";
    public string EstadoCivil { get; set; } = "";
    public string TipoSangre { get; set; } = "";
    public DateTime? FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }
    public string Buscar { get; set; } = "";

    /// <summary>Texto de los filtros aplicados, p. ej. "Departamento: Hospitalización · Estado: Activo".</summary>
    public string Descripcion { get; set; } = "";
}

/// <summary>Fila del reporte de departamentos.</summary>
public class DepartamentoReporte
{
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int Cargos { get; set; }
    public int Empleados { get; set; }
}

/// <summary>Fila del reporte de cargos por departamento.</summary>
public class CargoReporte
{
    public string CodigoDepartamento { get; set; } = "";
    public string Departamento { get; set; } = "";
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int Empleados { get; set; }
}

/// <summary>Fila del listado de empleados (también sirve para elegir el empleado de la ficha).</summary>
public class EmpleadoReporte
{
    public string Codigo { get; set; } = "";
    public string Cedula { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string CodigoDepartamento { get; set; } = "";
    public string Departamento { get; set; } = "";
    public string CodigoCargo { get; set; } = "";
    public string Cargo { get; set; } = "";
    public string? Telefono { get; set; }
    public string Email { get; set; } = "";
    public string Estado { get; set; } = "";
    public string CodigoGenero { get; set; } = "";
    public string Genero { get; set; } = "";
    public string? CodigoEstadoCivil { get; set; }
    public string? EstadoCivil { get; set; }
    public string? CodigoTipoSangre { get; set; }
    public decimal? Peso { get; set; }
    public decimal? Estatura { get; set; }
    public DateTime FechaNacimiento { get; set; }
}

/// <summary>Datos de la ficha de un empleado.</summary>
public class FichaReporte
{
    public EmpleadoReporte Empleado { get; set; } = new();
    public string? Direccion { get; set; }
    public string? RegistroProfesional { get; set; }
    public string? Usuario { get; set; }
    public string? EstadoCuenta { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public List<string> Perfiles { get; set; } = new();
    public List<AcademicoDto> Academicos { get; set; } = new();
    public List<FamiliarDto> Familiares { get; set; } = new();
}

/// <summary>Resultado de la vista previa paginada.</summary>
public record VistaPreviaDto(List<ColumnaReporte> Columnas, IEnumerable<object> Filas, int Total, int Pagina, int Paginas,
    int Tamano, string Filtros);

/// <summary>
/// Filtros, búsqueda y consultas del módulo de reportes (opción R001).
/// La vista previa y los archivos PDF/Excel usan la MISMA consulta (los métodos Consulta...), así la tabla
/// que ve el usuario y el archivo que descarga siempre tienen las mismas filas.
/// </summary>
public class ReporteServicio(SighDbContext db)
{
    public const string Modulo = "REPORTES";

    private static readonly FiltroReporte Departamento = new("departamento", "Departamento");
    private static readonly FiltroReporte Cargo = new("cargo", "Cargo");
    private static readonly FiltroReporte Estado = new("estado", "Estado");
    private static readonly FiltroReporte Genero = new("genero", "Género");
    private static readonly FiltroReporte EstadoCivil = new("estadoCivil", "Estado civil");
    private static readonly FiltroReporte TipoSangre = new("tipoSangre", "Tipo de sangre");
    private static readonly FiltroReporte FechaDesde = new("fechaDesde", "Nacidos desde");
    private static readonly FiltroReporte FechaHasta = new("fechaHasta", "Nacidos hasta");
    private static readonly FiltroReporte Buscar = new("buscar", "Búsqueda");

    /// <summary>Filtros que acepta cada reporte.</summary>
    private static readonly Dictionary<string, List<FiltroReporte>> Filtros = new()
    {
        ["departamentos"] = [Buscar],
        ["cargos"] = [Departamento, Buscar],
        ["empleados"] = [Departamento, Cargo, Estado, Genero, EstadoCivil, TipoSangre, FechaDesde, FechaHasta, Buscar]
    };

    public static readonly Dictionary<string, string> Titulos = new()
    {
        ["departamentos"] = "Reporte de departamentos",
        ["cargos"] = "Reporte de cargos por departamento",
        ["empleados"] = "Listado de empleados",
        ["ficha"] = "Ficha del empleado"
    };

    private static readonly Dictionary<string, List<ColumnaReporte>> Columnas = new()
    {
        ["departamentos"] = [new("codigo", "Código"), new("descripcion", "Departamento"), new("cargos", "N.º de cargos"),
            new("empleados", "Empleados activos")],
        ["cargos"] = [new("departamento", "Departamento"), new("codigo", "Código"), new("descripcion", "Cargo"),
            new("empleados", "Empleados activos")],
        ["empleados"] = [new("codigo", "Código"), new("cedula", "Cédula"), new("apellidos", "Apellidos"), new("nombres", "Nombres"),
            new("departamento", "Departamento"), new("cargo", "Cargo"), new("telefono", "Teléfono"), new("email", "Email"),
            new("estado", "Estado")]
    };

    private static readonly Regex Codigo = new("^[A-Z0-9]{1,3}$");
    private static readonly Regex CodigoCargo = new("^[A-Z0-9]{1,3}\\|[A-Z0-9]{1,3}$");

    public static bool Existe(string reporte) => Filtros.ContainsKey(reporte);

    /// <summary>Valores de los combos de cada filtro.</summary>
    public async Task<Dictionary<string, object>> CatalogosAsync() => new()
    {
        ["departamento"] = await db.Departamentos.AsNoTracking().OrderBy(d => d.Descripcion)
            .Select(d => new { codigo = d.CodigoDepartamento, descripcion = d.Descripcion }).ToListAsync(),
        ["cargo"] = await db.Cargos.AsNoTracking().OrderBy(c => c.Departamento.Descripcion).ThenBy(c => c.Descripcion)
            .Select(c => new
            {
                codigo = c.CodigoDepartamento + "|" + c.CodigoCargo,
                descripcion = c.Descripcion,
                departamento = c.CodigoDepartamento,
                nombreDepartamento = c.Departamento.Descripcion
            }).ToListAsync(),
        ["estado"] = new[] { new { codigo = "A", descripcion = "Activo" }, new { codigo = "I", descripcion = "Inactivo" } },
        ["genero"] = await db.Generos.AsNoTracking().OrderBy(g => g.Descripcion)
            .Select(g => new { codigo = g.CodigoGenero, descripcion = g.Descripcion }).ToListAsync(),
        ["estadoCivil"] = await db.EstadosCiviles.AsNoTracking().OrderBy(e => e.Descripcion)
            .Select(e => new { codigo = e.CodigoEstadoCivil, descripcion = e.Descripcion }).ToListAsync(),
        ["tipoSangre"] = await db.TiposSangre.AsNoTracking().OrderBy(t => t.CodigoTipoSangre)
            .Select(t => new { codigo = t.CodigoTipoSangre, descripcion = t.Descripcion }).ToListAsync()
    };

    /// <summary>
    /// Lee y valida los filtros que llegan en la URL (departamento=HOS, buscar=ana...). Solo se aceptan los del
    /// reporte; los demás se ignoran. Un código que no existe se rechaza con ReglaNegocioException.
    /// </summary>
    public async Task<FiltrosReporte> FiltrosAsync(string reporte, IQueryCollection url)
    {
        var f = new FiltrosReporte();
        var partes = new List<string>();
        foreach (FiltroReporte filtro in Filtros[reporte])
        {
            string v = url[filtro.Url].ToString().Trim();
            if (v.Length > 60)
            {
                throw new ReglaNegocioException(filtro.Etiqueta + ": el valor es demasiado largo.");
            }
            if (v.Length == 0)
            {
                continue;
            }
            string texto;
            if (filtro == Buscar)
            {
                f.Buscar = v;
                texto = "\"" + v + "\"";
            }
            else if (filtro == FechaDesde || filtro == FechaHasta)
            {
                if (!DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fecha))
                {
                    throw new ReglaNegocioException(filtro.Etiqueta + ": la fecha debe tener el formato AAAA-MM-DD.");
                }
                if (filtro == FechaDesde) { f.FechaDesde = fecha; } else { f.FechaHasta = fecha; }
                texto = fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            else
            {
                v = v.ToUpperInvariant();
                if (filtro == Estado)
                {
                    if (v != "A" && v != "I")
                    {
                        throw new ReglaNegocioException("El estado debe ser A (activo) o I (inactivo).");
                    }
                    f.Estado = v;
                    texto = v == "A" ? "Activo" : "Inactivo";
                }
                else if (filtro == TipoSangre)
                {
                    texto = Nombre(await db.TiposSangre.Where(t => t.CodigoTipoSangre == v).Select(t => t.Descripcion)
                        .FirstOrDefaultAsync(), filtro, v);
                    f.TipoSangre = v;
                }
                else if (filtro == Cargo)
                {
                    if (!CodigoCargo.IsMatch(v))
                    {
                        throw new ReglaNegocioException("Cargo: el valor " + v + " no existe.");
                    }
                    string[] dc = v.Split('|');
                    texto = Nombre(await db.Cargos.Where(c => c.CodigoDepartamento == dc[0] && c.CodigoCargo == dc[1])
                        .Select(c => c.Descripcion).FirstOrDefaultAsync(), filtro, v);
                    f.CargoDepartamento = dc[0];
                    f.Cargo = dc[1];
                }
                else
                {
                    if (!Codigo.IsMatch(v))
                    {
                        throw new ReglaNegocioException(filtro.Etiqueta + ": el valor " + v + " no existe.");
                    }
                    if (filtro == Departamento)
                    {
                        texto = Nombre(await db.Departamentos.Where(d => d.CodigoDepartamento == v).Select(d => d.Descripcion)
                            .FirstOrDefaultAsync(), filtro, v);
                        f.Departamento = v;
                    }
                    else if (filtro == Genero)
                    {
                        texto = Nombre(await db.Generos.Where(g => g.CodigoGenero == v).Select(g => g.Descripcion)
                            .FirstOrDefaultAsync(), filtro, v);
                        f.Genero = v;
                    }
                    else
                    {
                        texto = Nombre(await db.EstadosCiviles.Where(e => e.CodigoEstadoCivil == v).Select(e => e.Descripcion)
                            .FirstOrDefaultAsync(), filtro, v);
                        f.EstadoCivil = v;
                    }
                }
            }
            partes.Add(filtro.Etiqueta + ": " + texto);
        }
        f.Descripcion = string.Join(" · ", partes);
        return f;
    }

    // ---------------------------------------------------------------- consultas

    /// <summary>Departamentos con su número de cargos y de empleados activos.</summary>
    public IQueryable<DepartamentoReporte> ConsultaDepartamentos(FiltrosReporte f)
    {
        var q = db.Departamentos.AsNoTracking().AsQueryable();
        if (f.Buscar.Length > 0)
        {
            q = q.Where(d => (d.CodigoDepartamento + " " + d.Descripcion).Contains(f.Buscar));
        }
        return q.OrderBy(d => d.Descripcion).Select(d => new DepartamentoReporte
        {
            Codigo = d.CodigoDepartamento,
            Descripcion = d.Descripcion,
            Cargos = db.Cargos.Count(c => c.CodigoDepartamento == d.CodigoDepartamento),
            Empleados = db.Empleados.Count(e => e.CodigoDepartamento == d.CodigoDepartamento && e.EstadoEmpleado == "A")
        });
    }

    /// <summary>Cargos de cada departamento con sus empleados activos.</summary>
    public IQueryable<CargoReporte> ConsultaCargos(FiltrosReporte f)
    {
        var q = db.Cargos.AsNoTracking().AsQueryable();
        if (f.Departamento.Length > 0)
        {
            q = q.Where(c => c.CodigoDepartamento == f.Departamento);
        }
        if (f.Buscar.Length > 0)
        {
            q = q.Where(c => (c.Departamento.Descripcion + " " + c.CodigoCargo + " " + c.Descripcion).Contains(f.Buscar));
        }
        return q.OrderBy(c => c.Departamento.Descripcion).ThenBy(c => c.Descripcion).Select(c => new CargoReporte
        {
            CodigoDepartamento = c.CodigoDepartamento,
            Departamento = c.Departamento.Descripcion,
            Codigo = c.CodigoCargo,
            Descripcion = c.Descripcion,
            Empleados = db.Empleados.Count(e => e.CodigoDepartamento == c.CodigoDepartamento && e.CodigoCargo == c.CodigoCargo
                                                && e.EstadoEmpleado == "A")
        });
    }

    /// <summary>Empleados con departamento, cargo, género y estado civil. La búsqueda recorre todos los campos.</summary>
    public IQueryable<EmpleadoReporte> ConsultaEmpleados(FiltrosReporte f)
    {
        var q = from e in db.Empleados.AsNoTracking()
                join c in db.Cargos on new { D = e.CodigoDepartamento, C = e.CodigoCargo } equals new { D = c.CodigoDepartamento, C = c.CodigoCargo }
                join d in db.Departamentos on e.CodigoDepartamento equals d.CodigoDepartamento
                join g in db.Generos on e.CodigoGenero equals g.CodigoGenero
                join ec in db.EstadosCiviles on e.CodigoEstadoCivil equals ec.CodigoEstadoCivil into civiles
                from ec in civiles.DefaultIfEmpty()
                select new EmpleadoReporte
                {
                    Codigo = e.CodigoEmpleado,
                    Cedula = e.Cedula,
                    Apellidos = e.Apellidos,
                    Nombres = e.Nombres,
                    CodigoDepartamento = e.CodigoDepartamento,
                    Departamento = d.Descripcion,
                    CodigoCargo = e.CodigoCargo,
                    Cargo = c.Descripcion,
                    Telefono = e.Telefono,
                    Email = e.Email,
                    Estado = e.EstadoEmpleado,
                    CodigoGenero = e.CodigoGenero,
                    Genero = g.Descripcion,
                    CodigoEstadoCivil = e.CodigoEstadoCivil,
                    EstadoCivil = ec == null ? null : ec.Descripcion,
                    CodigoTipoSangre = e.CodigoTipoSangre,
                    Peso = e.Peso,
                    Estatura = e.Estatura,
                    FechaNacimiento = e.FechaNacimiento
                };

        if (f.Departamento.Length > 0) { q = q.Where(e => e.CodigoDepartamento == f.Departamento); }
        if (f.Cargo.Length > 0) { q = q.Where(e => e.CodigoDepartamento == f.CargoDepartamento && e.CodigoCargo == f.Cargo); }
        if (f.Estado.Length > 0) { q = q.Where(e => e.Estado == f.Estado); }
        if (f.Genero.Length > 0) { q = q.Where(e => e.CodigoGenero == f.Genero); }
        if (f.EstadoCivil.Length > 0) { q = q.Where(e => e.CodigoEstadoCivil == f.EstadoCivil); }
        if (f.TipoSangre.Length > 0) { q = q.Where(e => e.CodigoTipoSangre == f.TipoSangre); }
        if (f.FechaDesde is not null) { q = q.Where(e => e.FechaNacimiento >= f.FechaDesde); }
        if (f.FechaHasta is not null) { q = q.Where(e => e.FechaNacimiento <= f.FechaHasta); }
        if (f.Buscar.Length > 0)
        {
            q = q.Where(e => (e.Codigo + " " + e.Cedula + " " + e.Apellidos + " " + e.Nombres + " " + e.Departamento + " "
                              + e.Cargo + " " + (e.Telefono ?? "") + " " + e.Email + " " + e.Genero + " " + (e.EstadoCivil ?? "") + " " + (e.CodigoTipoSangre ?? "") + " "
                              + (e.Estado == "A" ? "Activo" : "Inactivo")).Contains(f.Buscar));
        }
        return q.OrderBy(e => e.Departamento).ThenBy(e => e.Apellidos).ThenBy(e => e.Nombres);
    }

    /// <summary>Ficha de un empleado con su cuenta de usuario y perfiles vigentes (null si no existe).</summary>
    public async Task<FichaReporte?> FichaAsync(string codigo)
    {
        EmpleadoReporte? e = await ConsultaEmpleados(new FiltrosReporte()).FirstOrDefaultAsync(x => x.Codigo == codigo);
        if (e is null)
        {
            return null;
        }
        var extra = await db.Empleados.AsNoTracking().Where(x => x.CodigoEmpleado == codigo)
            .Select(x => new { x.Direccion, x.RegistroProfesional }).FirstAsync();
        var cuenta = await db.Usuarios.AsNoTracking().Where(u => u.CodigoEmpleado == codigo)
            .Select(u => new
            {
                u.CodigoUsuario,
                Estado = u.Estado.DescripcionEstado,
                u.UltimoAcceso,
                Perfiles = u.Perfiles.Where(p => p.FechaRetiro == null).Select(p => p.Perfil.DescripcionPerfil).ToList()
            }).FirstOrDefaultAsync();
        return new FichaReporte
        {
            Empleado = e,
            Direccion = extra.Direccion,
            RegistroProfesional = extra.RegistroProfesional,
            Usuario = cuenta?.CodigoUsuario,
            EstadoCuenta = cuenta?.Estado,
            UltimoAcceso = cuenta?.UltimoAcceso,
            Perfiles = cuenta?.Perfiles ?? new List<string>(),
            Academicos = await (from a in db.DatosAcademicos.AsNoTracking()
                                join n in db.NivelesEstudio on a.CodigoNivel equals n.CodigoNivel
                                where a.CodigoEmpleado == codigo
                                orderby a.Codigo
                                select new AcademicoDto(a.CodigoNivel, n.Descripcion, a.Institucion, a.Titulo)).ToListAsync(),
            Familiares = (await (from x in db.Familiares.AsNoTracking()
                                 join p in db.Parentescos on x.CodigoParentesco equals p.CodigoParentesco
                                 where x.CodigoEmpleado == codigo
                                 orderby x.Codigo
                                 select new { x.CodigoParentesco, Parentesco = p.Descripcion, x.Apellidos, x.Nombres, x.FechaNacimiento })
                          .ToListAsync())
                .Select(x => new FamiliarDto(x.CodigoParentesco, x.Parentesco, x.Apellidos, x.Nombres,
                    x.FechaNacimiento.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))).ToList()
        };
    }

    // ---------------------------------------------------------------- vista previa

    /// <summary>Página de la vista previa con la misma consulta del reporte.</summary>
    public async Task<VistaPreviaDto> VistaPreviaAsync(string reporte, IQueryCollection url, int pagina, int tamano)
    {
        FiltrosReporte f = await FiltrosAsync(reporte, url);
        int tam = Math.Clamp(tamano, 5, 100);
        return reporte switch
        {
            "departamentos" => await PaginarAsync(reporte, ConsultaDepartamentos(f), f, pagina, tam),
            "cargos" => await PaginarAsync(reporte, ConsultaCargos(f), f, pagina, tam),
            _ => await PaginarAsync(reporte, ConsultaEmpleados(f), f, pagina, tam)
        };
    }

    private static async Task<VistaPreviaDto> PaginarAsync<T>(string reporte, IQueryable<T> consulta, FiltrosReporte f,
        int pagina, int tam) where T : class
    {
        int total = await consulta.CountAsync();
        int paginas = Math.Max(1, (total + tam - 1) / tam);
        int pag = Math.Clamp(pagina, 1, paginas);
        List<T> filas = await consulta.Skip((pag - 1) * tam).Take(tam).ToListAsync();
        return new VistaPreviaDto(Columnas[reporte], filas, total, pag, paginas, tam, f.Descripcion);
    }

    private static string Nombre(string? descripcion, FiltroReporte filtro, string codigo) =>
        descripcion ?? throw new ReglaNegocioException(filtro.Etiqueta + ": el valor " + codigo + " no existe.");
}
