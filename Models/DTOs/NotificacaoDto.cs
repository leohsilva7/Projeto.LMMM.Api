using System.Text.Json.Serialization;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class NotificacaoDto
    {
        public int Id { get; set; }
        public string Descricao { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public NotificacaoTipo Tipo { get; set; }
        public DateTime DataHora { get; set; }
    }
}
