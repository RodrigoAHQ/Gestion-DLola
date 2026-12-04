using GestionAlmacenDLola.Models;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace GestionAlmacenDLola.Helpers
{
    /// <summary>
    /// Hash de contraseñas con PBKDF2 + salt aleatorio (PasswordHasher de ASP.NET Core Identity,
    /// HMAC-SHA512, 100 000 iteraciones). No requiere paquetes adicionales.
    /// </summary>
    public static class PasswordHelper
    {
        private static readonly PasswordHasher<Usuario> _hasher = new();

        public static string Hash(string clave) => _hasher.HashPassword(null!, clave);

        public static bool Verificar(string hashGuardado, string claveIngresada)
        {
            if (!EsHash(hashGuardado)) return false; // nunca comparar en texto plano
            var r = _hasher.VerifyHashedPassword(null!, hashGuardado, claveIngresada);
            return r != PasswordVerificationResult.Failed;
        }

        /// <summary>Detecta si el valor ya es un hash de Identity v3 (y no una clave en texto plano).</summary>
        public static bool EsHash(string? valor)
        {
            if (string.IsNullOrEmpty(valor) || valor.Length < 60) return false;
            Span<byte> buffer = new byte[valor.Length];
            return Convert.TryFromBase64String(valor, buffer, out int n) && n >= 61 && buffer[0] == 0x01;
        }

        /// <summary>Hash SHA-256 (hex) para tokens de recuperación: son aleatorios y de vida corta.</summary>
        public static string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim().ToUpperInvariant())));

        public static bool TokenCoincide(string? hashGuardado, string tokenIngresado)
        {
            if (string.IsNullOrEmpty(hashGuardado)) return false;
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(hashGuardado), Encoding.ASCII.GetBytes(HashToken(tokenIngresado)));
        }

        /// <summary>Código de 8 caracteres sin caracteres ambiguos (0/O, 1/I).</summary>
        public static string GenerarCodigo()
        {
            const string alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            return RandomNumberGenerator.GetString(alfabeto, 8);
        }
    }
}
