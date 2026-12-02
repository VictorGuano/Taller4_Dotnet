// SIGH - Hospital General Monster Salud
// Talleres Login, CRUD MVC y Reportes con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Personal
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGH_DOTNET_GR07.Models;

/// <summary>Familiar de un empleado (tabla PEFAM_FAMIL). Un empleado puede registrar varios.</summary>
[Table("PEFAM_FAMIL")]
public class Familiar
{
    [Key]
    [Column("PEFAM_CODIGO")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Codigo { get; set; }

    [Column("PEEMP_CODIGO", TypeName = "char(10)")]
    public string CodigoEmpleado { get; set; } = "";

    [Column("PEPAR_CODIGO", TypeName = "char(1)")]
    public string CodigoParentesco { get; set; } = "";

    [Column("PEFAM_APELLI", TypeName = "varchar(60)")]
    public string Apellidos { get; set; } = "";

    [Column("PEFAM_NOMBRE", TypeName = "varchar(60)")]
    public string Nombres { get; set; } = "";

    [Column("PEFAM_FECNAC", TypeName = "date")]
    public DateTime FechaNacimiento { get; set; }
}
