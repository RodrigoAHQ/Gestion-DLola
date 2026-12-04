function togglePassword(inputId, btn) {
    const input = document.getElementById(inputId);
    const icon = btn.querySelector('i');
    if (input.type === 'password') {
        input.type = 'text';
        icon.classList.remove('bi-eye');
        icon.classList.add('bi-eye-slash');
    } else {
        input.type = 'password';
        icon.classList.remove('bi-eye-slash');
        icon.classList.add('bi-eye');
    }
}

function confirmarAccion(url, mensaje, tipo, titulo) {
    document.getElementById('modalConfirmacionTitulo').innerText = titulo || 'Confirmar acción';
    document.getElementById('modalConfirmacionMensaje').innerText = mensaje;
    document.getElementById('formConfirmacion').action = url;
    const btn = document.getElementById('btnConfirmar');
    if (tipo === 'peligro') {
        btn.className = 'btn btn-danger';
        btn.innerText = 'Eliminar';
    } else {
        btn.className = 'btn btn-warning';
        btn.innerText = 'Confirmar';
    }
    new bootstrap.Modal(document.getElementById('modalConfirmacion')).show();
}

// ===== Paginación: estado de carga al cambiar de página / buscar =====
function mostrarCargandoLista() {
    document.querySelectorAll('.lista-paginada').forEach(el => el.classList.add('cargando'));
    document.querySelectorAll('.paginacion-cargando').forEach(el => el.classList.remove('d-none'));
}
document.addEventListener('click', function (e) {
    const link = e.target.closest('.paginacion .page-item:not(.disabled):not(.active) a');
    if (link) mostrarCargandoLista();
});
// Al volver con el botón "Atrás" el navegador puede restaurar la página con el estado de carga
window.addEventListener('pageshow', function () {
    document.querySelectorAll('.lista-paginada').forEach(el => el.classList.remove('cargando'));
    document.querySelectorAll('.paginacion-cargando').forEach(el => el.classList.add('d-none'));
});

// ===== Indicador de robustez de contraseña (partial _IndicadorClave) =====
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('.indicador-clave').forEach(function (ind) {
        const input = document.getElementById(ind.dataset.input);
        if (!input) return;
        const reglas = {
            min: v => v.length >= parseInt(ind.dataset.min || '8'),
            may: v => /[A-ZÁÉÍÓÚÑ]/.test(v),
            minLetra: v => /[a-záéíóúñ]/.test(v),
            num: v => /\d/.test(v),
            sim: v => /[^A-Za-z0-9ÁÉÍÓÚÑáéíóúñ]/.test(v)
        };
        const barra = ind.querySelector('.progress-bar');
        const texto = ind.querySelector('.nivel-texto');

        function evaluar() {
            const v = input.value;
            const items = ind.querySelectorAll('[data-regla]');
            let cumplidas = 0;
            items.forEach(li => {
                const ok = reglas[li.dataset.regla](v);
                if (ok) cumplidas++;
                li.className = ok ? 'text-success' : 'text-muted';
                li.querySelector('i').className = ok ? 'bi bi-check-circle-fill' : 'bi bi-circle';
            });
            const pct = v.length === 0 ? 0 : Math.round(cumplidas / items.length * 100);
            let nivel = '—', color = 'bg-secondary';
            if (v.length > 0) {
                if (pct === 100) { nivel = 'Fuerte'; color = 'bg-success'; }
                else if (pct >= 60) { nivel = 'Media'; color = 'bg-warning'; }
                else { nivel = 'Débil'; color = 'bg-danger'; }
            }
            barra.style.width = Math.max(pct, v.length ? 10 : 0) + '%';
            barra.className = 'progress-bar ' + color;
            texto.textContent = nivel;
        }
        input.addEventListener('input', evaluar);
        evaluar();
    });
});
