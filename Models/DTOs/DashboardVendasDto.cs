namespace Projeto.LMMM.Api.Models.DTOs
{
    public class DashboardVendasDto
    {
        public DateOnly? Data { get; set; }
        public int? TotalPedidos { get; set; }
        public decimal? TotalFaturamento { get; set; }
    }
}
