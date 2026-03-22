using System;

namespace CompraProgramadaB3.Domain.Entidades
{
    public class AtivoDisponivel
    {
        public int Id { get; set; }
        public string Ticker { get; set; }
        public string NomePregao { get; set; }
        public DateTime DataAtualizacao { get; set; }
        public int Ativo { get; set; } // 1 para Ativo, 0 para Inativo
    }
}