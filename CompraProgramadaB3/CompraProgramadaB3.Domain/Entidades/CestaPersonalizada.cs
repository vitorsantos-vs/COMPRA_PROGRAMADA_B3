namespace CompraProgramadaB3.Domain.Entidades
{
    public class CestaPersonalizada
    {
        public long Id { get; set; }
        public long ClienteId { get; set; }
        public DateTime DataAtualizacao { get; set; }

        // Propriedade de navegação para facilitar a vida do motor
        public List<ItemCestaPersonalizada> Itens { get; set; } = new();
    }
}