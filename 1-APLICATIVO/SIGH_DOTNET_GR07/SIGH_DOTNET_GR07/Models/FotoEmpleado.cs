// SIGH - Hospital General Monster Salud
// Talleres Login, CRUD MVC y Reportes con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Personal
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGH_DOTNET_GR07.Models;

/// <summary>
/// Fotografía de un empleado (tabla PEFOT_FOTO). Va en una tabla aparte para que el listado de
/// empleados no cargue las imágenes; hay como máximo una foto por empleado.
/// </summary>
[Table("PEFOT_FOTO")]
public class FotoEmpleado
{
    [Key]
    [Column("PEEMP_CODIGO", TypeName = "char(10)")]
    public string CodigoEmpleado { get; set; } = "";

    [Column("PEFOT_IMAGEN", TypeName = "varbinary(max)")]
    public byte[] Imagen { get; set; } = [];

    [Column("PEFOT_TIPO", TypeName = "varchar(20)")]
    public string Tipo { get; set; } = "";

    [Column("PEFOT_FECHA")]
    public DateTime Fecha { get; set; }
}
