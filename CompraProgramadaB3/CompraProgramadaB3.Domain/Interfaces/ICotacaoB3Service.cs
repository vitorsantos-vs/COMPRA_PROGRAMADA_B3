namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface ICotacaoB3Service
    {
        // O método que já existia
        decimal ObterPrecoFechamento(string nomeArquivo, string ticker);

        // ADICIONE ESTA LINHA:
        Task SincronizarBaseDeAtivosAsync();
    }
}