using GestionAlmacenDLola.Helpers;
using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;

namespace GestionAlmacenDLola.Services
{
    /// <summary>Valida el token de Google reCAPTCHA v2 en el servidor.</summary>
    public class RecaptchaService
    {
        private readonly HttpClient _http;
        private readonly RecaptchaOptions _opciones;
        private readonly ILogger<RecaptchaService> _logger;

        public RecaptchaService(HttpClient http, IOptions<RecaptchaOptions> opciones, ILogger<RecaptchaService> logger)
        {
            _http = http;
            _opciones = opciones.Value;
            _logger = logger;
        }

        public string SiteKey => _opciones.SiteKey;

        public async Task<bool> VerificarAsync(string? token, string? ip)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            if (string.IsNullOrWhiteSpace(_opciones.SecretKey))
            {
                _logger.LogError("Recaptcha:SecretKey no está configurada.");
                return false;
            }

            try
            {
                var datos = new Dictionary<string, string>
                {
                    ["secret"] = _opciones.SecretKey,
                    ["response"] = token
                };
                if (!string.IsNullOrEmpty(ip)) datos["remoteip"] = ip;

                var resp = await _http.PostAsync("https://www.google.com/recaptcha/api/siteverify", new FormUrlEncodedContent(datos));
                var resultado = await resp.Content.ReadFromJsonAsync<RespuestaGoogle>();
                return resultado?.Success == true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo validar reCAPTCHA con Google.");
                return false;
            }
        }

        private class RespuestaGoogle
        {
            [JsonPropertyName("success")] public bool Success { get; set; }
        }
    }
}
