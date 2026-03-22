namespace CompraProgramadaB3.Domain.Entidades
{
    public class ContaGrafica
    {
        public long Id { get; set; }
        public long ClienteId { get; set; }
        public string NumeroConta { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
    }
}