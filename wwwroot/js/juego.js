// Minijuego "Atrapa los documentos" para la pantalla de espera de registro.
// API: window.trackinJuego = { iniciar(idCanvas), detener() }
(function () {
  'use strict';

  var CLAVE_RECORD = 'trackin.juego.record';
  var FUENTE = 'Manrope, Segoe UI, sans-serif';
  var COLOR_FONDO = '#f6f8fc';
  var COLOR_TEXTO = '#15233d';
  var COLOR_CARPETA = '#ff6900';
  var COLOR_BORDE_HOJA = '#b6d0ec';
  var COLOR_OK = '#1a9a4b';
  var COLOR_MAL = '#d23a2f';
  var VIDAS_MAX = 3;

  var sesion = null; // estado de la sesión activa (null = detenido)

  function leerRecord() {
    try {
      var v = parseInt(window.localStorage.getItem(CLAVE_RECORD), 10);
      return isNaN(v) ? 0 : v;
    } catch (e) { return 0; }
  }

  function guardarRecord(v) {
    try { window.localStorage.setItem(CLAVE_RECORD, String(v)); } catch (e) { /* sin almacenamiento */ }
  }

  function esCampoDeTexto(el) {
    if (!el) return false;
    var t = (el.tagName || '').toUpperCase();
    return t === 'INPUT' || t === 'TEXTAREA' || t === 'SELECT' || el.isContentEditable === true;
  }

  function rectRedondeado(ctx, x, y, w, h, r) {
    r = Math.min(r, w / 2, h / 2);
    ctx.beginPath();
    ctx.moveTo(x + r, y);
    ctx.lineTo(x + w - r, y);
    ctx.quadraticCurveTo(x + w, y, x + w, y + r);
    ctx.lineTo(x + w, y + h - r);
    ctx.quadraticCurveTo(x + w, y + h, x + w - r, y + h);
    ctx.lineTo(x + r, y + h);
    ctx.quadraticCurveTo(x, y + h, x, y + h - r);
    ctx.lineTo(x, y + r);
    ctx.quadraticCurveTo(x, y, x + r, y);
    ctx.closePath();
  }

  function corazon(ctx, cx, cy, s, lleno) {
    ctx.beginPath();
    ctx.moveTo(cx, cy + s * 0.9);
    ctx.bezierCurveTo(cx - s * 1.4, cy - s * 0.1, cx - s * 0.7, cy - s * 1.1, cx, cy - s * 0.35);
    ctx.bezierCurveTo(cx + s * 0.7, cy - s * 1.1, cx + s * 1.4, cy - s * 0.1, cx, cy + s * 0.9);
    ctx.closePath();
    if (lleno) {
      ctx.fillStyle = COLOR_MAL;
      ctx.fill();
    } else {
      ctx.strokeStyle = '#c9d3e3';
      ctx.lineWidth = 1.5;
      ctx.stroke();
    }
  }

  function dibujarHoja(ctx, h) {
    ctx.save();
    ctx.translate(h.x, h.y);
    ctx.rotate(h.rot);
    var w = h.w, a = h.h;
    ctx.fillStyle = '#ffffff';
    ctx.strokeStyle = COLOR_BORDE_HOJA;
    ctx.lineWidth = 1.5;
    rectRedondeado(ctx, -w / 2, -a / 2, w, a, 3);
    ctx.fill();
    ctx.stroke();
    // 3 líneas grises
    ctx.strokeStyle = '#c8cfdb';
    ctx.lineWidth = 2;
    ctx.lineCap = 'round';
    for (var i = 0; i < 3; i++) {
      var ly = -a / 2 + a * (0.5 + i * 0.16);
      ctx.beginPath();
      ctx.moveTo(-w * 0.32, ly);
      ctx.lineTo(w * (i === 2 ? 0.12 : 0.32), ly);
      ctx.stroke();
    }
    // marca: palomita verde o X roja
    ctx.lineWidth = 3;
    ctx.lineCap = 'round';
    ctx.lineJoin = 'round';
    var mx = 0, my = -a * 0.27, m = w * 0.16;
    ctx.beginPath();
    if (h.bueno) {
      ctx.strokeStyle = COLOR_OK;
      ctx.moveTo(mx - m, my);
      ctx.lineTo(mx - m * 0.25, my + m * 0.8);
      ctx.lineTo(mx + m, my - m * 0.7);
    } else {
      ctx.strokeStyle = COLOR_MAL;
      ctx.moveTo(mx - m, my - m);
      ctx.lineTo(mx + m, my + m);
      ctx.moveTo(mx + m, my - m);
      ctx.lineTo(mx - m, my + m);
    }
    ctx.stroke();
    ctx.restore();
  }

  function dibujarCarpeta(ctx, s) {
    var x = s.carpetaX - s.carpetaW / 2;
    var y = s.carpetaY;
    var w = s.carpetaW, h = s.carpetaH;
    ctx.save();
    if (s.destello > 0) {
      ctx.shadowColor = COLOR_OK;
      ctx.shadowBlur = 18 * Math.min(1, s.destello / 0.25);
    } else if (s.golpe > 0) {
      ctx.shadowColor = COLOR_MAL;
      ctx.shadowBlur = 18 * Math.min(1, s.golpe / 0.25);
    }
    ctx.fillStyle = COLOR_CARPETA;
    // pestaña
    rectRedondeado(ctx, x, y - 8, w * 0.38, 16, 5);
    ctx.fill();
    // cuerpo
    rectRedondeado(ctx, x, y, w, h, 8);
    ctx.fill();
    ctx.shadowBlur = 0;
    // brillo frontal
    ctx.fillStyle = 'rgba(255,255,255,0.18)';
    rectRedondeado(ctx, x + 4, y + h * 0.35, w - 8, h * 0.6, 6);
    ctx.fill();
    ctx.restore();
  }

  function dibujarOverlay(ctx, s, titulo, lineas) {
    ctx.fillStyle = 'rgba(246,248,252,0.86)';
    ctx.fillRect(0, 0, s.W, s.H);
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillStyle = COLOR_TEXTO;
    var y = s.H / 2 - (lineas.length * 14 + (titulo ? 20 : 0)) / 2 + 10;
    if (titulo) {
      ctx.font = '800 ' + Math.round(Math.min(30, s.W / 16)) + 'px ' + FUENTE;
      ctx.fillText(titulo, s.W / 2, y);
      y += 34;
    }
    ctx.font = '600 ' + Math.round(Math.min(16, s.W / 38)) + 'px ' + FUENTE;
    for (var i = 0; i < lineas.length; i++) {
      ctx.fillText(lineas[i], s.W / 2, y + i * 26);
    }
  }

  function nuevaPartida(s) {
    s.puntos = 0;
    s.vidas = VIDAS_MAX;
    s.hojas = [];
    s.efectos = [];
    s.tiempoSpawn = 0.4;
    s.estado = 'jugando';
    s.destello = 0;
    s.golpe = 0;
  }

  function terminarPartida(s) {
    s.estado = 'fin';
    if (s.puntos > s.record) {
      s.record = s.puntos;
      guardarRecord(s.record);
    }
  }

  function actualizar(s, dt) {
    if (s.destello > 0) s.destello -= dt;
    if (s.golpe > 0) s.golpe -= dt;

    // efectos flotantes (siguen vivos incluso en pantalla de fin)
    for (var e = s.efectos.length - 1; e >= 0; e--) {
      var ef = s.efectos[e];
      ef.vida -= dt;
      ef.y -= 40 * dt;
      if (ef.vida <= 0) s.efectos.splice(e, 1);
    }

    if (s.estado !== 'jugando') return;

    // movimiento con teclado
    var dir = (s.teclas.der ? 1 : 0) - (s.teclas.izq ? 1 : 0);
    if (dir !== 0) s.objetivoX += dir * 520 * dt;
    var mitad = s.carpetaW / 2;
    s.objetivoX = Math.max(mitad, Math.min(s.W - mitad, s.objetivoX));
    s.carpetaX = s.objetivoX;

    // dificultad según puntos
    var vel = Math.min(380, 105 + s.puntos * 3.6);
    var intervalo = Math.max(0.42, 1.15 - s.puntos * 0.014);
    var probMala = Math.min(0.42, 0.25 + s.puntos * 0.004);

    s.tiempoSpawn -= dt;
    if (s.tiempoSpawn <= 0) {
      s.tiempoSpawn += intervalo * (0.8 + Math.random() * 0.4);
      var hw = 34, margen = hw / 2 + 6;
      s.hojas.push({
        x: margen + Math.random() * (s.W - margen * 2),
        y: -30,
        w: hw,
        h: 44,
        rot: (Math.random() - 0.5) * 0.5,
        vrot: (Math.random() - 0.5) * 0.8,
        vy: vel * (0.9 + Math.random() * 0.25),
        bueno: Math.random() >= probMala
      });
    }

    var topeCarpeta = s.carpetaY;
    for (var i = s.hojas.length - 1; i >= 0; i--) {
      var h = s.hojas[i];
      h.y += h.vy * dt;
      h.rot += h.vrot * dt;
      var fondo = h.y + h.h / 2;
      var dentroX = Math.abs(h.x - s.carpetaX) < (s.carpetaW / 2 + h.w / 2 - 6);
      if (fondo >= topeCarpeta && h.y - h.h / 2 < topeCarpeta + s.carpetaH && dentroX) {
        if (h.bueno) {
          s.puntos++;
          s.destello = 0.25;
          s.efectos.push({ x: h.x, y: topeCarpeta - 14, txt: '+1', color: COLOR_OK, vida: 0.8, vidaMax: 0.8 });
        } else {
          s.vidas--;
          s.golpe = 0.25;
          s.efectos.push({ x: h.x, y: topeCarpeta - 14, txt: '−1', color: COLOR_MAL, vida: 0.8, vidaMax: 0.8 });
        }
        s.hojas.splice(i, 1);
        if (s.vidas <= 0) { terminarPartida(s); return; }
      } else if (h.y - h.h > s.H) {
        s.hojas.splice(i, 1); // se cayó sin atrapar: sin penalización
      }
    }
  }

  function dibujar(s) {
    var ctx = s.ctx;
    ctx.clearRect(0, 0, s.W, s.H);
    ctx.fillStyle = COLOR_FONDO;
    ctx.fillRect(0, 0, s.W, s.H);

    for (var i = 0; i < s.hojas.length; i++) dibujarHoja(ctx, s.hojas[i]);
    dibujarCarpeta(ctx, s);

    // efectos
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.font = '800 18px ' + FUENTE;
    for (var e = 0; e < s.efectos.length; e++) {
      var ef = s.efectos[e];
      ctx.globalAlpha = Math.max(0, ef.vida / ef.vidaMax);
      ctx.fillStyle = ef.color;
      ctx.fillText(ef.txt, ef.x, ef.y);
    }
    ctx.globalAlpha = 1;

    // marcador
    ctx.textAlign = 'left';
    ctx.textBaseline = 'top';
    ctx.fillStyle = COLOR_TEXTO;
    ctx.font = '700 16px ' + FUENTE;
    ctx.fillText('Puntos: ' + s.puntos, 14, 12);
    ctx.font = '600 13px ' + FUENTE;
    ctx.globalAlpha = 0.7;
    ctx.fillText('Récord: ' + s.record, 14, 34);
    ctx.globalAlpha = 1;

    // vidas arriba a la derecha
    for (var v = 0; v < VIDAS_MAX; v++) {
      corazon(ctx, s.W - 20 - v * 26, 22, 8, v < s.vidas);
    }

    if (s.estado === 'espera') {
      dibujarOverlay(ctx, s, '', [
        'Atrapa las hojas con ✓ y esquiva las ✗',
        'Clic o Espacio para empezar'
      ]);
    } else if (s.estado === 'fin') {
      dibujarOverlay(ctx, s, '¡Fin del juego!', [
        'Puntos: ' + s.puntos,
        'Clic o Espacio para jugar otra vez'
      ]);
    }
  }

  function iniciar(idCanvas) {
    detener();
    var canvas = document.getElementById(idCanvas);
    if (!canvas || !canvas.getContext) return;
    var ctx = canvas.getContext('2d');
    if (!ctx) return;

    var s = {
      canvas: canvas, ctx: ctx, W: 640, H: 300,
      estado: 'espera', puntos: 0, vidas: VIDAS_MAX, record: leerRecord(),
      hojas: [], efectos: [], tiempoSpawn: 0, destello: 0, golpe: 0,
      carpetaW: 96, carpetaH: 38, carpetaX: 320, carpetaY: 0, objetivoX: 320,
      teclas: { izq: false, der: false },
      raf: 0, ultimo: 0, observador: null, escuchas: []
    };
    sesion = s;

    function ajustar() {
      var r = canvas.getBoundingClientRect();
      var w = Math.max(1, r.width || 640);
      var h = Math.max(1, r.height || 300);
      var dpr = window.devicePixelRatio || 1;
      var pw = Math.round(w * dpr), ph = Math.round(h * dpr);
      if (canvas.width !== pw) canvas.width = pw;
      if (canvas.height !== ph) canvas.height = ph;
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      var anteriorW = s.W;
      s.W = w; s.H = h;
      s.carpetaY = h - s.carpetaH - 12;
      s.objetivoX = s.objetivoX * (w / anteriorW);
      s.carpetaX = s.objetivoX;
    }

    function enPantalla() {
      if (!canvas.isConnected) return false;
      var r = canvas.getBoundingClientRect();
      return r.width > 0 && r.height > 0 && r.bottom > 0 && r.top < (window.innerHeight || 0);
    }

    function xDesdeCliente(cx) {
      var r = canvas.getBoundingClientRect();
      var x = cx - r.left;
      s.objetivoX = Math.max(s.carpetaW / 2, Math.min(s.W - s.carpetaW / 2, x));
      if (s.estado !== 'jugando') s.carpetaX = s.objetivoX;
    }

    function empezarOReiniciar() {
      if (s.estado !== 'jugando') nuevaPartida(s);
    }

    function agregar(objetivo, tipo, fn, opciones) {
      objetivo.addEventListener(tipo, fn, opciones);
      s.escuchas.push([objetivo, tipo, fn, opciones]);
    }

    agregar(canvas, 'mousemove', function (ev) { xDesdeCliente(ev.clientX); });
    agregar(canvas, 'mousedown', function (ev) { xDesdeCliente(ev.clientX); empezarOReiniciar(); });
    agregar(canvas, 'touchstart', function (ev) {
      if (ev.touches.length) xDesdeCliente(ev.touches[0].clientX);
      empezarOReiniciar();
      ev.preventDefault();
    }, { passive: false });
    agregar(canvas, 'touchmove', function (ev) {
      if (ev.touches.length) xDesdeCliente(ev.touches[0].clientX);
      ev.preventDefault();
    }, { passive: false });

    agregar(document, 'keydown', function (ev) {
      if (esCampoDeTexto(document.activeElement) || esCampoDeTexto(ev.target)) return;
      if (ev.code === 'Space' || ev.key === ' ') {
        if (!enPantalla()) return;
        ev.preventDefault();
        if (!ev.repeat) empezarOReiniciar();
      } else if (ev.key === 'ArrowLeft' || ev.key === 'ArrowRight') {
        if (!enPantalla()) return;
        ev.preventDefault();
        if (ev.key === 'ArrowLeft') s.teclas.izq = true; else s.teclas.der = true;
      }
    });
    agregar(document, 'keyup', function (ev) {
      if (ev.key === 'ArrowLeft') s.teclas.izq = false;
      else if (ev.key === 'ArrowRight') s.teclas.der = false;
    });
    agregar(window, 'blur', function () { s.teclas.izq = false; s.teclas.der = false; });

    if (typeof ResizeObserver !== 'undefined') {
      s.observador = new ResizeObserver(function () { ajustar(); });
      s.observador.observe(canvas);
    }
    agregar(window, 'resize', ajustar);

    ajustar();
    s.carpetaX = s.objetivoX = s.W / 2;

    function bucle(t) {
      if (sesion !== s) return;
      var dt = s.ultimo ? (t - s.ultimo) / 1000 : 0;
      s.ultimo = t;
      if (dt > 0.05) dt = 0.05; // evita saltos tras pausas de pestaña
      actualizar(s, dt);
      dibujar(s);
      s.raf = window.requestAnimationFrame(bucle);
    }
    s.raf = window.requestAnimationFrame(bucle);
  }

  function detener() {
    var s = sesion;
    sesion = null;
    if (!s) return;
    if (s.raf) window.cancelAnimationFrame(s.raf);
    if (s.observador) { try { s.observador.disconnect(); } catch (e) { /* nada */ } }
    for (var i = 0; i < s.escuchas.length; i++) {
      var l = s.escuchas[i];
      l[0].removeEventListener(l[1], l[2], l[3]);
    }
    s.escuchas = [];
  }

  window.trackinJuego = { iniciar: iniciar, detener: detener };
})();
