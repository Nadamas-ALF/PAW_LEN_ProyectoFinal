// ====================================================================
// len.js - Funciones de interfaz de LEN Accessories
//
// Solo interfaz. Ninguna regla de negocio vive aca: validar stock,
// calcular totales o decidir si una transicion de estado es valida es
// del API y de los procedimientos.
//
// Lo que todavia no tiene servidor avisa que falta. Nunca finge que
// guardo algo (RG-123).
// ====================================================================

(function () {
    'use strict';

    // Los mensajes llevan los acentos como entidades y el archivo se queda en
    // ASCII, igual que las vistas y los stubs de los controladores. Por eso se
    // pintan con innerHTML y no con textContent, y por eso ninguno puede traer
    // texto que venga de fuera

    // ----------------------------------------------------------------
    // Aviso en pantalla
    // ----------------------------------------------------------------

    // Mete un LenAviso arriba del contenido. Se usa para todo lo que
    // depende de un endpoint que no existe: asi el boton dice la verdad
    // en lugar de no hacer nada
    function avisar(mensaje) {
        var contenido = document.getElementById('contenido');

        if (!contenido) {
            return;
        }

        var anterior = contenido.querySelector('.LenAviso[data-origen="len.js"]');
        if (anterior) {
            anterior.remove();
        }

        var aviso = document.createElement('div');
        aviso.className = 'LenAviso LenAviso--Aviso alert fade show mb-4';
        aviso.setAttribute('role', 'alert');
        aviso.setAttribute('data-origen', 'len.js');
        aviso.innerHTML =
            '<span class="LenAviso-Icono" aria-hidden="true"><i class="bi bi-exclamation-circle"></i></span>' +
            '<div class="LenAviso-Cuerpo"><p class="LenAviso-Titulo mb-0"></p></div>' +
            '<button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Cerrar"></button>';

        aviso.querySelector('.LenAviso-Titulo').innerHTML = mensaje;

        var primero = contenido.firstElementChild;
        if (primero) {
            contenido.insertBefore(aviso, primero.nextSibling);
        } else {
            contenido.appendChild(aviso);
        }

        aviso.scrollIntoView({ block: 'nearest' });
    }

    // ----------------------------------------------------------------
    // 1. Mostrar u ocultar la contrasena
    // ----------------------------------------------------------------

    // Sale en IniciarSesion, Registro y Admin/UsuarioDetalle. El boton no
    // lleva data- de enganche: se reconoce por estar dentro del mismo
    // LenCampoGrupo que un campo de contrasena
    function contrasenasVisibles() {
        var grupos = document.querySelectorAll('.LenCampoGrupo');

        Array.prototype.forEach.call(grupos, function (grupo) {
            var campo = grupo.querySelector('input[type="password"]');
            var boton = grupo.querySelector('button[type="button"]');

            if (!campo || !boton) {
                return;
            }

            boton.addEventListener('click', function () {
                var oculta = campo.type === 'password';
                campo.type = oculta ? 'text' : 'password';

                var icono = boton.querySelector('i');
                if (icono) {
                    icono.className = oculta ? 'bi bi-eye-slash' : 'bi bi-eye';
                }

                boton.setAttribute('aria-pressed', oculta ? 'true' : 'false');
            });
        });
    }

    // ----------------------------------------------------------------
    // 2. Modales compartidas que se llenan con los data- de la fila
    // ----------------------------------------------------------------

    // Cada pantalla tiene una sola modal de editar y muchas filas. El
    // boton de la fila trae los datos en data- y aca se copian a los
    // campos. Sin esto la modal editaria siempre el mismo registro
    var MODALES = [
        {
            id: 'EditarCategoria',
            campos: {
                id: 'input[name="IdCategoria"]',
                nombre: '#EditarNombre',
                descripcion: '#EditarDescripcion'
            }
        },
        {
            id: 'EditarUsuario',
            campos: {
                id: 'input[name="IdUsuario"]',
                nombre: '#EditarNombre',
                apellido: '#EditarApellido',
                cedula: '#EditarCedula',
                telefono: '#EditarTelefono',
                correo: '#EditarCorreo',
                rol: '#EditarIdRol',
                activo: '#EditarActivo'
            }
        },
        {
            id: 'EditarDireccion',
            campos: {
                id: 'input[name="IdDireccion"]',
                destinatario: '#EditarDestinatario',
                telefono: '#EditarTelefono',
                exacta: '#EditarDireccionExacta',
                referencia: '#EditarReferencia',
                provincia: '#EditarProvincia',
                canton: '#EditarCanton',
                distrito: '#EditarDistrito',
                principal: '#EditarEsPrincipal'
            }
        },
        {
            // La de quitar del carrito no tiene campos: lo unico que cambia
            // es el nombre del producto en el texto
            id: 'ConfirmarEliminar',
            campos: {},
            resaltado: 'nombre'
        }
    ];

    function ponerValor(campo, valor) {
        if (!campo) {
            return;
        }

        if (campo.type === 'checkbox') {
            campo.checked = valor === 'true';
            return;
        }

        campo.value = valor === null ? '' : valor;
    }

    function modalesConDatos() {
        MODALES.forEach(function (plantilla) {
            var modal = document.getElementById(plantilla.id);

            if (!modal) {
                return;
            }

            modal.addEventListener('show.bs.modal', function (evento) {
                var disparador = evento.relatedTarget;

                if (!disparador) {
                    return;
                }

                Object.keys(plantilla.campos).forEach(function (clave) {
                    ponerValor(
                        modal.querySelector(plantilla.campos[clave]),
                        disparador.getAttribute('data-' + clave));
                });

                if (plantilla.resaltado) {
                    var resaltado = modal.querySelector('.modal-body strong');
                    if (resaltado) {
                        resaltado.textContent = disparador.getAttribute('data-' + plantilla.resaltado) || '';
                    }
                }

                // El id del registro queda en la modal para el boton que no
                // es de formulario, como el de quitar del carrito
                modal.setAttribute('data-idproducto', disparador.getAttribute('data-idproducto') || '');
            });
        });
    }

    // ----------------------------------------------------------------
    // 3. Metodo de pago del checkout
    // ----------------------------------------------------------------

    // Los cuatro bloques nacen ocultos menos el del metodo elegido. El
    // nombre sale del data-nombre de la opcion, no del texto visible
    function metodoDePago() {
        var selector = document.getElementById('MetodoPago');

        if (!selector) {
            return;
        }

        var bloques = document.querySelectorAll('[data-metodo]');
        var oculto = document.querySelector('input[name="DatoPagoSimulado"]');

        function mostrar() {
            var elegida = selector.options[selector.selectedIndex];
            var nombre = elegida ? elegida.getAttribute('data-nombre') : null;

            Array.prototype.forEach.call(bloques, function (bloque) {
                bloque.hidden = bloque.getAttribute('data-metodo') !== nombre;
            });

            componerDato();
        }

        // Lo unico que se envia de todo el bloque de pago. Se arma del
        // campo visible porque los de cada bloque no llevan name

        function componerDato() {
            if (!oculto) {
                return;
            }

            var elegida = selector.options[selector.selectedIndex];
            var nombre = elegida
                ? elegida.getAttribute('data-nombre')
                : null;

            var dato = '';

            switch (nombre) {

                case 'Tarjeta':
                    var numero = document.getElementById('TarjetaNumero');

                    if (numero) {
                        // El numero completo se usa solo en el navegador.
                        var digitos = numero.value.replace(/\D/g, '');

                        // Solo preparar el comprobante si el numero
                        // tiene una longitud de tarjeta plausible.
                        if (digitos.length >= 13 && digitos.length <= 19) {
                            dato = digitos.slice(-4);
                        }
                    }
                    break;

                case 'Transferencia bancaria':
                    var referencia = document.getElementById(
                        'TransferenciaReferencia'
                    );

                    if (referencia) {
                        dato = referencia.value.trim();
                    }
                    break;

                case 'SINPE Móvil':
                    var telefono = document.getElementById(
                        'SinpeTelefono'
                    );

                    if (telefono) {
                        dato = telefono.value.trim();
                    }
                    break;

                case 'Efectivo contra entrega':
                    // El servidor generara el comprobante simulado.
                    dato = '';
                    break;

                default:
                    dato = '';
                    break;
            }

            // Solo el comprobante minimo se prepara para el POST.
            oculto.value = dato;
        }


        // HU-PED-003: Validaciones del pago simulado.
        function validarPago(evento) {
            var opcion = selector.options[selector.selectedIndex];
            var metodo = opcion
                ? opcion.getAttribute('data-nombre')
                : null;

            function rechazar(campo, mensaje) {
                evento.preventDefault();
                campo.setCustomValidity(mensaje);
                campo.reportValidity();
            }

            if (metodo === 'Tarjeta') {
                var numero = document.getElementById('TarjetaNumero');
                var vencimiento = document.getElementById('TarjetaVencimiento');
                var cvv = document.getElementById('TarjetaCvv');

                if (!numero || !vencimiento || !cvv) {
                    evento.preventDefault();
                    return;
                }

                var digitos = numero.value.replace(/\D/g, '');

                if (!/^\d{13,19}$/.test(digitos)) {
                    rechazar(numero,
                        'Ingrese un numero de tarjeta ficticio valido.');
                    return;
                }

                var fecha = /^(\d{2})\/(\d{2})$/
                    .exec(vencimiento.value.trim());

                if (!fecha) {
                    rechazar(vencimiento,
                        'Utilice el formato MM/AA.');
                    return;
                }

                var mes = Number(fecha[1]);
                var anio = 2000 + Number(fecha[2]);
                var hoy = new Date();

                if (mes < 1 || mes > 12 ||
                    anio < hoy.getFullYear() ||
                    (anio === hoy.getFullYear() &&
                        mes < hoy.getMonth() + 1)) {

                    rechazar(vencimiento,
                        'La fecha de vencimiento no es valida.');
                    return;
                }

                if (!/^\d{3,4}$/.test(cvv.value.trim())) {
                    rechazar(cvv,
                        'El CVV debe contener 3 o 4 digitos ficticios.');
                    return;
                }
            }

            if (metodo === 'Transferencia bancaria') {
                var referencia = document.getElementById(
                    'TransferenciaReferencia');

                if (!referencia || !referencia.value.trim()) {
                    evento.preventDefault();

                    if (referencia) {
                        rechazar(referencia,
                            'Ingrese la referencia de la transferencia.');
                    }
                    return;
                }
            }

            if (metodo === 'SINPE Móvil') {
                var telefono = document.getElementById('SinpeTelefono');

                if (!telefono ||
                    !/^\d{8}$/.test(
                        telefono.value.replace(/\D/g, ''))) {

                    evento.preventDefault();

                    if (telefono) {
                        rechazar(telefono,
                            'Ingrese un telefono de 8 digitos.');
                    }
                    return;
                }
            }

            // Actualizar solamente el comprobante permitido.
            componerDato();
        }

        // Limpiar errores al corregir o cambiar de metodo.
        var camposPago = document.querySelectorAll(
            '#TarjetaNumero, #TarjetaVencimiento, #TarjetaCvv, ' +
            '#TransferenciaReferencia, #SinpeTelefono'
        );

        Array.prototype.forEach.call(camposPago, function (campo) {
            campo.addEventListener('input', function () {
                campo.setCustomValidity('');
            });
        });

        selector.addEventListener('change', function () {
            Array.prototype.forEach.call(camposPago, function (campo) {
                campo.setCustomValidity('');
            });
        });

        // Las validaciones se ejecutaran al enviar el formulario.
        var formulario = selector.closest('form');

        if (formulario) {
            formulario.addEventListener('submit', validarPago);
        }

        selector.addEventListener('change', mostrar);

        Array.prototype.forEach.call(bloques, function (bloque) {
            Array.prototype.forEach.call(bloque.querySelectorAll('input'), function (campo) {
                campo.addEventListener('input', componerDato);
            });
        });

        mostrar();
    }

    // ----------------------------------------------------------------
    // 4. Motivo de cancelacion del pedido
    // ----------------------------------------------------------------

    // Se muestra solo al elegir Cancelado, que es el estado 4. El
    // procedimiento lo exige obligatorio en ese caso
    function motivoDeCancelacion() {
        var selector = document.getElementById('IdEstadoNuevo');
        var motivo = document.getElementById('MotivoCancelacion');

        if (!selector || !motivo) {
            return;
        }

        var bloque = motivo.closest('div');

        selector.addEventListener('change', function () {
            var cancela = selector.value === '4';

            bloque.hidden = !cancela;
            motivo.required = cancela;

            if (!cancela) {
                motivo.value = '';
            }
        });
    }

    // ----------------------------------------------------------------
    // 5. Visor de la imagen completa
    // ----------------------------------------------------------------

    // Sale en Admin/ProductoImagenes. El marcador sin imagen no abre nada
    function visorDeImagenes() {
        var visor = document.getElementById('VisorImagen');

        if (!visor) {
            return;
        }

        var destino = visor.querySelector('img');
        var marcadores = document.querySelectorAll('.LenMarcador--Apaisado');

        Array.prototype.forEach.call(marcadores, function (marcador) {
            var imagen = marcador.querySelector('img');

            if (!imagen) {
                return;
            }

            marcador.style.cursor = 'zoom-in';
            marcador.setAttribute('role', 'button');
            marcador.setAttribute('tabindex', '0');

            function abrir() {
                destino.src = imagen.src;
                destino.alt = imagen.alt;
                bootstrap.Modal.getOrCreateInstance(visor).show();
            }

            marcador.addEventListener('click', abrir);
            marcador.addEventListener('keydown', function (evento) {
                if (evento.key === 'Enter' || evento.key === ' ') {
                    evento.preventDefault();
                    abrir();
                }
            });
        });
    }


    // ----------------------------------------------------------------
    // 6. Cascada de provincia, canton y distrito
    // ----------------------------------------------------------------

    async function consultarUbicaciones(url) {
        var respuesta = await fetch(url, {
            method: 'GET',
            headers: {
                'Accept': 'application/json'
            },
            credentials: 'same-origin'
        });

        if (!respuesta.ok) {
            throw new Error('No fue posible consultar las ubicaciones.');
        }

        return await respuesta.json();
    }

    function opcionVacia(texto) {
        var opcion = document.createElement('option');
        opcion.value = '';
        opcion.textContent = texto;
        return opcion;
    }

    // BT-02. Vacio y deshabilitado, con un texto que dice que nivel falta
    // elegir (CA-3). Va con textContent, por eso el acento como \u00f3
    function reiniciar(selector, texto) {
        selector.innerHTML = '';
        selector.appendChild(opcionVacia(texto));
        selector.disabled = true;
    }

    function llenar(selector, opciones, valorSeleccionado) {
        selector.innerHTML = '';

        selector.appendChild(opcionVacia('Seleccione'));

        opciones.forEach(function (opcion) {
            var elemento = new Option(opcion.nombre, opcion.id);

            if (String(opcion.id) === String(valorSeleccionado)) {
                elemento.selected = true;
            }

            selector.appendChild(elemento);
        });

        selector.disabled = opciones.length === 0;

        if (opciones.length === 0) {
            selector.innerHTML = '';
            selector.appendChild(opcionVacia('No hay opciones disponibles'));
        }
    }

    async function cargarCantones(provincia, canton, distrito, idCanton, idDistrito) {
        reiniciar(canton, 'Seleccione una provincia primero');
        reiniciar(distrito, 'Seleccione un cant\u00f3n primero');

        if (!provincia.value) {
            return;
        }

        try {
            var cantones = await consultarUbicaciones(
                '/Usuario/Cantones?idProvincia=' +
                encodeURIComponent(provincia.value)
            );

            llenar(canton, cantones, idCanton);

            if (canton.value) {
                await cargarDistritos(canton, distrito, idDistrito);
            }
        } catch (error) {
            avisar('No fue posible cargar los cantones. Intente nuevamente.');
        }
    }

    async function cargarDistritos(canton, distrito, idDistrito) {
        reiniciar(distrito, 'Seleccione un cant\u00f3n primero');

        if (!canton.value) {
            return;
        }

        try {
            var distritos = await consultarUbicaciones(
                '/Usuario/Distritos?idCanton=' +
                encodeURIComponent(canton.value)
            );

            llenar(distrito, distritos, idDistrito);
        } catch (error) {
            avisar('No fue posible cargar los distritos. Intente nuevamente.');
        }
    }

    function cascadaDeUbicacion() {
        var provincias = document.querySelectorAll('select[id$="Provincia"]');

        Array.prototype.forEach.call(provincias, function (provincia) {
            var prefijo = provincia.id.replace(/Provincia$/, '');
            var canton = document.getElementById(prefijo + 'Canton');
            var distrito = document.getElementById(prefijo + 'Distrito');

            if (!canton || !distrito) {
                return;
            }

            provincia.addEventListener('change', function () {
                cargarCantones(provincia, canton, distrito, null, null);
            });

            canton.addEventListener('change', function () {
                cargarDistritos(canton, distrito, null);
            });
        });

        // Al abrir la modal de edicion se recuperan las ubicaciones guardadas
        var modalEditar = document.getElementById('EditarDireccion');

        if (modalEditar) {
            modalEditar.addEventListener('show.bs.modal', function (evento) {
                var disparador = evento.relatedTarget;

                if (!disparador) {
                    return;
                }

                var provincia = modalEditar.querySelector('#EditarProvincia');
                var canton = modalEditar.querySelector('#EditarCanton');
                var distrito = modalEditar.querySelector('#EditarDistrito');

                if (!provincia || !canton || !distrito) {
                    return;
                }

                var idProvincia = disparador.getAttribute('data-provincia');
                var idCanton = disparador.getAttribute('data-canton');
                var idDistrito = disparador.getAttribute('data-distrito');

                provincia.value = idProvincia || '';

                cargarCantones(
                    provincia,
                    canton,
                    distrito,
                    idCanton,
                    idDistrito
                );
            });
        }
    }


    // ----------------------------------------------------------------
    // 7. Confirmacion de acciones sin vuelta atras
    // ----------------------------------------------------------------

    // Condiciones para los formularios que solo confirman en ciertos casos.
    // El nombre sale de data-confirmar-si
    var CONDICIONES = {
        // para el boton que activa en vez de desactivar: comparte formulario con el que
        // si confirma y la vista lo marca asi segun el estado del registro
        nunca: function () {
            return false;
        },
        // el estado 4 es Cancelado, igual que en motivoDeCancelacion
        pedidoCancelado: function (formulario) {
            var estado = formulario.querySelector('#IdEstadoNuevo');
            return !!estado && estado.value === '4';
        },
        // defaultChecked es como llego la casilla: confirma al apagar una cuenta activa
        cuentaDesactivada: function (formulario) {
            var casilla = formulario.querySelector('#Activo');
            return !!casilla && casilla.defaultChecked && !casilla.checked;
        }
    };

    // Los textos salen de atributos y se pintan con textContent, asi un nombre de
    // producto con signos raros no se interpreta como HTML
    function confirmarAcciones() {
        var modal = document.getElementById('ConfirmarAccion');
        var boton = document.getElementById('BotonConfirmarAccion');

        if (!modal || !boton) {
            return;
        }

        var pendiente = null;

        function llenarCuerpo(texto, nombre) {
            var cuerpo = modal.querySelector('.modal-body p');
            var partes = texto.split('{nombre}');

            cuerpo.textContent = '';
            cuerpo.appendChild(document.createTextNode(partes[0]));

            for (var i = 1; i < partes.length; i++) {
                var negrita = document.createElement('strong');
                negrita.textContent = nombre;
                cuerpo.appendChild(negrita);
                cuerpo.appendChild(document.createTextNode(partes[i]));
            }
        }

        document.addEventListener('submit', function (evento) {
            var formulario = evento.target;

            if (!formulario.hasAttribute || !formulario.hasAttribute('data-confirmar-titulo')) {
                return;
            }

            var condicion = formulario.getAttribute('data-confirmar-si');

            if (condicion && !(CONDICIONES[condicion] && CONDICIONES[condicion](formulario))) {
                return;
            }

            evento.preventDefault();
            pendiente = formulario;

            modal.querySelector('.modal-title').textContent = formulario.getAttribute('data-confirmar-titulo');
            llenarCuerpo(formulario.getAttribute('data-confirmar-cuerpo') || '',
                formulario.getAttribute('data-confirmar-nombre') || '');
            boton.textContent = formulario.getAttribute('data-confirmar-boton') || 'Confirmar';

            bootstrap.Modal.getOrCreateInstance(modal).show();
        });

        boton.addEventListener('click', function () {
            var formulario = pendiente;
            pendiente = null;
            bootstrap.Modal.getOrCreateInstance(modal).hide();

            // submit() no dispara el evento de nuevo, asi que no vuelve a preguntar
            if (formulario) {
                formulario.submit();
            }
        });

        modal.addEventListener('hidden.bs.modal', function () {
            pendiente = null;
        });
    }


    // ----------------------------------------------------------------
    // 8. Galeria del detalle de producto (BT-05)
    // ----------------------------------------------------------------

    // HU-PUB-005 CA-5. La miniatura elegida pasa a la imagen grande, con su
    // texto alternativo. Con una sola imagen la vista no pinta miniaturas
    // (CA-6) y esto no hace nada
    function galeriaDeProducto() {
        var galeria = document.querySelector('.LenGaleria');

        if (!galeria) {
            return;
        }

        var principal = galeria.querySelector('.LenGaleria-Principal img');
        var miniaturas = galeria.querySelectorAll('.LenGaleria-Miniatura');

        if (!principal || miniaturas.length === 0) {
            return;
        }

        Array.prototype.forEach.call(miniaturas, function (miniatura) {
            miniatura.addEventListener('click', function () {
                principal.src = miniatura.getAttribute('data-src');
                principal.alt = miniatura.getAttribute('data-alt') || '';

                Array.prototype.forEach.call(miniaturas, function (otra) {
                    otra.removeAttribute('aria-current');
                });

                miniatura.setAttribute('aria-current', 'true');
            });
        });
    }

    // ----------------------------------------------------------------
    // 9. Pestanas del tablero (BT-13)
    // ----------------------------------------------------------------

    // La pestana abierta viaja en la direccion (?pestana=) para que recargar o
    // cambiar de anio no devuelva a la primera. Bootstrap cambia la pestana;
    // esto solo anota cual quedo, sin agregar entradas al historial
    function pestanasEnLaDireccion() {
        var lista = document.querySelector('[data-len-pestanas]');

        if (!lista || !window.history || !window.history.replaceState) {
            return;
        }

        var campo = document.querySelector('[data-len-pestana-campo]');

        lista.addEventListener('shown.bs.tab', function (evento) {
            var pestana = evento.target.getAttribute('data-len-pestana');

            if (!pestana) {
                return;
            }

            if (campo) {
                campo.value = pestana;
            }

            var direccion = new URL(window.location.href);
            direccion.searchParams.set('pestana', pestana);
            window.history.replaceState(null, '', direccion.toString());
        });
    }

    // ----------------------------------------------------------------
    // 10. Filtros que se aplican solos
    // ----------------------------------------------------------------

    // El formulario GET lleva data-len-busqueda-viva con el id de la caja de
    // resultados. Se pide la misma pantalla que pediria el boton y solo se
    // cambia esa caja, asi el campo no pierde el foco. Filtra el servidor.
    // El texto espera a que se deje de escribir, un desplegable se aplica al
    // elegir y una fecha cuando esta completa
    function fechaIncompleta(campo) {
        // Al teclear el anio, el navegador ya da por buena la fecha 0002-...
        return campo.value !== '' && parseInt(campo.value.substring(0, 4), 10) < 1900;
    }

    function ocultarBotonFiltrar(formulario) {
        var boton = formulario.querySelector('button[type="submit"]');

        if (boton) {
            boton.classList.add('d-none');
        }
    }

    function busquedaViva() {
        var formulario = document.querySelector('form[data-len-busqueda-viva]');

        if (!formulario || !window.fetch || !window.DOMParser || !window.URLSearchParams) {
            return;
        }

        var id = formulario.getAttribute('data-len-busqueda-viva');
        var caja = document.getElementById(id);

        if (!caja) {
            return;
        }

        var espera = null;
        var turno = 0;

        function consulta() {
            var parametros = new URLSearchParams();

            new FormData(formulario).forEach(function (valor, nombre) {
                parametros.append(nombre, typeof valor === 'string' ? valor.trim() : valor);
            });

            return parametros.toString();
        }

        var anterior = consulta();

        // El aviso de un filtro rechazado lo pinta el layout, fuera de la caja:
        // si no se trae, el TempData se gasta en esta respuesta y no se ve nunca
        function cambiarAvisos(documento) {
            var contenido = document.getElementById('contenido');

            if (!contenido) {
                return;
            }

            Array.prototype.forEach.call(contenido.querySelectorAll('[data-len-avisos]'), function (viejo) {
                viejo.remove();
            });

            var nuevos = documento.querySelector('[data-len-avisos]');

            if (nuevos) {
                contenido.insertBefore(document.importNode(nuevos, true), contenido.firstChild);
            }
        }

        function buscar() {
            window.clearTimeout(espera);
            espera = null;

            var texto = consulta();

            if (texto === anterior) {
                return;
            }

            anterior = texto;

            var direccion = new URL(formulario.action, window.location.href);
            direccion.search = texto;

            // si llega tarde la respuesta de una busqueda vieja, se descarta
            var miTurno = ++turno;
            caja.setAttribute('aria-busy', 'true');

            fetch(direccion.toString(), { credentials: 'same-origin' })
                .then(function (respuesta) {
                    if (!respuesta.ok || respuesta.redirected) {
                        throw new Error('sin resultados');
                    }

                    return respuesta.text();
                })
                .then(function (html) {
                    if (miTurno !== turno) {
                        return;
                    }

                    var documento = new DOMParser().parseFromString(html, 'text/html');
                    var nuevo = documento.getElementById(id);

                    if (!nuevo) {
                        throw new Error('sin resultados');
                    }

                    caja.innerHTML = nuevo.innerHTML;
                    caja.removeAttribute('aria-busy');
                    cambiarAvisos(documento);
                    window.history.replaceState(null, '', direccion.toString());
                })
                .catch(function () {
                    // sesion vencida o fallo: se navega normal y sale la pantalla que toca
                    if (miTurno === turno) {
                        window.location.assign(direccion.toString());
                    }
                });
        }

        function programar(milisegundos) {
            window.clearTimeout(espera);
            espera = window.setTimeout(buscar, milisegundos);
        }

        Array.prototype.forEach.call(formulario.elements, function (campo) {
            if (campo.tagName === 'SELECT') {
                campo.addEventListener('change', buscar);
            } else if (campo.type === 'date') {
                campo.addEventListener('change', function () {
                    if (!fechaIncompleta(campo)) {
                        programar(600);
                    }
                });
            } else if (campo.type === 'text' || campo.type === 'search') {
                campo.addEventListener('input', function () {
                    programar(300);
                });
            }
        });

        // Enter en el texto tambien filtra sin recargar
        formulario.addEventListener('submit', function (evento) {
            evento.preventDefault();
            buscar();
        });

        ocultarBotonFiltrar(formulario);
    }

    // ----------------------------------------------------------------
    // 11. Tope de stock de la pieza unica
    // ----------------------------------------------------------------

    // Con la casilla marcada el campo no admite mas de 1 y el navegador frena el
    // envio, sin perder lo escrito. La regla de verdad la tienen el API y la base
    function topePiezaUnica() {
        var casilla = document.querySelector('input[type="checkbox"][name="EsPiezaUnica"]');
        var stock = document.querySelector('input[type="number"][name="Stock"]');

        if (!casilla || !stock) {
            return;
        }

        function ajustar() {
            if (casilla.checked) {
                stock.setAttribute('max', '1');
            } else {
                stock.removeAttribute('max');
            }
        }

        casilla.addEventListener('change', ajustar);
        ajustar();
    }

    // ----------------------------------------------------------------
    // 12. Cantidad del carrito que se guarda sola
    // ----------------------------------------------------------------

    // Sin boton de actualizar: el formulario sale un rato despues del ultimo
    // cambio, para que escribir 12 no mande primero un 1. Si la cantidad no
    // alcanza el stock, el que avisa es el servidor, en pantalla
    function cantidadAutomatica() {
        var formularios = document.querySelectorAll('form[data-len-autoenvio]');

        Array.prototype.forEach.call(formularios, function (formulario) {
            var campo = formulario.querySelector('input[name="cantidad"]');

            if (!campo) {
                return;
            }

            var espera = null;
            var enviado = false;

            function enviar() {
                clearTimeout(espera);
                espera = null;

                // Vacio o igual al que ya estaba no se manda
                if (enviado || campo.value.trim() === '' || campo.value === campo.defaultValue) {
                    return;
                }

                enviado = true;
                campo.readOnly = true;
                formulario.setAttribute('aria-busy', 'true');
                formulario.submit();
            }

            function programar() {
                clearTimeout(espera);
                espera = setTimeout(enviar, 800);
            }

            campo.addEventListener('input', programar);
            campo.addEventListener('change', programar);

            // Con Enter el navegador ya lo manda: que el temporizador no lo repita
            formulario.addEventListener('submit', function () {
                clearTimeout(espera);
                espera = null;
                enviado = true;
            });

            // Al salir del campo no hace falta esperar
            campo.addEventListener('blur', function () {
                if (espera) {
                    enviar();
                }
            });
        });
    }

    // ----------------------------------------------------------------
    // 13. Exportar el reporte de ventas a PDF (HU-REP-004)
    // ----------------------------------------------------------------

    // Los colores son los tokens de len.css. Los bordes con transparencia van
    // ya mezclados sobre blanco, porque el PDF no los compone igual
    var PDF_COLOR = {
        tinta: '#29272B',
        suave: '#68656B',
        frambuesa: '#DF4661',
        borde: '#E1E1E1',
        bordeMarcado: '#CCCBCC'
    };

    // Ancho util de una carta con margenes de 48
    var PDF_ANCHO = 516;

    function cargarScript(url) {
        return new Promise(function (resolver, rechazar) {
            if (window.pdfMake) {
                resolver();
                return;
            }

            var script = document.createElement('script');
            script.src = url;
            script.onload = function () { resolver(); };
            script.onerror = function () { rechazar(new Error('pdfmake')); };
            document.head.appendChild(script);
        });
    }

    // DM Sans e Instrument Serif no traen el signo de colon: en el PDF saldria
    // en blanco, asi que el monto va con el codigo de la moneda. Los espacios
    // duros evitan que un monto se parta en dos lineas
    function montoPdf(texto) {
        return String(texto).replace('\u20A1', 'CRC ').replace(/ /g, '\u00A0');
    }

    function dosDigitos(numero) {
        return (numero < 10 ? '0' : '') + numero;
    }

    function ahoraPdf() {
        var d = new Date();
        return dosDigitos(d.getDate()) + '/' + dosDigitos(d.getMonth() + 1) + '/' + d.getFullYear() +
            ' ' + dosDigitos(d.getHours()) + ':' + dosDigitos(d.getMinutes());
    }

    // Igual que LenTabla: linea marcada bajo el encabezado, finas entre filas
    // y sin lineas verticales
    var PDF_TABLA = {
        hLineWidth: function (i) {
            if (i === 0) {
                return 0;
            }
            return i === 1 ? 1 : 0.5;
        },
        hLineColor: function (i) {
            return i === 1 ? PDF_COLOR.bordeMarcado : PDF_COLOR.borde;
        },
        vLineWidth: function () { return 0; },
        paddingLeft: function (i) { return i === 0 ? 0 : 8; },
        paddingRight: function (i, nodo) { return i === nodo.table.widths.length - 1 ? 0 : 8; },
        paddingTop: function () { return 6; },
        paddingBottom: function () { return 6; }
    };

    function celdaEncabezado(texto, alineacion) {
        return { text: texto.toUpperCase(), style: 'encabezadoTabla', alignment: alineacion || 'left' };
    }

    function tablaPdf(anchos, encabezados, filas) {
        return {
            table: {
                headerRows: 1,
                dontBreakRows: true,
                widths: anchos,
                body: [encabezados].concat(filas)
            },
            layout: PDF_TABLA
        };
    }

    function seccionPdf(titulo, cuerpo, vacio) {
        return [
            { text: titulo, style: 'seccion', headlineLevel: 1 },
            cuerpo || { text: vacio, color: PDF_COLOR.suave }
        ];
    }

    // El total vendido lleva mas ancho: es el monto mas largo de los cuatro
    var PDF_ANCHO_TOTAL = 160;
    var PDF_ANCHO_INDICADOR = (PDF_ANCHO - PDF_ANCHO_TOTAL - 3 * 14) / 3;

    function indicadorPdf(rotulo, valor, marca) {
        var ancho = marca ? PDF_ANCHO_TOTAL : PDF_ANCHO_INDICADOR;
        return {
            width: ancho,
            stack: [
                {
                    canvas: [{
                        type: 'line', x1: 0, y1: 0, x2: ancho, y2: 0,
                        lineWidth: marca ? 2 : 1,
                        lineColor: marca ? PDF_COLOR.frambuesa : PDF_COLOR.bordeMarcado
                    }]
                },
                { text: rotulo.toUpperCase(), style: 'rotulo', margin: [0, 8, 0, 4] },
                { text: valor, fontSize: 14, bold: true }
            ]
        };
    }

    function documentoReporte(datos) {
        var rango = 'Del ' + datos.desde + ' al ' + datos.hasta;

        var dias = datos.dias.length === 0 ? null : tablaPdf(
            ['*', 70, 120],
            [celdaEncabezado('Fecha'), celdaEncabezado('Pedidos', 'center'), celdaEncabezado('Total', 'right')],
            datos.dias.map(function (d) {
                return [d.fecha, { text: d.pedidos, alignment: 'center' }, { text: montoPdf(d.total), alignment: 'right' }];
            }));

        var productos = datos.productos.length === 0 ? null : tablaPdf(
            ['*', 110, 60, 110],
            [celdaEncabezado('Producto'), celdaEncabezado('Categor\u00EDa'),
                celdaEncabezado('Unidades', 'center'), celdaEncabezado('Total', 'right')],
            datos.productos.map(function (p) {
                return [p.nombre, { text: p.categoria, color: PDF_COLOR.suave },
                    { text: p.unidades, alignment: 'center' }, { text: montoPdf(p.total), alignment: 'right' }];
            }));

        return {
            pageSize: 'LETTER',
            pageMargins: [48, 56, 48, 56],
            info: {
                title: 'Reporte de ventas - ' + rango,
                author: 'LEN Accessories',
                subject: 'Reporte de ventas'
            },
            defaultStyle: { font: 'DMSans', fontSize: 9.5, color: PDF_COLOR.tinta, lineHeight: 1.2 },

            // La franja de marca arriba de cada hoja
            background: function (pagina, tamano) {
                return { canvas: [{ type: 'rect', x: 0, y: 0, w: tamano.width, h: 6, color: PDF_COLOR.frambuesa }] };
            },

            header: function (pagina) {
                if (pagina === 1) {
                    return null;
                }
                return { text: 'Reporte de ventas \u00B7 ' + rango, fontSize: 8, color: PDF_COLOR.suave, margin: [48, 26, 48, 0] };
            },

            footer: function (pagina, total) {
                return {
                    columns: [
                        { text: 'LEN Accessories \u00B7 Bisuter\u00EDa artesanal' },
                        { text: 'P\u00E1gina ' + pagina + ' de ' + total, alignment: 'right' }
                    ],
                    fontSize: 8,
                    color: PDF_COLOR.suave,
                    margin: [48, 20, 48, 0]
                };
            },

            // Un titulo de seccion no se queda solo al pie de la hoja
            pageBreakBefore: function (nodo, siguientes) {
                return nodo.headlineLevel === 1 && siguientes.length === 0;
            },

            content: [
                {
                    columns: [
                        { text: 'LEN Accessories', font: 'InstrumentSerif', fontSize: 28, color: PDF_COLOR.frambuesa, width: '*' },
                        {
                            width: 'auto',
                            margin: [0, 6, 0, 0],
                            stack: [
                                { text: 'REPORTE DE VENTAS', style: 'rotulo', alignment: 'right' },
                                { text: 'Generado el ' + ahoraPdf(), fontSize: 8, color: PDF_COLOR.suave, alignment: 'right', margin: [0, 3, 0, 0] }
                            ]
                        }
                    ]
                },
                { canvas: [{ type: 'line', x1: 0, y1: 0, x2: PDF_ANCHO, y2: 0, lineWidth: 1, lineColor: PDF_COLOR.bordeMarcado }], margin: [0, 10, 0, 0] },
                { text: rango, style: 'titulo', margin: [0, 18, 0, 3] },
                {
                    text: 'Cuentan los pedidos pagados, en preparaci\u00F3n y entregados. Los cancelados no suman.',
                    color: PDF_COLOR.suave,
                    margin: [0, 0, 0, 20]
                },
                {
                    columns: [
                        indicadorPdf('Total vendido', montoPdf(datos.resumen.total), true),
                        indicadorPdf('Pedidos', datos.resumen.pedidos),
                        indicadorPdf('Ticket promedio', montoPdf(datos.resumen.ticket)),
                        indicadorPdf('Unidades vendidas', datos.resumen.unidades)
                    ],
                    columnGap: 14
                },
                seccionPdf('Ventas por d\u00EDa', dias, 'No hay ventas registradas en el rango elegido.'),
                seccionPdf('Productos m\u00E1s vendidos', productos, 'No hay productos vendidos en el rango elegido.')
            ],

            styles: {
                titulo: { fontSize: 18, bold: true },
                rotulo: { fontSize: 7.5, bold: true, color: PDF_COLOR.suave, characterSpacing: 1 },
                seccion: { fontSize: 12, bold: true, margin: [0, 26, 0, 8] },
                encabezadoTabla: { fontSize: 7.5, bold: true, color: PDF_COLOR.suave, characterSpacing: 0.8 }
            }
        };
    }

    function exportarPdf() {
        var boton = document.querySelector('[data-len-exportar-pdf]');

        if (!boton) {
            return;
        }

        boton.addEventListener('click', function () {
            var origen = document.getElementById(boton.getAttribute('data-len-exportar-pdf'));

            if (!origen || boton.disabled) {
                return;
            }

            // pdfmake solo baja fuentes por URL absoluta
            var fuentes = new URL(boton.getAttribute('data-len-fuentes'), window.location.href).href;
            var datos = JSON.parse(origen.textContent);

            boton.disabled = true;
            boton.setAttribute('aria-busy', 'true');

            // pdfmake pesa un mega: se baja la primera vez que se pide
            cargarScript(boton.getAttribute('data-len-pdfmake'))
                .then(function () {
                    window.pdfMake.addFonts({
                        DMSans: {
                            normal: fuentes + 'fonts-0.ttf',
                            bold: fuentes + 'fonts-2.ttf',
                            italics: fuentes + 'fonts-0.ttf',
                            bolditalics: fuentes + 'fonts-2.ttf'
                        },
                        InstrumentSerif: {
                            normal: fuentes + 'fonts-4.ttf',
                            bold: fuentes + 'fonts-4.ttf',
                            italics: fuentes + 'fonts-4.ttf',
                            bolditalics: fuentes + 'fonts-4.ttf'
                        }
                    });

                    return window.pdfMake.createPdf(documentoReporte(datos)).download(datos.archivo);
                })
                .catch(function () {
                    avisar('No se pudo generar el PDF. Int&eacute;ntelo de nuevo en un momento.');
                })
                .then(function () {
                    boton.disabled = false;
                    boton.removeAttribute('aria-busy');
                });
        });
    }

    // ----------------------------------------------------------------
    // 14. Filtros que recargan la pantalla solos
    // ----------------------------------------------------------------

    // Para las pantallas sin caja de resultados que cambiar (el anio del
    // tablero, las fechas del reporte): se manda el formulario normal en cuanto
    // los filtros estan completos. Una fecha vacia espera a que la llenen
    function filtroAutomatico() {
        var formularios = document.querySelectorAll('form[data-len-filtro-automatico]');

        Array.prototype.forEach.call(formularios, function (formulario) {
            var espera = null;
            var fechas = formulario.querySelectorAll('input[type="date"]');

            function enviar() {
                window.clearTimeout(espera);

                var completas = Array.prototype.every.call(fechas, function (campo) {
                    return campo.value !== '' && !fechaIncompleta(campo);
                });

                if (completas) {
                    formulario.submit();
                }
            }

            Array.prototype.forEach.call(formulario.elements, function (campo) {
                if (campo.tagName === 'SELECT') {
                    campo.addEventListener('change', enviar);
                } else if (campo.type === 'date') {
                    campo.addEventListener('change', function () {
                        window.clearTimeout(espera);
                        espera = window.setTimeout(enviar, 600);
                    });
                }
            });

            ocultarBotonFiltrar(formulario);
        });
    }

    // ----------------------------------------------------------------

    document.addEventListener('DOMContentLoaded', function () {
        contrasenasVisibles();
        modalesConDatos();
        metodoDePago();
        motivoDeCancelacion();
        visorDeImagenes();
        cascadaDeUbicacion();
        confirmarAcciones();
        galeriaDeProducto();
        pestanasEnLaDireccion();
        busquedaViva();
        topePiezaUnica();
        cantidadAutomatica();
        exportarPdf();
        filtroAutomatico();
    });
})();
