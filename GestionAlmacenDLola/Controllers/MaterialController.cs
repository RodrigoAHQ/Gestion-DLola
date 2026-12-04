using GestionAlmacenDLola.Data;
using GestionAlmacenDLola.Filters;
using GestionAlmacenDLola.Helpers;
using GestionAlmacenDLola.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionAlmacenDLola.Controllers
{
    public class MaterialController : Controller
    {
        private readonly AppDbContext _context;
        public MaterialController(AppDbContext context) { _context = context; }

        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen, Roles.JefeProduccion, Roles.InspectorCalidad)]
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string? search = null,
                                               string? sortBy = null, string? sortDir = null)
        {
            var resultado = await ConsultaMateriales(search, sortBy, sortDir)
                .AsNoTracking()
                .ToPagedResultAsync(page, pageSize);
            resultado.Search = search;
            resultado.SortBy = sortBy;
            resultado.SortDir = sortDir;
            return View(resultado);
        }

        // Endpoint JSON: GET /Material/Listar?page=1&pageSize=10&search=&sortBy=nombre&sortDir=asc
        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen, Roles.JefeProduccion, Roles.InspectorCalidad)]
        public async Task<IActionResult> Listar(int page = 1, int pageSize = 10, string? search = null,
                                                string? sortBy = null, string? sortDir = null)
        {
            var r = await ConsultaMateriales(search, sortBy, sortDir)
                .Select(m => new
                {
                    m.IdMaterial,
                    m.Nombre,
                    Marca = m.MarcaMaterial!.NombreMarca,
                    Tipo = m.TipoMaterial!.NombreTipo,
                    Presentacion = m.Presentacion!.NombrePresentacion,
                    m.StockActual,
                    m.StockMinimo,
                    m.Estado
                })
                .ToPagedResultAsync(page, pageSize);
            return Json(new { items = r.Items, totalItems = r.TotalItems, page = r.Page, pageSize = r.PageSize, totalPages = r.TotalPages });
        }

        private IQueryable<Material> ConsultaMateriales(string? search, string? sortBy, string? sortDir)
        {
            IQueryable<Material> q = _context.Materiales
                .Include(m => m.MarcaMaterial)
                .Include(m => m.TipoMaterial)
                .Include(m => m.Presentacion);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(m => m.Nombre.Contains(s)
                              || m.MarcaMaterial!.NombreMarca.Contains(s)
                              || m.TipoMaterial!.NombreTipo.Contains(s));
            }

            bool desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
            // Orden con desempate por Id para que la paginación sea estable
            return (sortBy?.ToLower()) switch
            {
                "id" => desc ? q.OrderByDescending(m => m.IdMaterial) : q.OrderBy(m => m.IdMaterial),
                "stock" => desc ? q.OrderByDescending(m => m.StockActual).ThenBy(m => m.IdMaterial)
                                : q.OrderBy(m => m.StockActual).ThenBy(m => m.IdMaterial),
                _ => desc ? q.OrderByDescending(m => m.Nombre).ThenBy(m => m.IdMaterial)
                          : q.OrderBy(m => m.Nombre).ThenBy(m => m.IdMaterial),
            };
        }

        [AutorizarRol(Roles.Administrador)]
        public async Task<IActionResult> Create()
        {
            await CargarListas();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken, AutorizarRol(Roles.Administrador)]
        public async Task<IActionResult> Create(Material material)
        {
            ModelState.Remove("MarcaMaterial"); ModelState.Remove("TipoMaterial"); ModelState.Remove("Presentacion");
            if (ModelState.IsValid)
            {
                material.FechaRegistro = DateTime.Now;
                material.Estado = true;
                _context.Materiales.Add(material);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Material registrado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            await CargarListas(material.IdMarca, material.IdTipoMaterial, material.IdPresentacion);
            return View(material);
        }

        [AutorizarRol(Roles.Administrador)]
        public async Task<IActionResult> Edit(int id)
        {
            var material = await _context.Materiales.FindAsync(id);
            if (material == null) return NotFound();
            await CargarListas(material.IdMarca, material.IdTipoMaterial, material.IdPresentacion);
            return View(material);
        }

        [HttpPost, ValidateAntiForgeryToken, AutorizarRol(Roles.Administrador)]
        public async Task<IActionResult> Edit(int id, Material material)
        {
            if (id != material.IdMaterial) return NotFound();
            ModelState.Remove("MarcaMaterial"); ModelState.Remove("TipoMaterial"); ModelState.Remove("Presentacion");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(material);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Material actualizado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Materiales.AnyAsync(m => m.IdMaterial == id)) return NotFound();
                    throw;
                }
            }
            await CargarListas(material.IdMarca, material.IdTipoMaterial, material.IdPresentacion);
            return View(material);
        }

        [AutorizarRol(Roles.Administrador, Roles.JefeAlmacen, Roles.JefeProduccion, Roles.InspectorCalidad)]
        public async Task<IActionResult> Details(int id)
        {
            var material = await _context.Materiales
                .Include(m => m.MarcaMaterial).Include(m => m.TipoMaterial).Include(m => m.Presentacion)
                .FirstOrDefaultAsync(m => m.IdMaterial == id);
            if (material == null) return NotFound();
            return View(material);
        }

        [HttpPost, ValidateAntiForgeryToken, AutorizarRol(Roles.Administrador)]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var material = await _context.Materiales.FindAsync(id);
            if (material != null)
            {
                material.Estado = !material.Estado;
                await _context.SaveChangesAsync();
                TempData["Success"] = material.Estado ? "Material activado correctamente." : "Material desactivado correctamente.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task CargarListas(int? idMarca = null, int? idTipo = null, int? idPres = null)
        {
            ViewBag.IdMarca = new SelectList(await _context.MarcasMaterial.Where(m => m.Estado).ToListAsync(), "IdMarca", "NombreMarca", idMarca);
            ViewBag.IdTipoMaterial = new SelectList(await _context.TiposMaterial.Where(t => t.Estado).ToListAsync(), "IdTipoMaterial", "NombreTipo", idTipo);
            ViewBag.IdPresentacion = new SelectList(await _context.Presentaciones.Where(p => p.Estado).ToListAsync(), "IdPresentacion", "NombrePresentacion", idPres);
        }
    }
}