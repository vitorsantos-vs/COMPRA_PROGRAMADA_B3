namespace CompraProgramadaB3.Domain.Entidades
{
    public class Cliente
    {
        public long Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string CPF { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal ValorMensal { get; set; }
        public bool Ativo { get; set; } = true;
        public string TipoCesta { get; set; } = "PADRAO";
        public DateTime DataAdesao { get; set; }
    }
}