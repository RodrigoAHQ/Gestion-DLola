using GestionAlmacenDLola.Data;
using GestionAlmacenDLola.Filters;
using GestionAlmacenDLola.Helpers;
using GestionAlmacenDLola.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionAlmacenDLola.Controllers
{
    public class ReporteController : Controller
    {
        private readonly AppDbContext _context;
        public ReporteController(AppDbContext context) { _context = context; }

        [AutorizarRol] // cualquier rol autenticado puede entrar al Centro de Reportes
        public IActionResult Index()
        {
            return View();
        }

        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen, Roles.JefeProduccion, Roles.InspectorCalidad)]
        public async Task<IActionResult> Inventario(int page = 1, int pageSize = 10, string? search = null)
        {
            var query = _context.Materiales
                .Include(m => m.MarcaMaterial)
                .Include(m => m.TipoMaterial)
                .Include(m => m.Presentacion)
                .Where(m => m.Estado);
            query = FiltrarMateriales(query, search);

            var resultado = await query
                .OrderBy(m => m.Nombre).ThenBy(m => m.IdMaterial)
                .AsNoTracking()
                .ToPagedResultAsync(page, pageSize);
            resultado.Search = search;

            // Se registra el reporte solo al generarlo (página 1), no en cada cambio de página
            if (page <= 1) await GuardarReporte("Inventario General");
            return View(resultado);
        }

        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen)]
        public async Task<IActionResult> Ingresos(DateTime? desde, DateTime? hasta)
        {
            var query = _context.IngresosMaterial
                .Include(i => i.Proveedor)
                .Include(i => i.Usuario)
                .Include(i => i.DetallesIngreso)
                .ThenInclude(d => d.Material)
                .AsQueryable();
            if (desde.HasValue) query = query.Where(i => i.FechaIngreso >= desde.Value);
            if (hasta.HasValue) query = query.Where(i => i.FechaIngreso <= hasta.Value.AddDays(1));
            ViewBag.Desde = desde;
            ViewBag.Hasta = hasta;
            await GuardarReporte("Reporte de Ingresos");
            return View(await query.OrderByDescending(i => i.FechaIngreso).ToListAsync());
        }

        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen)]
        public async Task<IActionResult> Salidas(DateTime? desde, DateTime? hasta)
        {
            var query = _context.SalidasMaterial
                .Include(s => s.Usuario)
                .Include(s => s.DetallesSalida)
                .ThenInclude(d => d.Material)
                .AsQueryable();
            if (desde.HasValue) query = query.Where(s => s.FechaSalida >= desde.Value);
            if (hasta.HasValue) query = query.Where(s => s.FechaSalida <= hasta.Value.AddDays(1));
            ViewBag.Desde = desde;
            ViewBag.Hasta = hasta;
            await GuardarReporte("Reporte de Salidas");
            return View(await query.OrderByDescending(s => s.FechaSalida).ToListAsync());
        }

        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen, Roles.JefeProduccion)]
        public async Task<IActionResult> BajoStock(int page = 1, int pageSize = 10, string? search = null)
        {
            var query = _context.Materiales
                .Include(m => m.MarcaMaterial)
                .Include(m => m.TipoMaterial)
                .Include(m => m.Presentacion)
                .Where(m => m.Estado && m.StockActual <= m.StockMinimo);
            query = FiltrarMateriales(query, search);

            var resultado = await query
                .OrderBy(m => m.StockActual).ThenBy(m => m.IdMaterial)
                .AsNoTracking()
                .ToPagedResultAsync(page, pageSize);
            resultado.Search = search;

            if (page <= 1) await GuardarReporte("Materiales con Bajo Stock");
            return View(resultado);
        }

        private static IQueryable<Material> FiltrarMateriales(IQueryable<Material> query, string? search)
        {
            if (string.IsNullOrWhiteSpace(search)) return query;
            var s = search.Trim();
            return query.Where(m => m.Nombre.Contains(s)
                                 || m.MarcaMaterial!.NombreMarca.Contains(s)
                                 || m.TipoMaterial!.NombreTipo.Contains(s));
        }

        private async Task GuardarReporte(string tipo)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId.HasValue)
            {
                _context.Reportes.Add(new Reporte
                {
                    TipoReporte = tipo,
                    FechaGeneracion = DateTime.Now,
                    Descripcion = $"Generado por usuario ID {usuarioId}",
                    IdUsuario = usuarioId.Value
                });
                await _context.SaveChangesAsync();
            }
        }
    }
}