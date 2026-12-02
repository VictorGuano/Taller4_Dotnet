// SIGH - Hospital General Monster Salud
// Taller 3: Reportes en ASP.NET Core con SQL Server - Grupo GR07
// Subsistema de Personal
using System.Globalization;
using ClosedXML.Excel;
using SIGH_DOTNET_GR07.Dtos;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace SIGH_DOTNET_GR07.Services;

/// <summary>
/// Arma los archivos de los reportes: PDF con iTextSharp (igual que el proyecto de referencia) y Excel con ClosedXML.
/// Todos los PDF llevan el mismo encabezado (hospital, título, filtros, usuario y fecha) y pie (página X de Y).
/// </summary>
public class ReporteArchivoServicio
{
    // Paleta institucional del SIGH
    private static readonly BaseColor Azul900 = new(8, 42, 82);
    private static readonly BaseColor Azul700 = new(11, 92, 173);
    private static readonly BaseColor Azul100 = new(227, 239, 251);
    private static readonly BaseColor Gris = new(100, 110, 125);
    private static readonly BaseColor Linea = new(205, 214, 226);
    private static readonly BaseColor Cebra = new(246, 249, 253);

    /// <summary>Colores de las barras y porciones de los gráficos.</summary>
    private static readonly BaseColor[] Serie =
    [
        new(11, 92, 173), new(47, 139, 230), new(22, 163, 74), new(234, 179, 8), new(220, 38, 38),
        new(124, 58, 237), new(14, 165, 233), new(249, 115, 22), new(100, 116, 139)
    ];

    private static Font Fuente(float tamano, int estilo = Font.NORMAL, BaseColor? color = null) =>
        FontFactory.GetFont(FontFactory.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED, tamano, estilo, color ?? BaseColor.Black);

    private static string Ahora => DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    // ======================================================================= PDF

    /// <summary>Datos comunes del encabezado.</summary>
    public record Encabezado(string Titulo, string Filtros, string Usuario);

    public byte[] PdfDepartamentos(List<DepartamentoReporte> filas, Encabezado enc) => Pdf(enc, false, (doc, w) =>
    {
        if (SinDatos(doc, filas.Count)) { return; }
        PdfPTable t = Tabla([14, 46, 20, 20], "Código", "Departamento", "N.º de cargos", "Empleados activos");
        int i = 0;
        foreach (DepartamentoReporte d in filas)
        {
            Fila(t, i++, (d.Codigo, Element.ALIGN_CENTER), (d.Descripcion, Element.ALIGN_LEFT),
                (d.Cargos.ToString(), Element.ALIGN_CENTER), (d.Empleados.ToString(), Element.ALIGN_CENTER));
        }
        Total(t, 2, "Total: " + filas.Count + " departamentos", filas.Sum(d => d.Cargos).ToString(), filas.Sum(d => d.Empleados).ToString());
        doc.Add(t);
        Grafico(doc, w, "Empleados activos por departamento",
            filas.Select(d => (d.Descripcion, (double)d.Empleados)).ToList(), barras: true);
    });

    public byte[] PdfCargos(List<CargoReporte> filas, Encabezado enc) => Pdf(enc, false, (doc, w) =>
    {
        if (SinDatos(doc, filas.Count)) { return; }
        PdfPTable t = Tabla([16, 60, 24], "Código", "Cargo", "Empleados activos");
        foreach (var grupo in filas.GroupBy(c => c.Departamento))
        {
            var titulo = new PdfPCell(new Phrase(grupo.Key, Fuente(10, Font.BOLD, Azul900)))
            {
                Colspan = 3, BackgroundColor = Azul100, BorderColor = Linea, Padding = 5
            };
            t.AddCell(titulo);
            int i = 0;
            foreach (CargoReporte c in grupo)
            {
                Fila(t, i++, (c.Codigo, Element.ALIGN_CENTER), (c.Descripcion, Element.ALIGN_LEFT), (c.Empleados.ToString(), Element.ALIGN_CENTER));
            }
            var sub = new PdfPCell(new Phrase("Subtotal " + grupo.Key + ": " + grupo.Count() + " cargo(s)", Fuente(9, Font.ITALIC, Gris)))
            {
                Colspan = 2, HorizontalAlignment = Element.ALIGN_RIGHT, BorderColor = Linea, Padding = 4
            };
            t.AddCell(sub);
            t.AddCell(new PdfPCell(new Phrase(grupo.Sum(c => c.Empleados).ToString(), Fuente(9, Font.BOLDITALIC, Gris)))
            {
                HorizontalAlignment = Element.ALIGN_CENTER, BorderColor = Linea, Padding = 4
            });
        }
        Total(t, 2, "Total general: " + filas.Count + " cargos en " + filas.Select(c => c.Departamento).Distinct().Count() + " departamentos",
            filas.Sum(c => c.Empleados).ToString());
        doc.Add(t);
    });

