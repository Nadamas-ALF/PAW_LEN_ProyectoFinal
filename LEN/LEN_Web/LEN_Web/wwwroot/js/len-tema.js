// ====================================================================
// len-tema.js - Tema claro y oscuro del panel administrativo
//
// Lo carga solo _LayoutAdmin, en el head y sin defer: tiene que poner
// el tema antes de que se pinte la pagina o se ve un destello claro.
// La tienda no lo carga nunca y por eso nunca queda oscura.
// ====================================================================

(function () {
    'use strict';

    var CLAVE = 'len-tema-admin';
    var raiz = document.documentElement;

    function leerGuardado() {
        try {
            return localStorage.getItem(CLAVE);
        } catch (e) {
            return null;
        }
    }

    function guardar(tema) {
        try {
            localStorage.setItem(CLAVE, tema);
        } catch (e) {
            // Sin almacenamiento el cambio vale hasta recargar
        }
    }

    // Sin eleccion guardada manda la preferencia del sistema
    function temaInicial() {
        var guardado = leerGuardado();

        if (guardado === 'oscuro' || guardado === 'claro') {
            return guardado;
        }

        return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches
            ? 'oscuro'
            : 'claro';
    }

    function aplicar(tema) {
        if (tema === 'oscuro') {
            raiz.setAttribute('data-bs-theme', 'dark');
        } else {
            raiz.removeAttribute('data-bs-theme');
        }
    }

    function pintarBoton(boton, tema) {
        var oscuro = tema === 'oscuro';
        var texto = oscuro ? 'Cambiar a tema claro' : 'Cambiar a tema oscuro';
        var icono = boton.querySelector('i');

        boton.setAttribute('aria-pressed', oscuro ? 'true' : 'false');
        boton.setAttribute('aria-label', texto);
        boton.setAttribute('title', texto);

        if (icono) {
            icono.className = oscuro ? 'bi bi-sun' : 'bi bi-moon-stars';
        }
    }

    var temaActual = temaInicial();
    aplicar(temaActual);

    document.addEventListener('DOMContentLoaded', function () {
        var boton = document.querySelector('[data-len-tema]');

        if (!boton) {
            return;
        }

        pintarBoton(boton, temaActual);

        boton.addEventListener('click', function () {
            temaActual = temaActual === 'oscuro' ? 'claro' : 'oscuro';
            aplicar(temaActual);
            guardar(temaActual);
            pintarBoton(boton, temaActual);
        });
    });
})();
