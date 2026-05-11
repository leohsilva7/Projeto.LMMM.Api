namespace Projeto.LMMM.Api.Models.DTOs.Pagination;

public class PaginationFilter
{
    private const int MaxPageSize = 50;
    private int _pageSize = 10;

    public PaginationFilter()
    {
    }

    public PaginationFilter(int pageNumber, int pageSize)
    {
        PageNumber = pageNumber < 1 ? 1 : pageNumber;
        PageSize = pageSize > MaxPageSize ? MaxPageSize : pageSize;
    }

    public int PageNumber { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }
}