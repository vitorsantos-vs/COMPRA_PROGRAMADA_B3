namespace CompraProgramadaB3.Domain.Entidades
{
    public class EventoIR
    {
        public long Id { get; set; }
        public long ClienteId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public decimal ValorBase { get; set; }
        public decimal ValorIR { get; set; }
        public bool PublicadoKafka { get; set; }
        public DateTime DataEvento { get; set; }
    }
}