/* SIGH - Mantenimiento de empleados (opción P003) */
const API = "/personal/empleados/api";
    let empleados = [];
    let catalogos = { generos: [], estadosCiviles: [], cargos: [], siguienteCodigo: "" };
    let seleccionado = null;
    let academicos = [];   // filas de la grilla de datos académicos del empleado en edición
    let familiares = [];   // filas de la grilla de datos familiares
    let foto = { archivo: null, quitar: false, tiene: false }; // foto elegida y pendiente de guardar

    const $ = function (id) { return document.getElementById(id); };

    document.addEventListener("DOMContentLoaded", async function () {
        try {
            await cargarCatalogos();
            await listar();
            limpiar();
        } catch (e) {
            SIGH.error(e.message);
        }
    });

    // Pestañas Inf personal / profesional / contacto
    document.querySelectorAll(".pestanas button").forEach(function (b) {
        b.addEventListener("click", function () { mostrarPestana(b.getAttribute("data-pestana")); });
    });
    function mostrarPestana(id) {
        document.querySelectorAll(".pestanas button").forEach(function (b) {
            b.classList.toggle("activa", b.getAttribute("data-pestana") === id);
        });
        document.querySelectorAll(".pestana").forEach(function (p) { p.classList.toggle("activa", p.id === id); });
    }

    // Solo dígitos en cédula y teléfono; mayúsculas en nombres
    ["fCedula", "fTelefono"].forEach(function (id) {
        $(id).addEventListener("input", function () { this.value = this.value.replace(/\D/g, ""); });
    });
    ["fApellidos", "fNombres", "fRegistro"].forEach(function (id) {
        $(id).addEventListener("input", function () { this.value = this.value.toUpperCase(); });
    });

    async function cargarCatalogos() {
        catalogos = await SIGH.api(API + "/catalogos");
        $("fGenero").innerHTML = opciones(catalogos.generos);
        $("fEstadoCivil").innerHTML = opciones(catalogos.estadosCiviles);
        $("fSangre").innerHTML = opciones(catalogos.tiposSangre);
        $("aNivel").innerHTML = opciones(catalogos.niveles);
        $("xParentesco").innerHTML = opciones(catalogos.parentescos);
        // Cargos agrupados por departamento; el valor es DEPARTAMENTO|CARGO
        const grupos = {};
        catalogos.cargos.forEach(function (c) { (grupos[c.departamento] = grupos[c.departamento] || []).push(c); });
        $("fCargo").innerHTML = '<option value="">Seleccionar...</option>' + Object.keys(grupos).map(function (dep) {
            return '<optgroup label="' + SIGH.esc(dep) + '">' + grupos[dep].map(function (c) {
                return '<option value="' + SIGH.esc(c.codigoDepartamento + "|" + c.codigoCargo) + '">' + SIGH.esc(c.descripcion) + '</option>';
            }).join("") + '</optgroup>';
        }).join("");
    }

    function opciones(lista) {
        return '<option value="">Seleccionar...</option>' + lista.map(function (o) {
            return '<option value="' + SIGH.esc(o.codigo) + '">' + SIGH.esc(o.descripcion) + '</option>';
        }).join("");
    }

    // FOTO DEL EMPLEADO: se elige desde una carpeta de la computadora y se sube al Guardar/Actualizar
    const FOTO_MAX = 2 * 1024 * 1024;
    $("cajaFoto").addEventListener("click", function () { $("fFoto").click(); });
    $("cajaFoto").addEventListener("keydown", function (ev) {
        if (ev.key === "Enter" || ev.key === " ") { ev.preventDefault(); $("fFoto").click(); }
    });
    $("btnElegirFoto").addEventListener("click", function () { $("fFoto").click(); });
    $("fFoto").addEventListener("change", function () {
        if (this.files && this.files[0]) { elegirFoto(this.files[0]); }
        this.value = "";
    });
    ["dragenter", "dragover"].forEach(function (t) {
        $("cajaFoto").addEventListener(t, function (ev) { ev.preventDefault(); this.classList.add("arrastrando"); });
    });
    ["dragleave", "drop"].forEach(function (t) {
        $("cajaFoto").addEventListener(t, function (ev) { ev.preventDefault(); this.classList.remove("arrastrando"); });
    });
    $("cajaFoto").addEventListener("drop", function (ev) {
        if (ev.dataTransfer.files && ev.dataTransfer.files[0]) { elegirFoto(ev.dataTransfer.files[0]); }
    });
    $("btnQuitarFoto").addEventListener("click", function () {
        foto.archivo = null;
        foto.quitar = foto.tiene;
        verFoto(null);
    });

    function elegirFoto(archivo) {
        if (["image/jpeg", "image/png", "image/webp"].indexOf(archivo.type) < 0) {
            SIGH.error("Formato no permitido. Seleccione una imagen JPG, PNG o WEBP.");
            return;
        }
        if (archivo.size > FOTO_MAX) {
            SIGH.error("La foto no puede superar 2 MB (la imagen elegida pesa " + (archivo.size / 1048576).toFixed(1) + " MB).");
            return;
        }
        foto.archivo = archivo;
        foto.quitar = false;
        const lector = new FileReader();
        lector.onload = function () { verFoto(lector.result); };
        lector.readAsDataURL(archivo);
    }

    function verFoto(src) {
        $("imgFoto").src = src || "";
        $("cajaFoto").classList.toggle("con-foto", !!src);
        $("btnQuitarFoto").disabled = !src;
    }

    function limpiarFoto() {
        foto = { archivo: null, quitar: false, tiene: false };
        verFoto(null);
    }

    function cargarFoto(codigo) {
        limpiarFoto();
        const img = new Image();
        img.onload = function () {
            if (seleccionado !== codigo) { return; }
            foto.tiene = true;
            verFoto(img.src);
        };
        img.src = SIGH.base + API + "/" + encodeURIComponent(codigo) + "/foto?t=" + Date.now();
    }

    // Envía la foto elegida (o la quita) después de guardar los datos del empleado
    async function guardarFoto(codigo) {
        const url = SIGH.base + API + "/" + encodeURIComponent(codigo) + "/foto";
        if (foto.archivo) {
            const datos = new FormData();
            datos.append("foto", foto.archivo);
            const r = await fetch(url, { method: "POST", body: datos, headers: { "Accept": "application/json" } });
            if (!r.ok) {
                let m = null;
                try { m = (await r.json()).mensaje; } catch (e) { m = null; }
                throw new Error("Los datos se guardaron, pero la foto no: " + (m || "error al subir la imagen."));
            }
        } else if (foto.quitar) {
            await SIGH.api(API + "/" + encodeURIComponent(codigo) + "/foto", { method: "DELETE" });
        }
    }

    async function guardarFotoSeguro(codigo) {
        try { await guardarFoto(codigo); return null; } catch (e) { return e.message; }
    }

    // LISTAR
    async function listar() {
        empleados = await SIGH.api(API);
        pintar();
    }

    function filtrados() {
        const estado = $("filtroEstado").value;
        const texto = $("filtroTexto").value.trim().toLowerCase();
        return empleados.filter(function (e) {
            return (!estado || e.estado === estado) && (!texto || [e.codigoEmpleado, e.cedula, e.apellidos + " " + e.nombres]
                .some(function (v) { return (v || "").toLowerCase().includes(texto); }));
        });
    }

    function pintar() {
        const lista = filtrados();
        pintarResumenes(lista);
        const activos = empleados.filter(function (e) { return e.estado === "A"; }).length;
        $("resumen").textContent = empleados.length + " empleados · " + activos + " activos · " + (empleados.length - activos) + " inactivos";
        if (!lista.length) {
            $("cuerpo").innerHTML = '<tr><td colspan="7" class="vacio">No hay empleados para mostrar.</td></tr>';
            return;
        }
        $("cuerpo").innerHTML = lista.map(function (e) {
            return '<tr data-codigo="' + SIGH.esc(e.codigoEmpleado) + '"' + (e.codigoEmpleado === seleccionado ? ' class="seleccionada"' : '') + '>'
                + '<td><span class="etiqueta etiqueta-azul">' + SIGH.esc(e.codigoEmpleado) + '</span></td>'
                + '<td>' + SIGH.esc(e.cedula) + '</td>'
                + '<td><strong>' + SIGH.esc(e.apellidos + " " + e.nombres) + '</strong></td>'
                + '<td>' + SIGH.esc(e.cargo) + '<small class="d-block text-suave">' + SIGH.esc(e.departamento) + '</small></td>'
                + '<td>' + SIGH.esc(e.telefono || "—") + '</td>'
                + '<td>' + SIGH.esc(e.email) + '</td>'
                + '<td class="text-center">' + (e.estado === "A"
                    ? '<span class="etiqueta etiqueta-verde">Activo</span>'
                    : '<span class="etiqueta etiqueta-gris">Inactivo</span>') + '</td>'
                + '</tr>';
        }).join("");
    }

    $("filtroEstado").addEventListener("change", pintar);
    $("filtroTexto").addEventListener("input", pintar);
    $("cuerpo").addEventListener("click", function (evento) {
        const fila = evento.target.closest("tr[data-codigo]");
        if (fila) { seleccionar(fila.getAttribute("data-codigo")); }
    });

    function seleccionar(codigo) {
        const e = empleados.find(function (x) { return x.codigoEmpleado === codigo; });
        if (!e) { return; }
        seleccionado = codigo;
        $("fCodigo").value = e.codigoEmpleado;
        $("fCedula").value = e.cedula;
        $("fApellidos").value = e.apellidos;
        $("fNombres").value = e.nombres;
        $("fFecha").value = e.fechaNacimiento || "";
        $("fGenero").value = e.codigoGenero || "";
        $("fEstadoCivil").value = e.codigoEstadoCivil || "";
        $("fSangre").value = e.codigoTipoSangre || "";
        $("fPeso").value = e.peso === null || e.peso === undefined ? "" : e.peso;
        $("fEstatura").value = e.estatura === null || e.estatura === undefined ? "" : e.estatura;
        academicos = (e.academicos || []).map(function (a) { return Object.assign({}, a); });
        familiares = (e.familiares || []).map(function (f) { return Object.assign({}, f); });
        pintarGrillas();
        $("fRegistro").value = e.registroProfesional || "";
        $("fEstado").value = e.estado;
        $("fCargo").value = e.codigoDepartamento + "|" + e.codigoCargo;
        $("fDireccion").value = e.direccion || "";
        $("fTelefono").value = e.telefono || "";
        $("fEmail").value = e.email;
        cargarFoto(codigo);
        modo();
        pintar();
        window.scrollTo({ top: 0, behavior: "smooth" });
    }

    // CANCELAR: deja el formulario listo para un registro nuevo
    function limpiar() {
        seleccionado = null;
        ["fCedula", "fApellidos", "fNombres", "fFecha", "fGenero", "fEstadoCivil", "fSangre", "fPeso", "fEstatura",
            "fRegistro", "fCargo", "fDireccion", "fTelefono", "fEmail", "aNivel", "aInstitucion", "aTitulo",
            "xParentesco", "xApellidos", "xNombres", "xFecha"].forEach(function (id) { $(id).value = ""; });
        academicos = [];
        familiares = [];
        pintarGrillas();
        limpiarFoto();
        $("fCodigo").value = catalogos.siguienteCodigo || "";
        $("fEstado").value = "A";
        mostrarPestana("tabPersonal");
        modo();
        pintar();
    }

    function modo() {
        const editando = !!seleccionado;
        $("tituloFicha").textContent = editando ? "Empleado " + seleccionado : "Nuevo empleado";
        $("modo").textContent = editando ? "Editando registro existente" : "Registro nuevo";
        $("modo").className = "etiqueta modo " + (editando ? "etiqueta-ambar" : "etiqueta-verde");
        $("btnGuardar").disabled = editando;
        $("btnActualizar").disabled = !editando;
        const e = empleados.find(function (x) { return x.codigoEmpleado === seleccionado; });
        $("btnBorrar").disabled = !editando || (e && e.estado === "I");
        $("btnImprimir").disabled = !editando; // la ficha se imprime del empleado seleccionado
        $("fEstado").disabled = !editando; // un registro nuevo siempre nace Activo
    }

    function datos() {
        const cargo = $("fCargo").value.split("|");
        return {
            cedula: $("fCedula").value.trim(),
            apellidos: $("fApellidos").value.trim(),
            nombres: $("fNombres").value.trim(),
            fechaNacimiento: $("fFecha").value,
            codigoGenero: $("fGenero").value,
            codigoEstadoCivil: $("fEstadoCivil").value,
            codigoTipoSangre: $("fSangre").value,
            peso: $("fPeso").value.trim(),
            estatura: $("fEstatura").value.trim(),
            academicos: academicos,
            familiares: familiares,
            registroProfesional: $("fRegistro").value.trim(),
            estado: $("fEstado").value,
            codigoDepartamento: cargo[0] || "",
            codigoCargo: cargo[1] || "",
            direccion: $("fDireccion").value.trim(),
            telefono: $("fTelefono").value.trim(),
            email: $("fEmail").value.trim()
        };
    }

    /** Validación rápida en pantalla; el servidor vuelve a validar todo. */
    function validar(d) {
        const faltan = [];
        if (!/^\d{10}$/.test(d.cedula)) { faltan.push("Cédula (10 dígitos)"); }
        if (d.apellidos.length < 2) { faltan.push("Apellidos"); }
        if (d.nombres.length < 2) { faltan.push("Nombres"); }
        if (!d.fechaNacimiento) { faltan.push("Fecha de nacimiento (Inf personal)"); }
        if (!d.codigoGenero) { faltan.push("Género (Inf personal)"); }
        if (!d.codigoEstadoCivil) { faltan.push("Estado civil (Inf personal)"); }
        if (!d.codigoTipoSangre) { faltan.push("Tipo de sangre (Inf personal)"); }
        if (!d.peso) { faltan.push("Peso (Inf personal)"); }
        if (!d.estatura) { faltan.push("Estatura (Inf personal)"); }
        if (!d.codigoCargo) { faltan.push("Cargo (Inf profesional)"); }
        if (!d.email) { faltan.push("Email (Inf contacto)"); }
        if (faltan.length) {
            SIGH.error("Complete los campos: " + faltan.join(", ") + ".");
            return false;
        }
        return true;
    }

    // ---------- Grillas de datos académicos y familiares ----------
    function descripcion(lista, codigo) {
        const o = lista.find(function (x) { return x.codigo === codigo; });
        return o ? o.descripcion : codigo;
    }

    function pintarGrillas() {
        $("gridAcademicos").innerHTML = academicos.length ? academicos.map(function (a, i) {
            return '<tr><td>' + (i + 1) + '</td><td>' + SIGH.esc(a.nivel) + '</td><td>' + SIGH.esc(a.institucion) + '</td><td>'
                + SIGH.esc(a.titulo) + '</td><td class="text-right"><button type="button" class="btn btn-peligro-suave btn-icono" title="Quitar" data-quitar-academico="'
                + i + '"><i class="bi bi-trash"></i></button></td></tr>';
        }).join("") : '<tr><td colspan="5" class="vacio">Sin datos académicos. Llene los campos y pulse «Agregar».</td></tr>';
        $("gridFamiliares").innerHTML = familiares.length ? familiares.map(function (f, i) {
            return '<tr><td>' + (i + 1) + '</td><td>' + SIGH.esc(f.parentesco) + '</td><td>' + SIGH.esc(f.apellidos) + '</td><td>'
                + SIGH.esc(f.nombres) + '</td><td>' + SIGH.esc(fechaCorta(f.fechaNacimiento)) + '</td><td class="text-right">'
                + '<button type="button" class="btn btn-peligro-suave btn-icono" title="Quitar" data-quitar-familiar="' + i
                + '"><i class="bi bi-trash"></i></button></td></tr>';
        }).join("") : '<tr><td colspan="6" class="vacio">Sin familiares registrados. Llene los campos y pulse «Agregar».</td></tr>';
    }

    function fechaCorta(iso) {
        if (!iso) { return ""; }
        const p = String(iso).split("-");
        return p.length === 3 ? p[2] + "/" + p[1] + "/" + p[0] : iso;
    }

    $("btnAgregarAcademico").addEventListener("click", function () {
        const fila = {
            codigoNivel: $("aNivel").value,
            institucion: $("aInstitucion").value.trim(),
            titulo: $("aTitulo").value.trim()
        };
        if (!fila.codigoNivel || fila.institucion.length < 3 || fila.titulo.length < 3) {
            SIGH.error("Para agregar un dato académico elija el nivel y escriba la institución y el título (mínimo 3 caracteres).");
            return;
        }
        fila.nivel = descripcion(catalogos.niveles, fila.codigoNivel);
        academicos.push(fila);
        ["aNivel", "aInstitucion", "aTitulo"].forEach(function (id) { $(id).value = ""; });
        pintarGrillas();
    });

    $("btnAgregarFamiliar").addEventListener("click", function () {
        const fila = {
            codigoParentesco: $("xParentesco").value,
            apellidos: $("xApellidos").value.trim().toUpperCase(),
            nombres: $("xNombres").value.trim().toUpperCase(),
            fechaNacimiento: $("xFecha").value
        };
        if (!fila.codigoParentesco || fila.apellidos.length < 2 || fila.nombres.length < 2 || !fila.fechaNacimiento) {
            SIGH.error("Para agregar un familiar elija el parentesco y escriba apellidos, nombres y fecha de nacimiento.");
            return;
        }
        fila.parentesco = descripcion(catalogos.parentescos, fila.codigoParentesco);
        familiares.push(fila);
        ["xParentesco", "xApellidos", "xNombres", "xFecha"].forEach(function (id) { $(id).value = ""; });
        pintarGrillas();
    });

    ["xApellidos", "xNombres"].forEach(function (id) {
        $(id).addEventListener("input", function () { this.value = this.value.toUpperCase(); });
    });

    document.addEventListener("click", function (evento) {
        const a = evento.target.closest("[data-quitar-academico]");
        if (a) { academicos.splice(parseInt(a.getAttribute("data-quitar-academico"), 10), 1); pintarGrillas(); return; }
        const f = evento.target.closest("[data-quitar-familiar]");
        if (f) { familiares.splice(parseInt(f.getAttribute("data-quitar-familiar"), 10), 1); pintarGrillas(); }
    });

    // ---------- Tablas resumen de cada pestaña ----------
    function filaResumen(e, celdas) {
        return '<tr data-codigo="' + SIGH.esc(e.codigoEmpleado) + '"' + (e.codigoEmpleado === seleccionado ? ' class="seleccionada"' : '') + '>'
            + '<td><span class="etiqueta etiqueta-azul">' + SIGH.esc(e.codigoEmpleado) + '</span></td>'
            + '<td><strong>' + SIGH.esc(e.apellidos + " " + e.nombres) + '</strong></td>'
            + celdas.map(function (c) { return '<td>' + SIGH.esc(c === null || c === undefined || c === "" ? "—" : c) + '</td>'; }).join("")
            + '</tr>';
    }

    function pintarResumenes(lista) {
        const vacio = function (n) { return '<tr><td colspan="' + n + '" class="vacio">No hay empleados para mostrar.</td></tr>'; };
        $("resPersonal").innerHTML = lista.length ? lista.map(function (e) {
            return filaResumen(e, [fechaCorta(e.fechaNacimiento), e.genero, e.estadoCivil, e.codigoTipoSangre,
                e.peso === null || e.peso === undefined ? "" : e.peso + " kg",
                e.estatura === null || e.estatura === undefined ? "" : e.estatura + " m"]);
        }).join("") : vacio(8);
        $("resProfesional").innerHTML = lista.length ? lista.map(function (e) {
            return filaResumen(e, [e.departamento, e.cargo, e.registroProfesional, (e.academicos || []).length,
                e.estado === "A" ? "Activo" : "Inactivo"]);
        }).join("") : vacio(7);
        $("resContacto").innerHTML = lista.length ? lista.map(function (e) {
            return filaResumen(e, [e.direccion, e.telefono, e.email, (e.familiares || []).length]);
        }).join("") : vacio(6);
    }

    ["resPersonal", "resProfesional", "resContacto"].forEach(function (id) {
        $(id).addEventListener("click", function (evento) {
            const fila = evento.target.closest("tr[data-codigo]");
            if (fila) { seleccionar(fila.getAttribute("data-codigo")); }
        });
    });

    // GUARDAR (registro nuevo)
    $("btnGuardar").addEventListener("click", async function () {
        const d = datos();
        if (!validar(d)) { return; }
        try {
            const nuevo = await SIGH.api(API, { method: "POST", body: d });
            const avisoFoto = await guardarFotoSeguro(nuevo.codigoEmpleado);
            catalogos = await SIGH.api(API + "/catalogos");
            await listar();
            limpiar();
            if (avisoFoto) { SIGH.error(avisoFoto); return; }
            SIGH.exito("Empleado registrado", "Se registró a " + nuevo.apellidos + " " + nuevo.nombres + " con el código " + nuevo.codigoEmpleado + ".");
        } catch (e) {
            SIGH.error(e.message);
        }
    });

    // ACTUALIZAR (registro seleccionado)
    $("btnActualizar").addEventListener("click", async function () {
        if (!seleccionado) { return; }
        const d = datos();
        if (!validar(d)) { return; }
        try {
            await SIGH.api(API + "/" + encodeURIComponent(seleccionado), { method: "PUT", body: d });
            const codigo = seleccionado;
            const avisoFoto = await guardarFotoSeguro(codigo);
            await listar();
            seleccionar(codigo);
            if (avisoFoto) { SIGH.error(avisoFoto); return; }
            SIGH.exito("Empleado actualizado", "Los datos de " + codigo + " se guardaron correctamente.");
        } catch (e) {
            SIGH.error(e.message);
        }
    });

    // BORRAR (lógico: pasa a Inactivo)
    $("btnBorrar").addEventListener("click", async function () {
        const e = empleados.find(function (x) { return x.codigoEmpleado === seleccionado; });
        if (!e) { return; }
        const r = await Swal.fire({
            icon: "warning",
            title: "¿Borrar al empleado " + e.codigoEmpleado + "?",
            text: e.apellidos + " " + e.nombres + " pasará a estado Inactivo. El registro no se elimina y se puede reactivar con «Actualizar».",
            showCancelButton: true, confirmButtonText: "Borrar", cancelButtonText: "Cancelar", confirmButtonColor: "#b42318"
        });
        if (!r.isConfirmed) { return; }
        try {
            await SIGH.api(API + "/" + encodeURIComponent(e.codigoEmpleado), { method: "DELETE" });
            await listar();
            limpiar();
            SIGH.exito("Empleado desactivado", e.codigoEmpleado + " quedó Inactivo. Puede verlo con el filtro «Inactivos».");
        } catch (err) {
            SIGH.error(err.message);
        }
    });

    $("btnCancelar").addEventListener("click", limpiar);

    // IMPRIMIR: ficha PDF (JasperReports) del empleado seleccionado, con sus 3 pestañas,
    // sus datos académicos y sus familiares
    $("btnImprimir").addEventListener("click", function () {
        if (!seleccionado) { SIGH.error("Seleccione un empleado del resumen para imprimir su ficha."); return; }
        window.open(SIGH.base + "/personal/empleados/ficha/" + encodeURIComponent(seleccionado), "_blank");
    });

    // LISTADO PDF: reporte de empleados con el filtro de estado actual (A, I o todos)
    $("btnListado").addEventListener("click", function () {
        window.open(SIGH.base + "/personal/empleados/reporte?formato=pdf&estado=" + encodeURIComponent($("filtroEstado").value), "_blank");
    });
