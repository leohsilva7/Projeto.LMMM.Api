namespace Projeto.LMMM.Api.Models.DTOs
{
    public class HoleriteDto
    {
        public string NomeFuncionario { get; set; }
        public DateTime Referencia { get; set; }
        public int HoraExtra { get; set; }
        public decimal INSS { get; set; }
        public decimal IRRF { get; set; }
        public decimal Beneficios { get; set; }
        public decimal Outros { get; set; }
    }
}
