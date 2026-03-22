namespace CompraProgramadaB3.Domain.Entidades
{
    public class ItemCestaPersonalizada
    {
        public long Id { get; set; }
        public long CestaPersonalizadaId { get; set; }
        public string Ticker { get; set; }
        public decimal Percentual { get; set; }
    }
}