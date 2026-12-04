namespace GestionAlmacenDLola.Helpers
{
    /// <summary>Sección "Seguridad" de appsettings.json.</summary>
    public class SeguridadOptions
    {
        public int MaxIntentosFallidos { get; set; } = 3;
        public int MinutosBloqueo { get; set; } = 5;
        public int MinutosTokenRecuperacion { get; set; } = 15;
        public int DiasRecordarCorreo { get; set; } = 30;
        public PoliticaClaveOptions PoliticaClave { get; set; } = new();
    }

    public class PoliticaClaveOptions
    {
        public int LongitudMinima { get; set; } = 8;
        public bool RequiereMayuscula { get; set; } = true;
        public bool RequiereMinuscula { get; set; } = true;
        public bool RequiereNumero { get; set; } = true;
        public bool RequiereSimbolo { get; set; } = true;

        /// <summary>Devuelve la lista de reglas que la clave NO cumple (vacía = válida).</summary>
        public List<string> Validar(string? clave)
        {
            clave ??= "";
            var errores = new List<string>();
            if (clave.Length < LongitudMinima) errores.Add($"al menos {LongitudMinima} caracteres");
            if (RequiereMayuscula && !clave.Any(char.IsUpper)) errores.Add("una letra mayúscula");
            if (RequiereMinuscula && !clave.Any(char.IsLower)) errores.Add("una letra minúscula");
            if (RequiereNumero && !clave.Any(char.IsDigit)) errores.Add("un número");
            if (RequiereSimbolo && clave.All(char.IsLetterOrDigit)) errores.Add("un símbolo (ej. !@#$%)");
            return errores;
        }

        public string MensajeError(List<string> errores) => "La contraseña debe tener " + string.Join(", ", errores) + ".";
    }

    /// <summary>Sección "Recaptcha" (claves de Google reCAPTCHA v2).</summary>
    public class RecaptchaOptions
    {
        public string SiteKey { get; set; } = "";
        public string SecretKey { get; set; } = "";
    }

    /// <summary>Sección "Smtp". Si Host está vacío, el correo no se envía y (solo en Development) se escribe en el log.</summary>
    public class SmtpOptions
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string Usuario { get; set; } = "";
        public string Clave { get; set; } = "";
        public string Remitente { get; set; } = "";
        public string NombreRemitente { get; set; } = "Almacén D'Lola";
    }
}