    public byte[] PdfEmpleados(List<EmpleadoReporte> filas, Encabezado enc) => Pdf(enc, true, (doc, w) =>
    {
        if (SinDatos(doc, filas.Count)) { return; }
        PdfPTable t = Tabla([10, 10, 15, 15, 13, 13, 9, 17, 7],
            "Código", "Cédula", "Apellidos", "Nombres", "Departamento", "Cargo", "Teléfono", "Email", "Estado");
        int i = 0;
        foreach (EmpleadoReporte e in filas)
        {
            Fila(t, i++, (e.Codigo, Element.ALIGN_CENTER), (e.Cedula, Element.ALIGN_CENTER), (e.Apellidos, Element.ALIGN_LEFT),
                (e.Nombres, Element.ALIGN_LEFT), (e.Departamento, Element.ALIGN_LEFT), (e.Cargo, Element.ALIGN_LEFT),
                (e.Telefono ?? "—", Element.ALIGN_CENTER), (e.Email, Element.ALIGN_LEFT),
                (e.Estado == "A" ? "Activo" : "Inactivo", Element.ALIGN_CENTER));
        }
        int activos = filas.Count(e => e.Estado == "A");
        Total(t, 9, "Total: " + filas.Count + " empleados · " + activos + " activos · " + (filas.Count - activos) + " inactivos");
        doc.Add(t);
        Grafico(doc, w, "Empleados por departamento",
            filas.GroupBy(e => e.Departamento).Select(g => (g.Key, (double)g.Count())).ToList(), barras: false);
    });

    public byte[] PdfFicha(FichaReporte f, Encabezado enc) => Pdf(enc, false, (doc, w) =>
    {
        EmpleadoReporte e = f.Empleado;
        var nombre = new Paragraph(e.Apellidos + " " + e.Nombres, Fuente(16, Font.BOLD, Azul900)) { SpacingAfter = 2 };
        doc.Add(nombre);
        doc.Add(new Paragraph(e.Cargo + " · " + e.Departamento + " · Código " + e.Codigo, Fuente(10, Font.NORMAL, Gris)) { SpacingAfter = 10 });

        int edad = DateTime.Today.Year - e.FechaNacimiento.Year - (DateTime.Today.DayOfYear < e.FechaNacimiento.DayOfYear ? 1 : 0);
        Seccion(doc, "Datos personales",
            ("Cédula", e.Cedula), ("Apellidos", e.Apellidos), ("Nombres", e.Nombres),
            ("Fecha de nacimiento", e.FechaNacimiento.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + " (" + edad + " años)"),
            ("Género", e.Genero), ("Estado civil", e.EstadoCivil ?? "—"), ("Tipo de sangre", e.CodigoTipoSangre ?? "—"),
            ("Peso", e.Peso is null ? "—" : e.Peso.Value.ToString("0.##", CultureInfo.InvariantCulture) + " kg"),
            ("Estatura", e.Estatura is null ? "—" : e.Estatura.Value.ToString("0.00", CultureInfo.InvariantCulture) + " m"));
        Seccion(doc, "Datos profesionales",
            ("Departamento", e.Departamento), ("Cargo", e.Cargo), ("Registro profesional", f.RegistroProfesional ?? "—"),
            ("Estado", e.Estado == "A" ? "Activo" : "Inactivo"));
        Grilla(doc, "Datos académicos", [8, 24, 36, 32], ["#", "Nivel de estudio", "Institución", "Título obtenido"],
            f.Academicos.Select((a, i) => new[] { (i + 1).ToString(CultureInfo.InvariantCulture), a.Nivel ?? "", a.Institucion ?? "", a.Titulo ?? "" }).ToList(),
            "El empleado no tiene datos académicos registrados.");
        Seccion(doc, "Contacto",
            ("Email", e.Email), ("Teléfono", e.Telefono ?? "—"), ("Dirección", f.Direccion ?? "—"));
        Grilla(doc, "Datos familiares", [8, 18, 27, 27, 20], ["#", "Parentesco", "Apellidos", "Nombres", "Fecha nac."],
            f.Familiares.Select((x, i) => new[] { (i + 1).ToString(CultureInfo.InvariantCulture), x.Parentesco ?? "", x.Apellidos ?? "", x.Nombres ?? "", x.FechaNacimiento ?? "" }).ToList(),
            "El empleado no tiene familiares registrados.");
        Seccion(doc, "Cuenta de usuario en el SIGH",
            ("Usuario", f.Usuario ?? "No tiene cuenta"), ("Estado de la cuenta", f.EstadoCuenta ?? "—"),
            ("Perfiles vigentes", f.Perfiles.Count == 0 ? "—" : string.Join(", ", f.Perfiles)),
            ("Último acceso", f.UltimoAcceso?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? "—"));
    });

