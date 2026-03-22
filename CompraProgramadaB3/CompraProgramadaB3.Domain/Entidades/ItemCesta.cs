namespace CompraProgramadaB3.Domain.Entidades
{
    public class ItemCesta
    {
        public long iD { get; set; }
        public long CestaiD { get; set; }
        public string Ticker { get; set; } = string.Empty;
        public decimal Percentual { get; set; }
    }
}