namespace CompraProgramadaB3.Domain.Entidades
{
    public class AtivoB3
    {
        public int Id { get; set; }
        public string Ticker { get; set; }
        public string NomePregao { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataUltimaAtualizacao { get; set; }
    }
}