    /// <summary>Crea el documento, registra el encabezado/pie de página y ejecuta el contenido.</summary>
    private static byte[] Pdf(Encabezado enc, bool horizontal, Action<Document, PdfWriter> contenido)
    {
        using var ms = new MemoryStream();
        Rectangle hoja = horizontal ? PageSize.A4.Rotate() : PageSize.A4;
        var doc = new Document(hoja, 36, 36, 118, 46);
        PdfWriter writer = PdfWriter.GetInstance(doc, ms);
        writer.PageEvent = new EncabezadoPie(enc);
        doc.AddTitle(enc.Titulo);
        doc.AddAuthor("SIGH - Hospital General Monster Salud");
        doc.AddCreator("SIGH GR07 - iTextSharp");
        doc.Open();
        contenido(doc, writer);
        doc.Close();
        return ms.ToArray();
    }

    /// <summary>Encabezado y pie de cada página. "Página X de Y" usa una plantilla que se completa al cerrar.</summary>
    private sealed class EncabezadoPie(Encabezado enc) : PdfPageEventHelper
    {
        private PdfTemplate? totalPaginas;
        private readonly BaseFont fuente = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
        private readonly BaseFont negrita = BaseFont.CreateFont(BaseFont.HELVETICA_BOLD, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);

        public override void OnOpenDocument(PdfWriter writer, Document document) =>
            totalPaginas = writer.DirectContent.CreateTemplate(40, 14);

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            PdfContentByte cb = writer.DirectContent;
            Rectangle p = document.PageSize;
            float izq = document.LeftMargin, der = p.Width - document.RightMargin, arriba = p.Height;

            // Franja azul con el nombre del hospital
            cb.SetColorFill(Azul900);
            cb.Rectangle(0, arriba - 46, p.Width, 46);
            cb.Fill();
            cb.SetColorFill(Azul700);
            cb.Rectangle(0, arriba - 50, p.Width, 4);
            cb.Fill();
            Texto(cb, negrita, 14, BaseColor.White, "HOSPITAL GENERAL MONSTER SALUD", izq, arriba - 24, Element.ALIGN_LEFT);
            Texto(cb, fuente, 8.5f, new BaseColor(200, 222, 247), "Sistema Integral de Gestión Hospitalaria (SIGH) · Subsistema de Personal",
                izq, arriba - 37, Element.ALIGN_LEFT);
            Texto(cb, fuente, 8.5f, BaseColor.White, "Generado: " + Ahora, der, arriba - 24, Element.ALIGN_RIGHT);
            Texto(cb, fuente, 8.5f, BaseColor.White, "Usuario: " + enc.Usuario, der, arriba - 37, Element.ALIGN_RIGHT);

