namespace CompraProgramadaB3.Domain.Entidades
{
    public class Rebalanceamento
    {
        public long Id { get; set; }
        public long ClienteId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string TickerVendido { get; set; } = string.Empty;
        public string TickerComprado { get; set; } = string.Empty;
        public decimal ValorVenda { get; set; }
        public DateTime DataRebalaceamento { get; set; }
    }
}