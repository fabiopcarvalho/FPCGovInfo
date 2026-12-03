using System.IO;

using FPCGovInfo.Api;
using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed partial class ProposicoesViewModel
{
    private void CarregarTodosSenadores()
    {
        if (_senado is not { } api || !CarregarTodosSenadoresCommand.CanExecute(null))
        {
            return;
        }

        var ano = _ano;
        var cadastro = _cadastro.DistinctBy(pessoa => pessoa.Id).ToArray();
        Iniciar("Preparando a carga do Senado…", token => CarregarTodosSenadoresAsync(api, ano, cadastro, token), cargaGeral: true);
    }

    private async Task<string> CarregarTodosSenadoresAsync(IProposicoesSenadoApi api, int ano,
        ParlamentarProposicoes[] cadastro, CancellationToken token)
    {
        await GarantirCacheLidoAsync(ano, token);

        await CarregarListasPendentesSenadoAsync(api, ano, cadastro.Select(pessoa => pessoa.Id).ToArray(),
            progresso => Mensagem = progresso, token);

        var disponiveis = cadastro.Where(pessoa => _importacoesSenado.ContainsKey(pessoa.Id)).ToArray();
        var processos = new Dictionary<int, DetalheProposicaoSenado?>();
        for (var i = 0; i < disponiveis.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var pessoa = disponiveis[i];
            var pendentes = _importacoesSenado[pessoa.Id].Dados.Where(item => !item.DetalheConsultado).ToArray();
            var progresso = $"Temas e assinaturas · {i + 1}/{disponiveis.Length} senadores · {pessoa.Nome}";
            await CarregarDetalhesAsync(api, ano, pessoa.Id, pendentes, progresso, processos, token);
        }

        var semDetalhe = disponiveis.Sum(pessoa => _importacoesSenado[pessoa.Id].Dados.Count(item => !item.DetalheConsultado));
        return disponiveis.Length == cadastro.Length && semDetalhe == 0
            ? $"Carga concluída para {disponiveis.Length} senadores."
            : $"Listas disponíveis para {disponiveis.Length}/{cadastro.Length} senadores · {semDetalhe} vínculos com detalhe pendente.";
    }

    internal async Task<int[]?> PrepararAssinaturasParaAtuacaoAsync(int ano, int[] cadastro, Action<string> informar,
        CancellationToken token)
    {
        await ConsultaAtual.WaitAsync(token);
        await GarantirCacheLidoAsync(ano, token);
        token.ThrowIfCancellationRequested();
        if (_senado is { } senado)
        {
            await CarregarListasPendentesSenadoAsync(senado, ano, cadastro, informar, token);
            return cadastro.Where(_importacoesSenado.ContainsKey).ToArray();
        }

        if (_importacaoCamara is null)
        {
            informar("Assinaturas · Carregando os arquivos anuais da Câmara…");
            await CarregarAsync(ano, null, atualizar: false, token);
        }

        if (_importacaoCamara is null)
        {
            throw new InvalidDataException("As assinaturas da Câmara estão indisponíveis para este ano-base.");
        }

        return null;
    }

    private async Task CarregarListasPendentesSenadoAsync(IProposicoesSenadoApi api, int ano, int[] cadastro,
        Action<string> informar, CancellationToken token)
    {
        var pendentes = cadastro.Where(id => !_importacoesSenado.ContainsKey(id)).ToArray();
        var nomes = _cadastro.DistinctBy(item => item.Id).ToDictionary(item => item.Id, item => item.Nome);
        var consultados = cadastro.Length - pendentes.Length;
        for (var i = 0; i < pendentes.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var id = pendentes[i];
            informar($"Assinaturas · {consultados + i + 1}/{cadastro.Length} senadores · {nomes.GetValueOrDefault(id)}");
            try
            {
                await AtualizarListaSenadoAsync(api, ano, id, token);
            }
            catch (Exception erro) when (FalhaEmRegistroDoSenado(erro))
            {
                token.ThrowIfCancellationRequested();
                // A lista segue pendente para a próxima execução.
            }

            if (i + 1 < pendentes.Length)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(180), token);
            }
        }
    }

    private void CancelarPeloUsuario()
    {
        var cargaGeral = _cargaGeral;
        Cancelar();
        if (cargaGeral)
        {
            Mensagem = "Carga cancelada. Use Carregar todos os senadores para retomar.";
        }
    }
}