            // Título y filtros del reporte
            Texto(cb, negrita, 15, Azul900, enc.Titulo.ToUpperInvariant(), izq, arriba - 76, Element.ALIGN_LEFT);
            string filtros = enc.Filtros.Length == 0 ? "Filtros: ninguno (todos los registros)" : "Filtros: " + enc.Filtros;
            Texto(cb, fuente, 9, Gris, Cortar(filtros, fuente, 9, der - izq), izq, arriba - 92, Element.ALIGN_LEFT);
            cb.SetColorStroke(Linea);
            cb.SetLineWidth(0.8f);
            cb.MoveTo(izq, arriba - 102);
            cb.LineTo(der, arriba - 102);
            cb.Stroke();

            // Pie de página
            cb.MoveTo(izq, 34);
            cb.LineTo(der, 34);
            cb.Stroke();
            Texto(cb, fuente, 8, Gris, "SIGH · Hospital General Monster Salud · GR07", izq, 22, Element.ALIGN_LEFT);
            string pagina = "Página " + writer.PageNumber + " de ";
            float ancho = fuente.GetWidthPoint(pagina, 8);
            Texto(cb, fuente, 8, Gris, pagina, der - 22 - ancho, 22, Element.ALIGN_LEFT);
            cb.AddTemplate(totalPaginas, der - 22, 22);
        }

        public override void OnCloseDocument(PdfWriter writer, Document document)
        {
            totalPaginas!.BeginText();
            totalPaginas.SetFontAndSize(fuente, 8);
            totalPaginas.SetColorFill(Gris);
            totalPaginas.SetTextMatrix(0, 0);
            totalPaginas.ShowText((writer.PageNumber - 1).ToString()); // al cerrar, PageNumber ya apunta a la página siguiente
            totalPaginas.EndText();
        }

