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

        for (var i = 0; i < cadastro.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var pessoa = cadastro[i];
            if (_importacoesSenado.ContainsKey(pessoa.Id))
            {
                continue;
            }

            Mensagem = $"Proposições · {i + 1}/{cadastro.Length} senadores · {pessoa.Nome}";
            try
            {
                await AtualizarListaSenadoAsync(api, ano, pessoa.Id, token);
            }
            catch (Exception erro) when (FalhaEmRegistroDoSenado(erro))
            {
                token.ThrowIfCancellationRequested();
                // A lista segue pendente para a próxima execução.
            }
        }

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
