using System;
using System.Collections.Generic;

namespace CompraProgramadaB3.Domain.Entidades
{
    public class ApuracaoMensalIr
    {
        public string MesAno { get; set; } = string.Empty;
        public decimal TotalVendido { get; set; }
        public decimal TotalLucro { get; set; }
        public bool Isento { get; set; }
        public decimal ValorDarf { get; set; }
        public List<OperacaoVenda> DetalhesVendas { get; set; } = new();
    }

    // DTO auxiliar para mapearmos as vendas do banco de dados
    public class OperacaoVenda
    {
        public string Ticker { get; set; } = string.Empty;
        public int QuantidadeVendida { get; set; }
        public decimal PrecoVenda { get; set; }
        public decimal PrecoMedioCompra { get; set; }
        public decimal ValorTotalVenda => QuantidadeVendida * PrecoVenda;
        public decimal Lucro => QuantidadeVendida * (PrecoVenda - PrecoMedioCompra);
    }
}