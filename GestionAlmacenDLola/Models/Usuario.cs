using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionAlmacenDLola.Models
{
    public class Usuario
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdUsuario { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = null!;

        [Required(ErrorMessage = "El apellido es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Apellido")]
        public string Apellido { get; set; } = null!;

        [Required(ErrorMessage = "El correo es obligatorio")]
        [StringLength(150)]
        [EmailAddress(ErrorMessage = "Correo inválido")]
        [Display(Name = "Correo")]
        public string Correo { get; set; } = null!;

        [Required(ErrorMessage = "La clave es obligatoria")]
        [StringLength(255)]
        [Display(Name = "Clave")]
        public string Clave { get; set; } = null!;

        [Display(Name = "Estado")]
        public bool Estado { get; set; } = true;

        [Required]
        [StringLength(50)]
        [Display(Name = "Rol")]
        public string Rol { get; set; } = null!;

        // ── Seguridad de acceso ──
        // Intentos fallidos consecutivos; se reinicia al iniciar sesión o al vencer el bloqueo
        public int IntentosFallidos { get; set; } = 0;

        // Fecha (UTC) hasta la que la cuenta está bloqueada; null = no bloqueada
        public DateTime? BloqueadoHasta { get; set; }

        [StringLength(45)]
        public string? UltimaIpIntento { get; set; }

        // Recuperación de contraseña: se guarda solo el hash SHA-256 del código (un solo uso)
        [StringLength(64)]
        public string? TokenRecuperacionHash { get; set; }

        public DateTime? TokenRecuperacionExpira { get; set; }

        public ICollection<PedidoMaterial> PedidosMaterial { get; set; } = new List<PedidoMaterial>();
        public ICollection<IngresoMaterial> IngresosMaterial { get; set; } = new List<IngresoMaterial>();
        public ICollection<SalidaMaterial> SalidasMaterial { get; set; } = new List<SalidaMaterial>();
        public ICollection<Reporte> Reportes { get; set; } = new List<Reporte>();
    }
}