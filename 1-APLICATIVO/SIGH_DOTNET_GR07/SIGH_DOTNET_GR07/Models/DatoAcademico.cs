// SIGH - Hospital General Monster Salud
// Talleres Login, CRUD MVC y Reportes con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Personal
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGH_DOTNET_GR07.Models;

/// <summary>Dato académico de un empleado (tabla PEACA_ACADE). Un empleado puede registrar varios.</summary>
[Table("PEACA_ACADE")]
public class DatoAcademico
{
    [Key]
    [Column("PEACA_CODIGO")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Codigo { get; set; }

    [Column("PEEMP_CODIGO", TypeName = "char(10)")]
    public string CodigoEmpleado { get; set; } = "";

    [Column("PENIV_CODIGO", TypeName = "char(1)")]
    public string CodigoNivel { get; set; } = "";

    [Column("PEACA_INSTIT", TypeName = "varchar(100)")]
    public string Institucion { get; set; } = "";

    [Column("PEACA_TITULO", TypeName = "varchar(100)")]
    public string Titulo { get; set; } = "";
}
