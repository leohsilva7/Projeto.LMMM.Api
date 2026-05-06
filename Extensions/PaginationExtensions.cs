using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Models.DTOs.Pagination;

namespace Projeto.LMMM.Api.Extensions
{
    public static class PaginationExtensions
    {
        public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
                this IQueryable<T> query,
                int pageNumber,
                int pageSize
            )
        {
            var totalRecords = await query.CountAsync();
            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return new PagedResponse<T>(items, pageNumber, pageSize, totalRecords);
        }
    }
}
