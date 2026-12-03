using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void AbaAtuacaoAbreRecorteMantemVinculosEOrdenaPorContagem() => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var fonte = new AtuacaoDeTeste();
        var proposicoes = new ProposicoesDeTeste(ano);
        using var vm = new ProposicoesViewModel(proposicoes, null, null, ano, _ => { });
        Uri? aberto = null;
        var atuacao = new AtuacaoLegislativaViewModel(false, ano, fonte, new(fonte, proposicoes, false), uri => aberto = uri,
            vm.PrepararAssinaturasParaAtuacaoAsync);
        vm.ConfigurarAtuacao(atuacao);
        var painel = new ProposicoesView { DataContext = vm };
        var janela = new Window { Content = painel, Opacity = 0, ShowInTaskbar = false, ShowActivated = false, Width = 960, Height = 650 };
        janela.Show();
        try
        {
            AguardarSenadoNaInterface(() =>
            {
                vm.AlterarContexto(ano, ativo: true);
                vm.DefinirCadastro([new(42, "Álvaro", "AB", "SP"), new(43, "Beatriz", "CD", "RN")]);
                return vm.ConsultaAtual;
            });
            var aba = (TabItem)painel.FindName("AbaAtuacaoLegislativa");
            AguardarSenadoNaInterface(() =>
            {
                aba.SetCurrentValue(TabItem.IsSelectedProperty, true);
                atuacao.Indicador = atuacao.Indicadores.Single(item => item.Id == IndicadorAtuacao.Comissoes);
                return atuacao.LeituraAtual;
            });
            janela.UpdateLayout();
            Assert.IsTrue(atuacao.Aberto);
            var recorte = (AtuacaoLegislativaView)painel.FindName("PainelAtuacao");
            var carregarTodos = (Button)recorte.FindName("CarregarTodosIndicadores");
            var ranking = (DataGrid)recorte.FindName("RankingAtuacao");
            var detalhe = (DataGrid)recorte.FindName("RegistrosAtuacao");
            Assert.IsTrue(recorte.IsVisible);
            Assert.AreSame(atuacao.CarregarTodosIndicadoresCommand, carregarTodos.Command);
            Assert.IsTrue(carregarTodos.IsEnabled);
            Assert.HasCount(2, ranking.Items);
            Assert.AreEqual("Total", ranking.Columns.Single(item => (string)item.Header == "Registros").SortMemberPath);
            Assert.IsNull(((LinhaAtuacao)ranking.Items[0]).Total);
            ranking.SelectedIndex = 0;
            AguardarSenadoNaInterface(atuacao.AtualizarCommand.ExecuteAsync);
            Assert.AreEqual(1, ((LinhaAtuacao)ranking.Items[0]).Total);
            Assert.IsNull(((LinhaAtuacao)ranking.Items[1]).Total);
            Assert.HasCount(2, detalhe.Items);
            atuacao.Recorte = atuacao.Recortes.Single(item => item.Papel == "Suplente");
            Assert.HasCount(1, detalhe.Items);
            Assert.AreEqual("Suplente", ((RegistroAtuacao)detalhe.Items[0]).Papel);
            atuacao.AbrirRegistroCommand.Execute(detalhe.Items[0]);
            Assert.AreEqual("dadosabertos.camara.leg.br", aberto?.Host);
            vm.AlterarContexto(ano + 1, ativo: true);
            Assert.IsFalse(atuacao.AtualizarCommand.CanExecute(null));
            Assert.IsEmpty(detalhe.Items);
        }
        finally
        {
            janela.Close();
        }
    });

    [TestMethod]
    public void CargaDeTodosOsIndicadoresRetomaCacheEPreservaCargaAoTrocarFiltro() => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var votacaoIniciada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberarVotacao = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fonte = new AtuacaoDeTeste
        {
            AntesDaConsulta = async (indicador, id, token) =>
            {
                if (indicador == IndicadorAtuacao.Votos)
                {
                    votacaoIniciada.TrySetResult();
                    await liberarVotacao.Task.WaitAsync(token);
                }
            }
        };
        var proposicoes = new ProposicoesDeTeste(ano);
        using var vm = new ProposicoesViewModel(proposicoes, null, null, ano, _ => { });
        var atuacao = new AtuacaoLegislativaViewModel(false, ano, fonte, new(fonte, proposicoes, false), _ => { },
            vm.PrepararAssinaturasParaAtuacaoAsync);
        vm.ConfigurarAtuacao(atuacao);
        var data = DateTimeOffset.UtcNow;
        fonte.SalvarAtuacao(false, ano, IndicadorAtuacao.Relatorias, 42, new(data, new([])), CancellationToken.None);
        AguardarSenadoNaInterface(() =>
        {
            vm.AlterarContexto(ano, ativo: true);
            vm.DefinirCadastro([new(42, "Álvaro", "AB", "SP"), new(43, "Beatriz", "CD", "RN")]);
            atuacao.Aberto = true;
            atuacao.Busca = "Álvaro";
            return atuacao.LeituraAtual;
        });

        Task carga = Task.CompletedTask;
        AguardarSenadoNaInterface(() =>
        {
            carga = atuacao.CarregarTodosIndicadoresCommand.ExecuteAsync();
            return votacaoIniciada.Task;
        });
        Assert.IsTrue(atuacao.Carregando);
        Assert.IsFalse(atuacao.AtualizarCommand.CanExecute(null));
        atuacao.Indicador = atuacao.Indicadores.Single(item => item.Id == IndicadorAtuacao.Comissoes);
        liberarVotacao.SetResult();
        AguardarSenadoNaInterface(() => carga);

        Assert.Contains("8/8 indicadores", atuacao.Mensagem);
        Assert.IsFalse(fonte.Consultas.Contains((IndicadorAtuacao.Relatorias, 42)));
        Assert.IsTrue(fonte.Consultas.Contains((IndicadorAtuacao.Relatorias, 43)));
        Assert.IsTrue(fonte.Consultas.Contains((IndicadorAtuacao.Comissoes, 43)));
        Assert.AreEqual(1, atuacao.Linhas.Single().Total);
        Assert.HasCount(2, fonte.LerAtuacao(false, ano, IndicadorAtuacao.Presenca));
        Assert.IsTrue(fonte.LerAtuacao(false, ano, IndicadorAtuacao.Pareceres).ContainsKey(0));
        var consultas = fonte.Consultas.Count;
        AguardarSenadoNaInterface(atuacao.CarregarTodosIndicadoresCommand.ExecuteAsync);
        Assert.AreEqual(consultas, fonte.Consultas.Count);
    });

    [TestMethod]
    public void CargaDeTodosOsIndicadoresSenadoRetomaApos429ECompletaAssinaturasParaDesfechos() => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var limitado = true;
        var fonte = new AtuacaoDeTeste
        {
            AntesDaConsulta = (indicador, id, _) => indicador == IndicadorAtuacao.Pareceres && limitado
                ? Task.FromException(new HttpRequestException("Limite de teste", null, HttpStatusCode.TooManyRequests))
                : Task.CompletedTask
        };
        var proposicoes = new ProposicoesDeTeste(ano);
        using var vm = new ProposicoesViewModel(proposicoes, null, proposicoes, ano, _ => { });
        var atuacao = new AtuacaoLegislativaViewModel(true, ano, fonte, new(fonte, proposicoes, true), _ => { },
            vm.PrepararAssinaturasParaAtuacaoAsync);
        vm.ConfigurarAtuacao(atuacao);
        fonte.SalvarAtuacao(true, ano, IndicadorAtuacao.Aprovados, 0,
            new(DateTimeOffset.UtcNow, new([], CadastroCoberto: [42])), CancellationToken.None);
        AguardarSenadoNaInterface(() =>
        {
            vm.AlterarContexto(ano, ativo: true);
            vm.DefinirCadastro([new(42, "Álvaro", "AB", "SP"), new(43, "Beatriz", "CD", "RN")]);
            atuacao.Aberto = true;
            return atuacao.LeituraAtual;
        });

        AguardarSenadoNaInterface(atuacao.CarregarTodosIndicadoresCommand.ExecuteAsync);
        Assert.Contains("HTTP 429", atuacao.Mensagem);
        Assert.IsTrue(fonte.LerAtuacao(true, ano, IndicadorAtuacao.Relatorias).ContainsKey(0));
        Assert.IsEmpty(fonte.LerAtuacao(true, ano, IndicadorAtuacao.Pareceres));
        Assert.AreEqual(0, proposicoes.ConsultasSenado);

        limitado = false;
        AguardarSenadoNaInterface(atuacao.CarregarTodosIndicadoresCommand.ExecuteAsync);
        Assert.Contains("8/8 indicadores", atuacao.Mensagem);
        Assert.AreEqual(1, fonte.Consultas.Count(item => item == (IndicadorAtuacao.Relatorias, 0)));
        Assert.AreEqual(2, proposicoes.ConsultasSenado);
        Assert.IsEmpty(proposicoes.DetalhesConsultados);
        var aprovados = fonte.LerAtuacao(true, ano, IndicadorAtuacao.Aprovados)[0].Dados;
        Assert.IsTrue(aprovados.CadastroCoberto?.Order().ToArray() is [42, 43]);
    });

    [TestMethod]
    public void CancelarCargaGeralConservaIndicadoresJaGravados() => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var parecerIniciado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fonte = new AtuacaoDeTeste
        {
            AntesDaConsulta = async (indicador, id, token) =>
            {
                if (indicador == IndicadorAtuacao.Pareceres)
                {
                    parecerIniciado.TrySetResult();
                    await Task.Delay(Timeout.InfiniteTimeSpan, token);
                }
            }
        };
        var proposicoes = new ProposicoesDeTeste(ano);
        using var vm = new ProposicoesViewModel(proposicoes, null, proposicoes, ano, _ => { });
        var atuacao = new AtuacaoLegislativaViewModel(true, ano, fonte, new(fonte, proposicoes, true), _ => { },
            vm.PrepararAssinaturasParaAtuacaoAsync);
        vm.ConfigurarAtuacao(atuacao);
        AguardarSenadoNaInterface(() =>
        {
            vm.AlterarContexto(ano, ativo: true);
            vm.DefinirCadastro([new(42, "Álvaro", "AB", "SP")]);
            atuacao.Aberto = true;
            return atuacao.LeituraAtual;
        });

        Task carga = Task.CompletedTask;
        AguardarSenadoNaInterface(() =>
        {
            carga = atuacao.CarregarTodosIndicadoresCommand.ExecuteAsync();
            return parecerIniciado.Task;
        });
        Assert.IsTrue(atuacao.CancelarCommand.CanExecute(null));
        atuacao.CancelarCommand.Execute(null);
        AguardarSenadoNaInterface(() => carga);

        Assert.Contains("Carga cancelada", atuacao.Mensagem);
        Assert.IsTrue(fonte.LerAtuacao(true, ano, IndicadorAtuacao.Relatorias).ContainsKey(0));
        Assert.IsEmpty(fonte.LerAtuacao(true, ano, IndicadorAtuacao.Pareceres));
        Assert.IsTrue(atuacao.CarregarTodosIndicadoresCommand.CanExecute(null));
    });

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ColunasDeFrequenciaAparecemNoIndicadorDaCasaEContamMarcacoesDistintas(bool senado) => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var fonte = new AtuacaoDeTeste();
        var proposicoes = new ProposicoesDeTeste(ano);
        using var vm = new ProposicoesViewModel(proposicoes, null, senado ? proposicoes : null, ano, _ => { });
        var atuacao = new AtuacaoLegislativaViewModel(senado, ano, fonte, new(fonte, proposicoes, senado), _ => { },
            vm.PrepararAssinaturasParaAtuacaoAsync);
        vm.ConfigurarAtuacao(atuacao);
        RegistroAtuacao registro = new(42, "1", new DateOnly(ano, 2, 1), "Referência", "Plenário", "", "", null);
        var primeiro = registro with { Papel = senado ? "Não compareceu" : "Ausência" };
        var segundo = registro with { Chave = "2", Papel = senado ? "Presente sem voto" : "Ausência justificada" };
        var terceiro = registro with { Chave = "3", Papel = senado ? "Presente sem voto" : "Presença" };
        fonte.SalvarAtuacao(senado, ano, IndicadorAtuacao.Presenca, senado ? 0 : 42,
            new(DateTimeOffset.UtcNow, new([primeiro, primeiro, segundo, terceiro])), CancellationToken.None);

        var painel = new AtuacaoLegislativaView { DataContext = atuacao };
        var janela = new Window { Content = painel, Opacity = 0, ShowInTaskbar = false, ShowActivated = false, Width = 960, Height = 650 };
        janela.Show();
        try
        {
            AguardarSenadoNaInterface(() =>
            {
                vm.AlterarContexto(ano, ativo: true);
                vm.DefinirCadastro([new(42, "Álvaro", "AB", "SP"), new(43, "Beatriz", "CD", "RN")]);
                atuacao.Aberto = true;
                return atuacao.LeituraAtual;
            });
            var ranking = (DataGrid)painel.FindName("RankingAtuacao");
            var recortes = (ComboBox)painel.FindName("RecorteAtuacao");
            var faltas = ranking.Columns.Single(coluna => coluna.SortMemberPath == nameof(LinhaAtuacao.Faltas));
            var presente = ranking.Columns.Single(coluna => coluna.SortMemberPath == nameof(LinhaAtuacao.PresenteSemVoto));
            var ausente = ranking.Columns.Single(coluna => coluna.SortMemberPath == nameof(LinhaAtuacao.NaoCompareceu));
            Assert.AreEqual(Visibility.Collapsed, faltas.Visibility);
            Assert.AreEqual(Visibility.Collapsed, presente.Visibility);
            Assert.AreEqual(Visibility.Collapsed, ausente.Visibility);

            AguardarSenadoNaInterface(() =>
            {
                atuacao.Indicador = atuacao.Indicadores.Single(item => item.Id == IndicadorAtuacao.Presenca);
                return atuacao.LeituraAtual;
            });
            Assert.AreEqual(senado ? Visibility.Collapsed : Visibility.Visible, faltas.Visibility);
            Assert.AreEqual(senado ? Visibility.Visible : Visibility.Collapsed, presente.Visibility);
            Assert.AreEqual(presente.Visibility, ausente.Visibility);
            Assert.AreEqual(0, recortes.SelectedIndex);

            var linha = atuacao.Linhas[0];
            Assert.AreEqual(3, linha.Total);
            Assert.AreEqual(senado ? null : 2, linha.Faltas);
            Assert.AreEqual(senado ? 2 : null, linha.PresenteSemVoto);
            Assert.AreEqual(senado ? 1 : null, linha.NaoCompareceu);
            Assert.AreEqual(senado ? 0 : null, atuacao.Linhas[1].NaoCompareceu);
            Assert.IsNull(atuacao.Linhas[1].Faltas);

            ranking.SelectedIndex = 0;
            AguardarSenadoNaInterface(() =>
            {
                var recorte = atuacao.Recortes.Single(item => item.Nome == (senado ? "Não compareceu" : "Faltas sem justificativa"));
                recortes.SetCurrentValue(ComboBox.SelectedItemProperty, recorte);
                return Task.CompletedTask;
            });
            Assert.AreEqual(1, atuacao.Selecionado?.Total);
            Assert.AreEqual(primeiro.Papel, atuacao.Registros.Select(item => item.Papel).Distinct().Single());
            Assert.AreEqual(linha.Faltas, atuacao.Selecionado?.Faltas);
            Assert.AreEqual(linha.PresenteSemVoto, atuacao.Selecionado?.PresenteSemVoto);
        }
        finally
        {
            janela.Close();
        }
    });

    private sealed class AtuacaoDeTeste : IAtuacaoApi, IAtuacaoCache
    {
        private readonly ConcurrentDictionary<(bool Senado, int Ano, IndicadorAtuacao Indicador, int Pessoa),
            ProposicoesImportadas<DadosAtuacao>> _dados = new();
        public ConcurrentQueue<(IndicadorAtuacao Indicador, int Pessoa)> Consultas { get; } = new();
        public Func<IndicadorAtuacao, int, CancellationToken, Task>? AntesDaConsulta { get; init; }

        public async Task<DadosAtuacao> ConsultarAtuacaoAsync(IndicadorAtuacao indicador, int ano, int parlamentar,
            CancellationToken cancellationToken)
        {
            Consultas.Enqueue((indicador, parlamentar));
            if (AntesDaConsulta is { } antes)
            {
                await antes(indicador, parlamentar, cancellationToken);
            }

            RegistroAtuacao titular = new(parlamentar, "47", new DateOnly(ano - 1, 3, 1), "CE", "",
                "Titular", "Comissão de Educação", new Uri("https://dadosabertos.camara.leg.br/api/v2/orgaos/47"), new DateOnly(ano, 1, 31));
            var suplente = titular with { Data = new DateOnly(ano, 2, 1), Papel = "Suplente", Fim = null };
            return new DadosAtuacao([titular, suplente]);
        }

        public IReadOnlyDictionary<int, ProposicoesImportadas<DadosAtuacao>> LerAtuacao(
            bool senado, int ano, IndicadorAtuacao indicador) =>
            _dados.Where(item => item.Key.Senado == senado && item.Key.Ano == ano && item.Key.Indicador == indicador)
                .ToDictionary(item => item.Key.Pessoa, item => item.Value);

        public void SalvarAtuacao(bool senado, int ano, IndicadorAtuacao indicador, int parlamentar,
            ProposicoesImportadas<DadosAtuacao> dados, CancellationToken cancellationToken) =>
            _dados[(senado, ano, indicador, parlamentar)] = dados;
    }
}
