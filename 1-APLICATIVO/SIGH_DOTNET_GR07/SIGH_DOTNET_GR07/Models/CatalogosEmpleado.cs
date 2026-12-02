// SIGH - Hospital General Monster Salud
// Talleres Login, CRUD MVC y Reportes con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Personal
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGH_DOTNET_GR07.Models;

/// <summary>Tipo de sangre (tabla PETSA_TIPSA): A+, A-, B+, B-, AB+, AB-, O+, O-.</summary>
[Table("PETSA_TIPSA")]
public class TipoSangre
{
    [Key]
    [Column("PETSA_CODIGO", TypeName = "varchar(3)")]
    public string CodigoTipoSangre { get; set; } = "";

    [Column("PETSA_DESCRI", TypeName = "varchar(10)")]
    public string Descripcion { get; set; } = "";
}

/// <summary>Nivel de estudio (tabla PENIV_NIVEL) de los datos académicos.</summary>
[Table("PENIV_NIVEL")]
public class NivelEstudio
{
    [Key]
    [Column("PENIV_CODIGO", TypeName = "char(1)")]
    public string CodigoNivel { get; set; } = "";

    [Column("PENIV_DESCRI", TypeName = "varchar(40)")]
    public string Descripcion { get; set; } = "";
}

/// <summary>Parentesco (tabla PEPAR_PAREN) de los datos familiares.</summary>
[Table("PEPAR_PAREN")]
public class Parentesco
{
    [Key]
    [Column("PEPAR_CODIGO", TypeName = "char(1)")]
    public string CodigoParentesco { get; set; } = "";

    [Column("PEPAR_DESCRI", TypeName = "varchar(20)")]
    public string Descripcion { get; set; } = "";
}
