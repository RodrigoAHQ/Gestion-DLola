using Microsoft.EntityFrameworkCore;

namespace GestionAlmacenDLola.Helpers
{
    /// <summary>Datos que necesita el partial _Paginacion (independiente del tipo de item).</summary>
    public interface IPaginado
    {
        int TotalItems { get; }
        int Page { get; }
        int PageSize { get; }
        int TotalPages { get; }
        int Desde { get; }
        int Hasta { get; }
        string? Search { get; }
        string? SortBy { get; }
        string? SortDir { get; }
    }

    /// <summary>Resultado paginado: { Items, TotalItems, Page, PageSize, TotalPages } + filtros actuales.</summary>
    public class PagedResult<T> : IPaginado
    {
        public static readonly int[] TamanosPermitidos = { 10, 25, 50 };
        public const int PageSizeMaximo = 100;

        public List<T> Items { get; set; } = new();
        public int TotalItems { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);

        // Filtros actuales (para mantenerlos al cambiar de página)
        public string? Search { get; set; }
        public string? SortBy { get; set; }
        public string? SortDir { get; set; }

        public int Desde => TotalItems == 0 ? 0 : (Page - 1) * PageSize + 1;
        public int Hasta => Math.Min(Page * PageSize, TotalItems);
    }

    public static class PaginacionExtensions
    {
        public static (int page, int pageSize) Normalizar(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > PagedResult<object>.PageSizeMaximo) pageSize = PagedResult<object>.PageSizeMaximo;
            return (page, pageSize);
        }

        /// <summary>La consulta debe venir ya ordenada (ORDER BY estable) para que Skip/Take sea consistente.</summary>
        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page, int pageSize)
        {
            (page, pageSize) = Normalizar(page, pageSize);
            var total = await query.CountAsync();

            // Si piden una página mayor que la última, se devuelve la última
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return new PagedResult<T> { Items = items, TotalItems = total, Page = page, PageSize = pageSize };
        }
    }
}
