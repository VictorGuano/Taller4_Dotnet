/* SIGH - Módulo de reportes (opción R001) | Taller 3: Reportes en ASP.NET Core con SQL Server - GR07 */
(function () {
    "use strict";
    const esc = SIGH.esc;

    /** Filtros disponibles: combo (se llena con /reportes/api/catalogos) o rango de fechas. */
    const FILTROS = {
        departamento: { etiqueta: "Departamento", tipo: "combo" },
        cargo: { etiqueta: "Cargo", tipo: "combo" },
        estado: { etiqueta: "Estado", tipo: "combo" },
        genero: { etiqueta: "Género", tipo: "combo" },
        estadoCivil: { etiqueta: "Estado civil", tipo: "combo" },
        tipoSangre: { etiqueta: "Tipo de sangre", tipo: "combo" },
        fechaNacimiento: { etiqueta: "Fecha de nacimiento", tipo: "rango", desde: "fechaDesde", hasta: "fechaHasta" }
    };

    const REPORTES = {
        departamentos: { titulo: "Departamentos", icono: "bi-building", api: "departamentos",
            texto: "Departamentos con su número de cargos y de empleados activos, con gráfico de barras.", filtros: [] },
        cargos: { titulo: "Cargos por departamento", icono: "bi-briefcase", api: "cargos",
            texto: "Cargos agrupados por departamento, con subtotales y total general.", filtros: ["departamento"] },
        empleados: { titulo: "Listado de empleados", icono: "bi-people", api: "empleados",
            texto: "Empleados con cédula, departamento, cargo, contacto y estado, con gráfico de pastel.",
            filtros: ["departamento", "cargo", "estado", "genero", "estadoCivil", "tipoSangre", "fechaNacimiento"] },
        ficha: { titulo: "Ficha del empleado", icono: "bi-person-vcard", api: "empleados", ficha: true,
            texto: "Datos personales, profesionales, académicos, familiares y de contacto de un empleado, con su cuenta de usuario y perfiles.",
            filtros: ["departamento", "cargo", "estado"] }
    };

    let catalogos = null;
    const estado = {}; // por reporte: { pagina, seleccionado }

    // ---------- Pestaña inicial y combo "Buscar reporte" ----------
    const tarjetas = document.getElementById("tarjetas");
    const combo = document.getElementById("cmbReporte");
    Object.keys(REPORTES).forEach(function (clave) {
        const r = REPORTES[clave];
        tarjetas.insertAdjacentHTML("beforeend",
            '<button type="button" class="tarjeta-rep" data-abrir="' + clave + '"><span class="icono"><i class="bi ' + r.icono +
            '"></i></span><h2>' + esc(r.titulo) + '</h2><p>' + esc(r.texto) + '</p></button>');
        combo.insertAdjacentHTML("beforeend", '<option value="' + clave + '">' + esc(r.titulo) + '</option>');
    });
    tarjetas.addEventListener("click", function (e) {
        const t = e.target.closest("[data-abrir]");
        if (t) { abrir(t.dataset.abrir); }
    });
    combo.addEventListener("change", function () {
        if (combo.value) { abrir(combo.value); }
    });
    document.getElementById("btnNueva").addEventListener("click", function () { activar("inicio"); combo.focus(); });
    document.getElementById("pestanas").addEventListener("click", function (e) {
        const cerrar = e.target.closest(".cerrar");
        const tab = e.target.closest(".tab");
        if (cerrar) { e.stopPropagation(); quitar(cerrar.dataset.cerrar); return; }
        if (tab) { activar(tab.dataset.hoja); }
    });

    function activar(clave) {
        document.querySelectorAll("#pestanas .tab").forEach(function (t) { t.classList.toggle("activa", t.dataset.hoja === clave); });
        document.querySelectorAll("#hojas .hoja").forEach(function (h) { h.classList.toggle("activa", h.dataset.hoja === clave); });
        combo.value = clave === "inicio" ? "" : clave;
    }

    function quitar(clave) {
        const tab = document.querySelector('#pestanas .tab[data-hoja="' + clave + '"]');
        const hoja = document.querySelector('#hojas .hoja[data-hoja="' + clave + '"]');
        const activa = tab.classList.contains("activa");
        tab.remove(); hoja.remove(); delete estado[clave];
        if (activa) { activar("inicio"); }
    }

    // ---------- Pestaña de un reporte ----------
    async function abrir(clave) {
        if (!document.querySelector('#hojas .hoja[data-hoja="' + clave + '"]')) {
            if (!catalogos) {
                try { catalogos = await SIGH.api("/reportes/api/catalogos"); }
                catch (err) { SIGH.error(err.message); return; }
            }
            crearHoja(clave);
        }
        activar(clave);
    }

    function crearHoja(clave) {
        const r = REPORTES[clave];
        estado[clave] = { pagina: 1, seleccionado: null };
        document.getElementById("btnNueva").insertAdjacentHTML("beforebegin",
            '<button class="tab" type="button" data-hoja="' + clave + '"><i class="bi ' + r.icono + '"></i> ' + esc(r.titulo) +
            '<span class="cerrar" data-cerrar="' + clave + '" title="Cerrar">&times;</span></button>');
        const filtrosHtml = r.filtros.length ? r.filtros.map(function (f) { return filtroHtml(clave, f); }).join("")
            : '<div class="sin-filtros">Este reporte no tiene filtros por campo; use la búsqueda.</div>';
        document.getElementById("hojas").insertAdjacentHTML("beforeend",
            '<div class="hoja" data-hoja="' + clave + '"><div class="area">' +
            '<div class="caja"><h3>Filtros: ' + esc(r.titulo) + '</h3>' +
            '<div class="lista-filtros">' + filtrosHtml + '</div>' +
            '<div class="busqueda-rep"><input class="form-control form-control-sm" type="search" maxlength="60" placeholder="Buscar en todos los campos" data-buscar>' +
            '<button class="btn btn-suave btn-sm" type="button" data-accion="buscar"><i class="bi bi-search"></i> Buscar</button></div>' +
            '<button class="btn btn-sigh btn-block mt-3" type="button" data-accion="generar"><i class="bi bi-file-earmark-bar-graph mr-1"></i> Generar reporte</button>' +
            (r.ficha ? '<div class="elegido" data-elegido>Seleccione un empleado en la vista previa.</div>' : '') +
            '<div class="acciones-exp">' +
            '<button class="btn btn-sigh btn-sm" type="button" data-accion="pdf"><i class="bi bi-file-earmark-pdf"></i> PDF</button>' +
            '<button class="btn btn-suave btn-sm" type="button" data-accion="excel"><i class="bi bi-file-earmark-excel"></i> Excel</button>' +
            '<button class="btn btn-suave btn-sm" type="button" data-accion="imprimir"><i class="bi bi-printer"></i> Imprimir</button>' +
            '</div></div>' +
            '<div class="caja vista"><h3>Vista previa: ' + esc(r.titulo) + '</h3>' +
            '<div class="tabla-vista"><table class="table tabla-sigh"><thead></thead><tbody></tbody></table></div>' +
            '<div class="pie-vista"><span class="info" data-info></span><div class="d-flex" style="gap:6px">' +
            '<button class="btn btn-suave btn-sm" type="button" data-accion="anterior" title="Página anterior"><i class="bi bi-chevron-left"></i></button>' +
            '<button class="btn btn-suave btn-sm" type="button" data-accion="siguiente" title="Página siguiente"><i class="bi bi-chevron-right"></i></button>' +
            '<button class="btn btn-outline-secondary btn-sm" type="button" data-accion="limpiar"><i class="bi bi-eraser"></i> Limpiar filtros</button>' +
            '</div></div></div></div></div>');
        const hoja = hojaDe(clave);
        hoja.addEventListener("change", function (e) {
            if (e.target.matches("[data-check]")) {
                e.target.closest(".filtro").classList.toggle("abierto", e.target.checked);
            }
            if (e.target.matches('[data-valor="departamento"]')) { llenarCargos(hoja); }
        });
        hoja.addEventListener("click", function (e) {
            const b = e.target.closest("[data-accion]");
            if (b) { accion(clave, b.dataset.accion); return; }
            const fila = e.target.closest("tr.elegible");
            if (fila) { elegir(clave, fila); }
        });
        hoja.querySelector("[data-buscar]").addEventListener("keydown", function (e) {
            if (e.key === "Enter") { e.preventDefault(); accion(clave, "buscar"); }
        });
        llenarCargos(hoja);
        generar(clave);
    }

    function filtroHtml(clave, f) {
        const def = FILTROS[f];
        const id = clave + "-" + f;
        let control;
        if (def.tipo === "rango") {
            control = '<div class="rango"><div><small>Desde</small><input class="form-control form-control-sm" type="date" data-valor="' + def.desde +
                '"></div><div><small>Hasta</small><input class="form-control form-control-sm" type="date" data-valor="' + def.hasta + '"></div></div>';
        } else {
            const opciones = (catalogos[f] || []).map(function (o) {
                return '<option value="' + esc(o.codigo) + '">' + esc(o.descripcion) + '</option>';
            }).join("");
            control = '<select class="custom-select custom-select-sm" data-valor="' + f + '">' + opciones + '</select>';
        }
        return '<div class="filtro" data-filtro="' + f + '"><label for="' + id + '"><input type="checkbox" id="' + id + '" data-check> ' +
            esc(def.etiqueta) + ' <i class="bi bi-chevron-down"></i></label><div class="valor">' + control + '</div></div>';
    }

    /** El combo de cargos muestra solo los del departamento elegido cuando ese filtro está marcado. */
    function llenarCargos(hoja) {
        const cargo = hoja.querySelector('[data-valor="cargo"]');
        if (!cargo) { return; }
        const dep = hoja.querySelector('[data-filtro="departamento"]');
        const filtrar = dep && dep.querySelector("[data-check]").checked ? dep.querySelector("select").value : "";
        const actual = cargo.value;
        cargo.innerHTML = catalogos.cargo.filter(function (c) { return !filtrar || c.departamento === filtrar; })
            .map(function (c) {
                return '<option value="' + esc(c.codigo) + '">' + esc(c.descripcion) + (filtrar ? "" : " (" + esc(c.nombreDepartamento) + ")") + '</option>';
            }).join("");
        if ([].some.call(cargo.options, function (o) { return o.value === actual; })) { cargo.value = actual; }
    }

    function hojaDe(clave) { return document.querySelector('#hojas .hoja[data-hoja="' + clave + '"]'); }

    /** Parámetros de la URL: solo los filtros marcados y el texto de búsqueda. */
    function parametros(clave) {
        const hoja = hojaDe(clave);
        const p = new URLSearchParams();
        hoja.querySelectorAll(".filtro").forEach(function (f) {
            if (!f.querySelector("[data-check]").checked) { return; }
            f.querySelectorAll("[data-valor]").forEach(function (c) {
                if (c.value) { p.set(c.dataset.valor, c.value); }
            });
        });
        const texto = hoja.querySelector("[data-buscar]").value.trim();
        if (texto) { p.set("buscar", texto); }
        return p;
    }

    async function generar(clave) {
        const r = REPORTES[clave];
        const hoja = hojaDe(clave);
        const p = parametros(clave);
        p.set("pagina", estado[clave].pagina);
        p.set("tamano", 10);
        let datos;
        try { datos = await SIGH.api("/reportes/api/" + r.api + "?" + p.toString()); }
        catch (err) { SIGH.error(err.message); return; }
        estado[clave].pagina = datos.pagina;
        estado[clave].paginas = datos.paginas;
        hoja.querySelector("thead").innerHTML = "<tr>" + datos.columnas.map(function (c) { return "<th>" + esc(c.titulo) + "</th>"; }).join("") + "</tr>";
        const cuerpo = hoja.querySelector("tbody");
        if (!datos.filas.length) {
            cuerpo.innerHTML = '<tr><td colspan="' + datos.columnas.length + '" class="text-center text-muted py-4">No hay registros para los filtros seleccionados.</td></tr>';
        } else {
            cuerpo.innerHTML = datos.filas.map(function (f) {
                const sel = r.ficha && f.codigo === estado[clave].seleccionado ? " seleccionada" : "";
                return '<tr' + (r.ficha ? ' class="elegible' + sel + '" data-codigo="' + esc(f.codigo) + '" data-nombre="' +
                    esc(f.apellidos + " " + f.nombres) + '"' : "") + ">" +
                    datos.columnas.map(function (c) { return "<td>" + celda(c.campo, f[c.campo]) + "</td>"; }).join("") + "</tr>";
            }).join("");
        }
        const desde = datos.total ? (datos.pagina - 1) * datos.tamano + 1 : 0;
        const hasta = Math.min(datos.pagina * datos.tamano, datos.total);
        hoja.querySelector("[data-info]").textContent = "Mostrando " + desde + "-" + hasta + " de " + datos.total + " registros" +
            (datos.filtros ? " · " + datos.filtros : "");
        hoja.querySelector('[data-accion="anterior"]').disabled = datos.pagina <= 1;
        hoja.querySelector('[data-accion="siguiente"]').disabled = datos.pagina >= datos.paginas;
    }

    function celda(campo, valor) {
        if (campo === "estado") {
            return '<span class="chip-estado ' + esc(valor) + '">' + (valor === "A" ? "Activo" : "Inactivo") + "</span>";
        }
        return esc(valor === null || valor === undefined ? "—" : valor);
    }

    function elegir(clave, fila) {
        hojaDe(clave).querySelectorAll("tr.elegible").forEach(function (t) { t.classList.toggle("seleccionada", t === fila); });
        estado[clave].seleccionado = fila.dataset.codigo;
        hojaDe(clave).querySelector("[data-elegido]").innerHTML = '<i class="bi bi-person-check mr-1"></i> Empleado: <strong>' +
            esc(fila.dataset.codigo) + "</strong> · " + esc(fila.dataset.nombre);
    }

    /** URL del archivo (iTextSharp / ClosedXML) con los mismos filtros de la vista previa. */
    function urlArchivo(clave, formato) {
        const r = REPORTES[clave];
        if (r.ficha) {
            if (!estado[clave].seleccionado) { SIGH.error("Seleccione un empleado en la vista previa para generar su ficha."); return null; }
            return SIGH.base + "/reportes/ficha/" + encodeURIComponent(estado[clave].seleccionado) + "?formato=" + formato;
        }
        const p = parametros(clave);
        p.set("formato", formato);
        return SIGH.base + "/reportes/" + r.api + "?" + p.toString();
    }

    function accion(clave, nombre) {
        const hoja = hojaDe(clave);
        switch (nombre) {
            case "buscar":
            case "generar":
                estado[clave].pagina = 1; generar(clave); break;
            case "anterior": estado[clave].pagina--; generar(clave); break;
            case "siguiente": estado[clave].pagina++; generar(clave); break;
            case "limpiar":
                hoja.querySelectorAll("[data-check]").forEach(function (c) { c.checked = false; c.closest(".filtro").classList.remove("abierto"); });
                hoja.querySelectorAll('input[type="date"]').forEach(function (c) { c.value = ""; });
                hoja.querySelector("[data-buscar]").value = "";
                llenarCargos(hoja);
                estado[clave].pagina = 1; generar(clave); break;
            case "pdf": {
                const url = urlArchivo(clave, "pdf");
                if (url) { window.open(url, "_blank"); }
                break;
            }
            case "excel": {
                const url = urlArchivo(clave, "excel");
                if (url) { window.location.href = url; }
                break;
            }
            case "imprimir": imprimir(urlArchivo(clave, "pdf")); break;
        }
    }

    /** Impresión directa: el PDF se carga en un marco oculto y se abre el diálogo de impresión del navegador. */
    function imprimir(url) {
        if (!url) { return; }
        const marco = document.getElementById("marcoImpresion");
        marco.onload = function () {
            setTimeout(function () {
                try { marco.contentWindow.focus(); marco.contentWindow.print(); }
                catch (e) { window.open(url, "_blank"); }
            }, 400);
        };
        marco.src = url + "&imprimir=1";
    }

    // Abrir directamente un reporte con /reportes#empleados
    const inicial = window.location.hash.replace("#", "");
    if (REPORTES[inicial]) { abrir(inicial); }
})();
