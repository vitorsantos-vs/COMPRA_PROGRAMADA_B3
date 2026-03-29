using System.Collections.Generic;
using System.Threading.Tasks;
using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Domain.Entidades
{
    // NOVO: Entidade para mapear a tabela de login
    public class UsuarioLogin
    {
        public long Id { get; set; }
        public string Cpf { get; set; } = string.Empty;
        public string SenhaHash { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public long? ClienteId { get; set; }
    }
}

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface IClienteRepository
    {
        Task<IEnumerable<Cliente>> ObterClientesAtivosAsync();
        Task<ContaGrafica> ObterContaMasterAsync();
        Task<ContaGrafica> ObterContaFilhoteAsync(long clienteId);

        Task<long> CadastrarClienteAsync(Cliente cliente);

        Task<IEnumerable<Cliente>> ObterClientesPersonalizadosAsync();
        Task SalvarCestaVipAsync(long clienteId, IEnumerable<ItemCestaPersonalizada> itens);

        Task<IEnumerable<ItemCestaPersonalizada>> ObterCestaVipAsync(long clienteId);

        Task CriarContaGraficaAsync(long clienteId, string numeroConta, string tipo);

        // --- NOVOS MÉTODOS DE AUTENTICAÇÃO ---
        Task CadastrarLoginAsync(string cpf, string senhaHash, string perfil, long? clienteId);
        Task<UsuarioLogin> ObterLoginPorCpfAsync(string cpf);

        // --- NOVOS MÉTODOS DE CONTA CORRENTE (CAIXA) ---
        Task<ContaCorrente> ObterContaCorrenteAsync(long clienteId);
        Task AtualizarSaldoContaCorrenteAsync(long clienteId, decimal novoSaldo);
    }
}