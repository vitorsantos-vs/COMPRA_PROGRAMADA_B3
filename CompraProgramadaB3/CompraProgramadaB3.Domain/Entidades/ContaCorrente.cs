namespace CompraProgramadaB3.Domain.Entidades
{
    public class ContaCorrente
    {
        public long Id { get; set; }
        public long ClienteId { get; set; }
        public decimal Saldo { get; set; }
        public DateTime DataUltimaAtualizacao { get; set; }
    }
}