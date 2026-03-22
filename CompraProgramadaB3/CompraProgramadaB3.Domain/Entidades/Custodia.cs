namespace CompraProgramadaB3.Domain.Entidades
{
    public class Custodia
    {
        public long Id { get; set; }
        public long ContaGraficaId { get; set; }
        public string Ticker { get; set; } = string.Empty;
        public int Quantidade { get; set; }
        public decimal PrecoMedio { get; set; }
        public DateTime DataUltimaAtualizacao { get; set; }
    }
}