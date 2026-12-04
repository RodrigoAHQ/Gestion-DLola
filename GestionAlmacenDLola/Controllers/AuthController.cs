using GestionAlmacenDLola.Data;
using GestionAlmacenDLola.Helpers;
using GestionAlmacenDLola.Models;
using GestionAlmacenDLola.Services;
using GestionAlmacenDLola.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestionAlmacenDLola.Controllers
{
    public class AuthController : Controller
    {
        private const string CookieCorreo = "DLola.Correo";
        private const string SesionBloqueoFin = "LoginBloqueoFin";
        private const string MsgCredenciales = "Credenciales incorrectas.";

        private readonly AppDbContext _context;
        private readonly RecaptchaService _recaptcha;
        private readonly EmailService _email;
        private readonly SeguridadOptions _seg;
        private readonly ILogger<AuthController> _logger;

        public AuthController(AppDbContext context, RecaptchaService recaptcha, EmailService email,
                              IOptions<SeguridadOptions> seg, ILogger<AuthController> logger)
        {
            _context = context;
            _recaptcha = recaptcha;
            _email = email;
            _seg = seg.Value;
            _logger = logger;
        }

        private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

        // ───────────────────────── LOGIN ─────────────────────────

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("UsuarioNombre") != null)
                return RedirectToAction("Index", "Dashboard");

            var model = new LoginViewModel();
            if (Request.Cookies.TryGetValue(CookieCorreo, out var correo))
            {
                model.Correo = correo;
                model.Recordarme = true;
            }

            // Si en esta sesión del navegador hubo un bloqueo aún vigente, se sigue mostrando el temporizador
            var fin = HttpContext.Session.GetString(SesionBloqueoFin);
            if (fin != null && DateTime.TryParse(fin, null, System.Globalization.DateTimeStyles.RoundtripKind, out var hasta))
                MostrarBloqueo(hasta);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // A. CAPTCHA: se valida en el servidor antes de autenticar
            if (!await _recaptcha.VerificarAsync(Request.Form["g-recaptcha-response"], Ip))
            {
                ModelState.AddModelError("", "Completa la verificación \"No soy un robot\".");
                return View(model);
            }

            var correo = model.Correo.Trim();
            var ahora = DateTime.UtcNow;
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

            // Estado de intentos: en la BD si el usuario existe; si no existe, en la sesión
            // (así la respuesta es idéntica y no se revela qué correos están registrados)
            int intentos;
            DateTime? bloqueadoHasta;
            if (usuario != null) { intentos = usuario.IntentosFallidos; bloqueadoHasta = usuario.BloqueadoHasta; }
            else LeerEstadoAnonimo(correo, out intentos, out bloqueadoHasta);

            // C. Bloqueo vigente: el servidor rechaza aunque el cliente omita el temporizador
            if (bloqueadoHasta > ahora)
            {
                MostrarBloqueo(bloqueadoHasta.Value);
                return View(model);
            }

            // Bloqueo vencido: se reinician los intentos
            if (bloqueadoHasta != null) { intentos = 0; bloqueadoHasta = null; }

            bool ok = usuario != null && usuario.Estado && PasswordHelper.Verificar(usuario.Clave, model.Clave);

            if (ok)
            {
                usuario!.IntentosFallidos = 0;
                usuario.BloqueadoHasta = null;
                usuario.UltimaIpIntento = Ip;
                await _context.SaveChangesAsync();
                HttpContext.Session.Remove(SesionBloqueoFin);

                HttpContext.Session.SetInt32("UsuarioId", usuario.IdUsuario);
                HttpContext.Session.SetString("UsuarioNombre", $"{usuario.Nombre} {usuario.Apellido}");
                HttpContext.Session.SetString("UsuarioRol", usuario.Rol);

                // F. Recordarme: solo el correo, en cookie HttpOnly/Secure/SameSite
                if (model.Recordarme)
                    Response.Cookies.Append(CookieCorreo, correo, new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.Strict,
                        IsEssential = true,
                        Expires = DateTimeOffset.UtcNow.AddDays(_seg.DiasRecordarCorreo)
                    });
                else
                    Response.Cookies.Delete(CookieCorreo);

                return RedirectToAction("Index", "Dashboard");
            }

            // B. Intento fallido
            intentos++;
            _logger.LogWarning("Login fallido para {Correo} desde IP {Ip} (intento {N}/{Max})",
                correo, Ip, intentos, _seg.MaxIntentosFallidos);

            if (intentos >= _seg.MaxIntentosFallidos)
                bloqueadoHasta = ahora.AddMinutes(_seg.MinutosBloqueo);

            if (usuario != null)
            {
                usuario.IntentosFallidos = intentos;
                usuario.BloqueadoHasta = bloqueadoHasta;
                usuario.UltimaIpIntento = Ip;
                await _context.SaveChangesAsync();
            }
            else GuardarEstadoAnonimo(correo, intentos, bloqueadoHasta);

            if (bloqueadoHasta != null)
            {
                _logger.LogWarning("Cuenta {Correo} bloqueada hasta {Hasta:u} (IP {Ip})", correo, bloqueadoHasta, Ip);
                MostrarBloqueo(bloqueadoHasta.Value);
            }
            else
            {
                ModelState.AddModelError("", MsgCredenciales);
                ViewBag.IntentosRestantes = _seg.MaxIntentosFallidos - intentos;
            }
            return View(model);
        }

        private void MostrarBloqueo(DateTime hastaUtc)
        {
            var segundos = (int)Math.Ceiling((hastaUtc - DateTime.UtcNow).TotalSeconds);
            if (segundos <= 0)
            {
                HttpContext.Session.Remove(SesionBloqueoFin);
                return;
            }
            HttpContext.Session.SetString(SesionBloqueoFin, hastaUtc.ToString("o"));
            ViewBag.SegundosBloqueo = segundos;
        }

        private void LeerEstadoAnonimo(string correo, out int intentos, out DateTime? hasta)
        {
            var clave = "LoginAnon:" + correo.ToLowerInvariant();
            var valor = HttpContext.Session.GetString(clave)?.Split('|');
            intentos = valor != null && int.TryParse(valor[0], out var n) ? n : 0;
            hasta = valor != null && valor.Length > 1 && DateTime.TryParse(valor[1], null,
                        System.Globalization.DateTimeStyles.RoundtripKind, out var h) ? h : null;
        }

        private void GuardarEstadoAnonimo(string correo, int intentos, DateTime? hasta) =>
            HttpContext.Session.SetString("LoginAnon:" + correo.ToLowerInvariant(), $"{intentos}|{hasta?.ToString("o")}");

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        // ──────────────── D. RECUPERACIÓN DE CONTRASEÑA ────────────────

        [HttpGet]
        public IActionResult RecuperarClave() => View(new RecuperarClaveViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecuperarClave(RecuperarClaveViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var correo = model.Correo.Trim();
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo && u.Estado);
            if (usuario != null)
            {
                var codigo = PasswordHelper.GenerarCodigo();
                usuario.TokenRecuperacionHash = PasswordHelper.HashToken(codigo);
                usuario.TokenRecuperacionExpira = DateTime.UtcNow.AddMinutes(_seg.MinutosTokenRecuperacion);
                await _context.SaveChangesAsync();

                var enlace = Url.Action(nameof(RestablecerClave), "Auth", new { correo }, Request.Scheme);
                var cuerpo = $@"<p>Hola {System.Net.WebUtility.HtmlEncode(usuario.Nombre)},</p>
<p>Recibimos una solicitud para restablecer tu contraseña en <b>Almacén D'Lola</b>.</p>
<p>Tu código de verificación es: <b style=""font-size:20px;letter-spacing:3px"">{codigo}</b></p>
<p>Es de un solo uso y vence en {_seg.MinutosTokenRecuperacion} minutos. Ingrésalo aquí: <a href=""{enlace}"">{enlace}</a></p>
<p>Si no solicitaste este cambio, ignora este correo; tu contraseña actual seguirá funcionando.</p>";
                try
                {
                    await _email.EnviarAsync(usuario.Correo, "Recuperación de contraseña - Almacén D'Lola", cuerpo);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error enviando correo de recuperación a {Correo}", usuario.Correo);
                }
            }
            else
            {
                _logger.LogInformation("Recuperación solicitada para correo no registrado/inactivo desde IP {Ip}", Ip);
            }

            // Respuesta genérica: no revela si el correo existe
            TempData["Info"] = "Si el correo está registrado, recibirás un código de verificación en unos minutos.";
            return RedirectToAction(nameof(RestablecerClave), new { correo });
        }

        [HttpGet]
        public IActionResult RestablecerClave(string? correo)
        {
            ViewBag.Politica = _seg.PoliticaClave;
            return View(new RestablecerClaveViewModel { Correo = correo ?? "" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestablecerClave(RestablecerClaveViewModel model)
        {
            ViewBag.Politica = _seg.PoliticaClave;

            var errores = _seg.PoliticaClave.Validar(model.NuevaClave);
            if (errores.Count > 0)
                ModelState.AddModelError(nameof(model.NuevaClave), _seg.PoliticaClave.MensajeError(errores));
            if (!ModelState.IsValid) return View(model);

            var correo = model.Correo.Trim();
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo && u.Estado);

            bool valido = usuario != null
                && usuario.TokenRecuperacionExpira > DateTime.UtcNow
                && PasswordHelper.TokenCoincide(usuario.TokenRecuperacionHash, model.Codigo);

            if (!valido)
            {
                // Un código expirado se invalida
                if (usuario != null && usuario.TokenRecuperacionExpira <= DateTime.UtcNow)
                {
                    usuario.TokenRecuperacionHash = null;
                    usuario.TokenRecuperacionExpira = null;
                    await _context.SaveChangesAsync();
                }
                _logger.LogWarning("Código de recuperación inválido para {Correo} desde IP {Ip}", correo, Ip);
                ModelState.AddModelError("", "El código es inválido o ha expirado. Solicita uno nuevo.");
                return View(model);
            }

            usuario!.Clave = PasswordHelper.Hash(model.NuevaClave);
            usuario.TokenRecuperacionHash = null;      // un solo uso
            usuario.TokenRecuperacionExpira = null;
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove(SesionBloqueoFin);

            TempData["Info"] = "Tu contraseña fue actualizada. Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }
    }
}
