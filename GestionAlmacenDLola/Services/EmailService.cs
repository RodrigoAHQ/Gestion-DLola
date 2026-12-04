using GestionAlmacenDLola.Helpers;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace GestionAlmacenDLola.Services
{
    /// <summary>Envío de correos por SMTP configurable (sección "Smtp").</summary>
    public class EmailService
    {
        private readonly SmtpOptions _smtp;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<SmtpOptions> smtp, IWebHostEnvironment env, ILogger<EmailService> logger)
        {
            _smtp = smtp.Value;
            _env = env;
            _logger = logger;
        }

        public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            if (string.IsNullOrWhiteSpace(_smtp.Host))
            {
                // Sin SMTP configurado: en desarrollo se muestra en consola para poder probar el flujo
                if (_env.IsDevelopment())
                    _logger.LogWarning("SMTP no configurado. Correo para {Destino} | {Asunto}\n{Cuerpo}", destinatario, asunto, cuerpoHtml);
                else
                    _logger.LogError("SMTP no configurado: no se pudo enviar el correo '{Asunto}'.", asunto);
                return;
            }

            using var mensaje = new MailMessage
            {
                From = new MailAddress(_smtp.Remitente, _smtp.NombreRemitente),
                Subject = asunto,
                Body = cuerpoHtml,
                IsBodyHtml = true
            };
            mensaje.To.Add(destinatario);

            using var cliente = new SmtpClient(_smtp.Host, _smtp.Port)
            {
                EnableSsl = _smtp.EnableSsl,
                Credentials = new NetworkCredential(_smtp.Usuario, _smtp.Clave)
            };
            await cliente.SendMailAsync(mensaje);
        }
    }
}
