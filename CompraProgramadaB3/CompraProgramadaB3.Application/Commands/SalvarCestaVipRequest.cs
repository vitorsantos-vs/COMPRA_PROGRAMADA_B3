using System.Collections.Generic;
using System.Linq;
using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Application.Commands
{
    public class SalvarCestaVipRequest
    {
        public long ClienteId { get; set; }
        public List<ItemCestaVip> Itens { get; set; } = new List<ItemCestaVip>();

        // NOVO: Faz o "de-para" dos dados da API para o formato que o Repositório/Domain exigem
        public IEnumerable<ItemCestaPersonalizada> MapearParaDominio()
        {
            return Itens.Select(i => new ItemCestaPersonalizada
            {
                Ticker = i.Ticker,
                Percentual = i.Percentual
            });
        }
    }

    public class ItemCestaVip
    {
        public string Ticker { get; set; }
        public decimal Percentual { get; set; }
    }
}