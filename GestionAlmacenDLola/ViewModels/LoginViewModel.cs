using System.ComponentModel.DataAnnotations;

namespace GestionAlmacenDLola.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = null!;

        [Required(ErrorMessage = "La clave es obligatoria")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Clave { get; set; } = null!;

        // Solo recuerda el correo (cookie HttpOnly); nunca la contraseña
        [Display(Name = "Recordarme")]
        public bool Recordarme { get; set; }
    }

    public class RecuperarClaveViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = null!;
    }

    public class RestablecerClaveViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = null!;

        [Required(ErrorMessage = "Ingresa el código que recibiste por correo")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "El código tiene 8 caracteres")]
        [Display(Name = "Código de verificación")]
        public string Codigo { get; set; } = null!;

        [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string NuevaClave { get; set; } = null!;

        [Required(ErrorMessage = "Confirma la nueva contraseña")]
        [DataType(DataType.Password)]
        [Compare(nameof(NuevaClave), ErrorMessage = "Las contraseñas no coinciden")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmarClave { get; set; } = null!;
    }
}