        private static string Cortar(string texto, BaseFont f, float tamano, float ancho)
        {
            if (f.GetWidthPoint(texto, tamano) <= ancho) { return texto; }
            while (texto.Length > 4 && f.GetWidthPoint(texto + "...", tamano) > ancho) { texto = texto[..^1]; }
            return texto + "...";
        }
    }

    private static void Texto(PdfContentByte cb, BaseFont f, float tamano, BaseColor color, string texto, float x, float y, int alineacion)
    {
        cb.BeginText();
        cb.SetFontAndSize(f, tamano);
        cb.SetColorFill(color);
        cb.ShowTextAligned(alineacion, texto, x, y, 0);
        cb.EndText();
    }

    private static bool SinDatos(Document doc, int filas)
    {
        if (filas > 0) { return false; }
        doc.Add(new Paragraph("No hay registros para los filtros seleccionados.", Fuente(11, Font.ITALIC, Gris)) { SpacingBefore = 20 });
        return true;
    }

    private static PdfPTable Tabla(float[] anchos, params string[] titulos)
    {
        var t = new PdfPTable(anchos) { WidthPercentage = 100, HeaderRows = 1, SpacingAfter = 14 };
        foreach (string titulo in titulos)
        {
            t.AddCell(new PdfPCell(new Phrase(titulo, Fuente(9, Font.BOLD, BaseColor.White)))
            {
                BackgroundColor = Azul700, BorderColor = Azul700, HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_MIDDLE, Padding = 5
            });
        }
        return t;
    }

    private static void Fila(PdfPTable t, int indice, params (string Texto, int Alineacion)[] celdas)
    {
        foreach (var (texto, alineacion) in celdas)
        {
            t.AddCell(new PdfPCell(new Phrase(texto, Fuente(8.5f)))
            {
                BackgroundColor = indice % 2 == 1 ? Cebra : BaseColor.White, BorderColor = Linea,
                HorizontalAlignment = alineacion, VerticalAlignment = Element.ALIGN_MIDDLE, Padding = 4
            });
        }
    }

    /// <summary>Fila de totales: una celda con el texto que ocupa "columnas" y después los valores.</summary>
    private static void Total(PdfPTable t, int columnas, string texto, params string[] valores)
    {
        t.AddCell(new PdfPCell(new Phrase(texto, Fuente(9, Font.BOLD, Azul900)))
        {
            Colspan = columnas, BackgroundColor = Azul100, BorderColor = Linea, Padding = 5,
            HorizontalAlignment = valores.Length == 0 ? Element.ALIGN_LEFT : Element.ALIGN_RIGHT
        });
        foreach (string v in valores)
        {
            t.AddCell(new PdfPCell(new Phrase(v, Fuente(9, Font.BOLD, Azul900)))
            {
                BackgroundColor = Azul100, BorderColor = Linea, Padding = 5, HorizontalAlignment = Element.ALIGN_CENTER
            });
        }
    }

    private static void Seccion(Document doc, string titulo, params (string Campo, string Valor)[] datos)
    {
        var t = new PdfPTable([30, 70]) { WidthPercentage = 100, SpacingAfter = 12, KeepTogether = true };
        t.AddCell(new PdfPCell(new Phrase(titulo, Fuente(10, Font.BOLD, BaseColor.White)))
        {
            Colspan = 2, BackgroundColor = Azul700, BorderColor = Azul700, Padding = 5
        });
        foreach (var (campo, valor) in datos)
        {
            t.AddCell(new PdfPCell(new Phrase(campo, Fuente(9, Font.BOLD, Azul900))) { BackgroundColor = Azul100, BorderColor = Linea, Padding = 5 });
            t.AddCell(new PdfPCell(new Phrase(valor, Fuente(9.5f))) { BorderColor = Linea, Padding = 5 });
        }
        doc.Add(t);
    }

    /// <summary>Sección de la ficha con una tabla de varias filas (datos académicos o familiares).</summary>
    private static void Grilla(Document doc, string titulo, float[] anchos, string[] columnas, List<string[]> filas, string vacio)
    {
        var t = new PdfPTable(anchos) { WidthPercentage = 100, HeaderRows = 2, SpacingAfter = 12, KeepTogether = filas.Count < 15 };
        t.AddCell(new PdfPCell(new Phrase(titulo, Fuente(10, Font.BOLD, BaseColor.White)))
        {
            Colspan = anchos.Length, BackgroundColor = Azul700, BorderColor = Azul700, Padding = 5
        });
        foreach (string c in columnas)
        {
            t.AddCell(new PdfPCell(new Phrase(c, Fuente(9, Font.BOLD, Azul900)))
            {
                BackgroundColor = Azul100, BorderColor = Linea, Padding = 5, HorizontalAlignment = Element.ALIGN_CENTER
            });
        }
        if (filas.Count == 0)
        {
            t.AddCell(new PdfPCell(new Phrase(vacio, Fuente(9, Font.ITALIC, Gris))) { Colspan = anchos.Length, BorderColor = Linea, Padding = 5 });
        }
        int i = 0;
        foreach (string[] fila in filas)
        {
            Fila(t, i++, fila.Select((v, k) => (v, k == 0 ? Element.ALIGN_CENTER : Element.ALIGN_LEFT)).ToArray());
        }
        doc.Add(t);
    }

    /// <summary>
    /// Gráfico dibujado con PdfContentByte dentro de una plantilla que se agrega como imagen:
    /// barras verticales (departamentos) o pastel con leyenda (empleados).
    /// </summary>
    private static void Grafico(Document doc, PdfWriter writer, string titulo, List<(string Etiqueta, double Valor)> datos, bool barras)
    {
        if (datos.Count == 0 || datos.All(d => d.Valor <= 0)) { return; }
        BaseFont f = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
        BaseFont fb = BaseFont.CreateFont(BaseFont.HELVETICA_BOLD, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
        float ancho = doc.PageSize.Width - doc.LeftMargin - doc.RightMargin;
        float alto = 230;
        PdfTemplate g = writer.DirectContent.CreateTemplate(ancho, alto);
        g.SetColorStroke(Linea);
        g.SetLineWidth(0.8f);
        g.Rectangle(0.5f, 0.5f, ancho - 1, alto - 1);
        g.Stroke();
        Texto(g, fb, 11, Azul900, titulo, 14, alto - 22, Element.ALIGN_LEFT);
        double maximo = datos.Max(d => d.Valor);

        if (barras)
        {
            float x0 = 40, y0 = 46, areaAlto = alto - 90, areaAncho = ancho - 60;
            int escala = (int)Math.Max(4, Math.Ceiling(maximo / 4) * 4); // múltiplo de 4: las 5 líneas guía quedan en enteros
            // Líneas guía y escala del eje Y
            for (int k = 0; k <= 4; k++)
            {
                float y = y0 + areaAlto * k / 4;
                g.SetColorStroke(new BaseColor(230, 235, 242));
                g.MoveTo(x0, y); g.LineTo(x0 + areaAncho, y); g.Stroke();
                Texto(g, f, 7.5f, Gris, (escala * k / 4).ToString(CultureInfo.InvariantCulture), x0 - 6, y - 3, Element.ALIGN_RIGHT);
            }
            float paso = areaAncho / datos.Count;
            float barra = Math.Min(46, paso * 0.6f);
            for (int i = 0; i < datos.Count; i++)
            {
                float h = (float)(datos[i].Valor / escala) * areaAlto;
                float x = x0 + paso * i + (paso - barra) / 2;
                g.SetColorFill(Serie[i % Serie.Length]);
                g.Rectangle(x, y0, barra, h);
                g.Fill();
                Texto(g, fb, 8, Azul900, datos[i].Valor.ToString("0", CultureInfo.InvariantCulture), x + barra / 2, y0 + h + 4, Element.ALIGN_CENTER);
                string etiqueta = datos[i].Etiqueta;
                while (etiqueta.Length > 3 && f.GetWidthPoint(etiqueta, 7.5f) > paso - 4)
                {
                    etiqueta = etiqueta[..^2] + ".";
                }
                Texto(g, f, 7.5f, Gris, etiqueta, x + barra / 2, y0 - 13, Element.ALIGN_CENTER);
            }
            g.SetColorStroke(Gris);
            g.MoveTo(x0, y0); g.LineTo(x0 + areaAncho, y0); g.Stroke();
        }
        else
        {
            double total = datos.Sum(d => d.Valor);
            float r = 80, cx = 30 + r, cy = (alto - 30) / 2;
            float inicio = 90;
            for (int i = 0; i < datos.Count; i++)
            {
                float grados = (float)(datos[i].Valor / total * 360);
                g.SetColorFill(Serie[i % Serie.Length]);
                g.SetColorStroke(BaseColor.White);
                g.SetLineWidth(1.2f);
                if (datos.Count == 1)
                {
                    g.Circle(cx, cy, r);
                }
                else
                {
                    // Porción: centro -> borde -> arco (curvas de Bézier) -> centro
                    var curvas = PdfContentByte.BezierArc(cx - r, cy - r, cx + r, cy + r, inicio, grados);
                    g.MoveTo(cx, cy);
                    g.LineTo((float)curvas[0][0], (float)curvas[0][1]);
                    foreach (double[] c in curvas)
                    {
                        g.CurveTo((float)c[2], (float)c[3], (float)c[4], (float)c[5], (float)c[6], (float)c[7]);
                    }
                    g.ClosePath();
                }
                g.FillStroke();
                inicio += grados;
            }
            // Leyenda con cantidad y porcentaje
            float lx = cx + r + 40, ly = alto - 50;
            for (int i = 0; i < datos.Count; i++)
            {
                g.SetColorFill(Serie[i % Serie.Length]);
                g.Rectangle(lx, ly - i * 18, 10, 10);
                g.Fill();
                string pct = (datos[i].Valor / total * 100).ToString("0.0", CultureInfo.InvariantCulture);
                Texto(g, f, 9, BaseColor.Black, datos[i].Etiqueta + ": " + datos[i].Valor + " (" + pct + " %)", lx + 16, ly - i * 18 + 1, Element.ALIGN_LEFT);
            }
        }

        Image imagen = Image.GetInstance(g);
        imagen.Alignment = Element.ALIGN_CENTER;
        var contenedor = new PdfPTable(1) { WidthPercentage = 100, KeepTogether = true, SpacingBefore = 4 };
        contenedor.AddCell(new PdfPCell(imagen, false) { Border = Rectangle.NO_BORDER, Padding = 0 });
        doc.Add(contenedor);
    }

    // ======================================================================= Excel

    /// <summary>Hoja de Excel con título, filtros, encabezados, filas y una fila de totales.</summary>
    public byte[] Excel(Encabezado enc, string[] titulos, IEnumerable<object?[]> filas, object?[]? totales = null)
    {
        using var libro = new XLWorkbook();
        IXLWorksheet h = libro.Worksheets.Add("Reporte");
        int n = titulos.Length;
        h.Cell(1, 1).Value = "HOSPITAL GENERAL MONSTER SALUD - SIGH";
        h.Range(1, 1, 1, n).Merge().Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromArgb(8, 42, 82));
        h.Cell(2, 1).Value = enc.Titulo.ToUpperInvariant();
        h.Range(2, 1, 2, n).Merge().Style.Font.SetBold().Font.SetFontSize(12).Font.SetFontColor(XLColor.FromArgb(8, 42, 82));
        h.Cell(3, 1).Value = enc.Filtros.Length == 0 ? "Filtros: ninguno (todos los registros)" : "Filtros: " + enc.Filtros;
        h.Range(3, 1, 3, n).Merge().Style.Font.SetItalic().Font.SetFontColor(XLColor.FromArgb(100, 110, 125));
        h.Cell(4, 1).Value = "Generado: " + Ahora + " · Usuario: " + enc.Usuario;
        h.Range(4, 1, 4, n).Merge().Style.Font.SetFontColor(XLColor.FromArgb(100, 110, 125));

        const int inicio = 6;
        for (int c = 0; c < n; c++)
        {
            h.Cell(inicio, c + 1).Value = titulos[c];
        }
        h.Range(inicio, 1, inicio, n).Style.Font.SetBold().Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromArgb(11, 92, 173)).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        int fila = inicio + 1;
        foreach (object?[] valores in filas)
        {
            for (int c = 0; c < n; c++)
            {
                h.Cell(fila, c + 1).Value = XLCellValue.FromObject(valores[c]);
            }
            if ((fila - inicio) % 2 == 0)
            {
                h.Range(fila, 1, fila, n).Style.Fill.SetBackgroundColor(XLColor.FromArgb(246, 249, 253));
            }
            fila++;
        }
        if (fila == inicio + 1)
        {
            h.Cell(fila, 1).Value = "No hay registros para los filtros seleccionados.";
            h.Range(fila, 1, fila, n).Merge().Style.Font.SetItalic();
            fila++;
        }
        else if (totales is not null)
        {
            for (int c = 0; c < n; c++)
            {
                h.Cell(fila, c + 1).Value = XLCellValue.FromObject(totales[c]);
            }
            h.Range(fila, 1, fila, n).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromArgb(227, 239, 251));
            fila++;
        }
        h.Range(inicio, 1, fila - 1, n).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
            .Border.SetInsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorderColor(XLColor.FromArgb(205, 214, 226))
            .Border.SetOutsideBorderColor(XLColor.FromArgb(205, 214, 226));
        h.SheetView.FreezeRows(inicio);
        for (int c = 1; c <= n; c++)
        {
            h.Column(c).Width = Math.Clamp(Math.Max(titulos[c - 1].Length,
                h.Column(c).CellsUsed(x => x.Address.RowNumber >= inicio).Select(x => x.GetFormattedString().Length).DefaultIfEmpty(8).Max()) + 3, 8, 45);
        }
        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        return ms.ToArray();
    }
}
