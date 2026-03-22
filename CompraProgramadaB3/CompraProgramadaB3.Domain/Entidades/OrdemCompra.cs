namespace CompraProgramadaB3.Domain.Entidades
{
    public class OrdemCompra
    {
        public long Id { get; set; }
        public long ContaMasterId { get; set; }
        public string Ticker { get; set; } = string.Empty;
        public int Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }
        public string TipoMercado { get; set; } = string.Empty;
        public DateTime DataExecucao { get; set; }
    }
}