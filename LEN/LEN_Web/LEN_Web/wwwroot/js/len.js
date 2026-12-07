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
    // 7. Lo que espera endpoint
    // ----------------------------------------------------------------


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
    // 10. Busqueda mientras se escribe
    // ----------------------------------------------------------------

    // El formulario GET lleva data-len-busqueda-viva con el id de la caja de
    // resultados. Se pide la misma pantalla que pediria el boton y solo se
    // cambia esa caja, asi el campo no pierde el foco. Filtra el servidor
    function busquedaViva() {
        var formulario = document.querySelector('form[data-len-busqueda-viva]');

        if (!formulario || !window.fetch || !window.DOMParser) {
            return;
        }

        var id = formulario.getAttribute('data-len-busqueda-viva');
        var campo = formulario.querySelector('input[name="busqueda"]');

        if (!campo || !document.getElementById(id)) {
            return;
        }

        var espera = null;
        var turno = 0;
        var anterior = campo.value.trim();

        function buscar() {
            var texto = campo.value.trim();

            if (texto === anterior) {
                return;
            }

            anterior = texto;

            var direccion = new URL(formulario.action, window.location.href);
            direccion.search = new URLSearchParams(new FormData(formulario)).toString();

            // si llega tarde la respuesta de una busqueda vieja, se descarta
            var miTurno = ++turno;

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

                    var nuevo = new DOMParser().parseFromString(html, 'text/html').getElementById(id);

                    if (!nuevo) {
                        throw new Error('sin resultados');
                    }

                    document.getElementById(id).innerHTML = nuevo.innerHTML;
                    window.history.replaceState(null, '', direccion.toString());
                })
                .catch(function () {
                    // sesion vencida o fallo: se navega normal y sale la pantalla que toca
                    if (miTurno === turno) {
                        window.location.assign(direccion.toString());
                    }
                });
        }

        campo.addEventListener('input', function () {
            window.clearTimeout(espera);
            espera = window.setTimeout(buscar, 300);
        });

        formulario.addEventListener('submit', function () {
            window.clearTimeout(espera);
            turno++;
        });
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

    document.addEventListener('DOMContentLoaded', function () {
        contrasenasVisibles();
        modalesConDatos();
        metodoDePago();
        motivoDeCancelacion();
        visorDeImagenes();
        cascadaDeUbicacion();
        if (typeof confirmarAcciones === 'function') {
            confirmarAcciones();
        }
        galeriaDeProducto();
        pestanasEnLaDireccion();
        busquedaViva();
        topePiezaUnica();
    });
})();
