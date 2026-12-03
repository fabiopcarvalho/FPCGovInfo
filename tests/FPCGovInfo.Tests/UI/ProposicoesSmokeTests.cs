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
    public void MenuAlternaGastosEProposicoesNasDuasCasasERespeitaAnoBase() => ExecutarEmSta(() =>
    {
        var ano = DateTime.Today.Year;
        var camara = new EmptyApiClient();
        var fonteSenado = new SenadoDeTeste(ano);
        var legislativo = new ProposicoesDeTeste(ano);
        using var senado = new SenadoresViewModel(fonteSenado, fonteSenado, (_, _) => { });
        var janelas = new SilentWindows();
        using var vm = new MainWindowViewModel(camara, new EmptyCache(), new DeputadoExpenseLoader(camara),
            new SilentNotifications(), janelas, new ImportadorDeTeste(ano), senado);
        Uri? ficha = null;
        vm.ConfigurarProposicoes(legislativo, legislativo, endereco => ficha = endereco);
        var janela = new MainWindow(vm) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0, Width = 960 };
        janela.Show();
        try
        {
            AguardarSenadoNaInterface(() => senado.InitializeAsync(ano));
            vm.ProposicoesDeputados!.DefinirCadastro([new ParlamentarProposicoes(42, "Álvaro", "AB", "SP")]);
            var seletor = (ComboBox)janela.FindName("SeletorModoPrincipal");
            var abas = (TabControl)janela.FindName("AbasPrincipais");
            var gastosCamara = (Grid)janela.FindName("PainelGastosDeputados");
            var propsCamara = (ProposicoesView)janela.FindName("PainelProposicoesDeputados");
            var propsSenado = (ProposicoesView)janela.FindName("PainelProposicoesSenadores");
            var gastosSenado = (SenadoresView)janela.FindName("AbaSenadores");
            Assert.AreEqual(0, seletor.SelectedIndex);
            Assert.AreEqual(Visibility.Visible, gastosCamara.Visibility);
            Assert.AreEqual(Visibility.Collapsed, propsCamara.Visibility);
            Assert.AreEqual(0, legislativo.ConsultasSenado);

            AguardarSenadoNaInterface(() =>
            {
                seletor.SelectedIndex = 1;
                return vm.ProposicoesDeputados.ConsultaAtual;
            });
            janela.UpdateLayout();
            Assert.AreEqual(Visibility.Collapsed, gastosCamara.Visibility);
            Assert.AreEqual(Visibility.Visible, propsCamara.Visibility);
            var pessoas = (DataGrid)propsCamara.FindName("Parlamentares");
            var materias = (DataGrid)propsCamara.FindName("Materias");
            Assert.HasCount(1, pessoas.Items);
            var graficosDeputados = (Button)janela.FindName("GraficosProposicoesDeputados");
            var graficosSenadores = (Button)janela.FindName("GraficosProposicoesSenadores");
            Assert.AreSame(vm.GraficosProposicoesDeputadosCommand, graficosDeputados.Command);
            Assert.AreSame(vm.GraficosProposicoesSenadoresCommand, graficosSenadores.Command);
            AguardarSenadoNaInterface(vm.GraficosProposicoesDeputadosCommand!.ExecuteAsync);
            Assert.IsNotNull(janelas.GraficoProposicoesAberto);
            Assert.IsFalse(janelas.GraficoProposicoesAberto.Senado);
            var resultadoCamara = janelas.GraficoProposicoesAberto.Consultar(null, null, somentePl: false);
            Assert.AreEqual(2, resultadoCamara.Total);
            var vinculoCamara = resultadoCamara.Linhas.Single().Materias.Single(item => item.Proposicao.Tipo == "PL");
            Assert.AreEqual(1, vinculoCamara.Ordem);
            Assert.AreEqual("www.camara.leg.br", vinculoCamara.Proposicao.Ficha.Host);
            AguardarSenadoNaInterface(vm.GraficosProposicoesSenadoresCommand!.ExecuteAsync);
            Assert.IsNotNull(janelas.GraficoProposicoesAberto);
            Assert.IsTrue(janelas.GraficoProposicoesAberto.Senado);
            Assert.AreEqual(0, janelas.GraficoProposicoesAberto.Consultar(null, null, somentePl: false).Total);
            Assert.AreEqual(0, legislativo.ConsultasSenado);
            janela.UpdateLayout();
            var botoesContagem = DescendentesVisuais(pessoas).OfType<Button>().ToDictionary(botao => botao.Name);
            var primeira = botoesContagem["AbrirPrimeiraAssinatura"];
            var outras = botoesContagem["AbrirOutrasAssinaturas"];
            var assinadas = botoesContagem["AbrirAssinadas"];
            Assert.AreEqual("1", primeira.Content);
            Assert.AreEqual("0", outras.Content);
            primeira.Command.Execute(primeira.CommandParameter);
            Assert.AreSame(pessoas.Items[0], pessoas.SelectedItem);
            Assert.AreEqual("PLs em primeira assinatura", vm.ProposicoesDeputados.TituloMaterias);
            Assert.HasCount(1, materias.Items);
            Assert.AreEqual(1, ((ProposicaoAssinada)materias.Items[0]).Ordem);
            outras.Command.Execute(outras.CommandParameter);
            Assert.AreEqual("PLs em outras assinaturas", vm.ProposicoesDeputados.TituloMaterias);
            Assert.IsEmpty(materias.Items);
            assinadas.Command.Execute(assinadas.CommandParameter);
            Assert.HasCount(2, materias.Items);
            Assert.AreEqual(2, vm.ProposicoesDeputados.Selecionado?.Assinadas);
            vm.ProposicoesDeputados.SomentePl = true;
            Assert.HasCount(1, materias.Items);
            Assert.AreEqual(1, vm.ProposicoesDeputados.Selecionado?.Assinadas);
            vm.ProposicoesDeputados.AbrirFichaCommand.Execute(materias.Items[0]);
            Assert.AreEqual("www.camara.leg.br", ficha?.Host);

            AguardarSenadoNaInterface(() =>
            {
                abas.SelectedIndex = 1;
                return vm.ProposicoesSenadores!.ConsultaAtual;
            });
            janela.UpdateLayout();
            Assert.AreEqual(Visibility.Visible, propsSenado.Visibility);
            Assert.AreEqual(Visibility.Collapsed, gastosSenado.Visibility);
            var senadores = (DataGrid)propsSenado.FindName("Parlamentares");
            var carregarTodos = (Button)propsSenado.FindName("CarregarTodosSenadores");
            Assert.IsTrue(carregarTodos.IsEnabled);
            Assert.AreSame(vm.ProposicoesSenadores!.CarregarTodosSenadoresCommand, carregarTodos.Command);
            Assert.HasCount(2, senadores.Items);
            Assert.IsTrue(senadores.Items.Cast<ParlamentarProposicoes>().All(item => item.Assinadas is null));
            Assert.AreEqual(0, legislativo.ConsultasSenado);
            var painelSenado = vm.ProposicoesSenadores!;
            AguardarSenadoNaInterface(() =>
            {
                painelSenado.SomentePl = true;
                senadores.SelectedIndex = 0;
                return painelSenado.ConsultaAtual;
            });
            Assert.AreEqual(1, legislativo.ConsultasSenado);
            Assert.AreEqual(1, painelSenado.Selecionado?.Assinadas);
            Assert.HasCount(1, ((DataGrid)propsSenado.FindName("Materias")).Items);
            Assert.AreEqual("Família e Sucessões", painelSenado.Materias.Single().TemasExibidos);
            Assert.AreEqual("Primeira assinatura", painelSenado.Materias.Single().Papel);
            Assert.HasCount(1, legislativo.DetalhesConsultados);
            Assert.IsTrue(legislativo.LerProposicoesSenado(ano).Values.Single().Dados.Single(item => item.Proposicao.Tipo == "PL").DetalheConsultado);
            Assert.IsFalse(legislativo.LerProposicoesSenado(ano).Values.Single().Dados.Single(item => item.Proposicao.Tipo == "PEC").DetalheConsultado);

            seletor.SelectedIndex = 0;
            Assert.AreEqual(Visibility.Visible, gastosSenado.Visibility);
            Assert.AreEqual(Visibility.Collapsed, propsSenado.Visibility);
            seletor.SelectedIndex = 1;
            Assert.AreEqual(1, legislativo.ConsultasSenado);
            AguardarSenadoNaInterface(() =>
            {
                painelSenado.SomentePl = false;
                return painelSenado.ConsultaAtual;
            });
            Assert.HasCount(2, painelSenado.Materias);
            Assert.AreEqual("—", painelSenado.Materias.Single(item => item.Proposicao.Tipo == "PEC").TemasExibidos);
            Assert.Contains("Detalhes indisponíveis", painelSenado.Mensagem);
            Assert.IsTrue(painelSenado.CarregarTemasCommand.CanExecute(null));
            AguardarSenadoNaInterface(() =>
            {
                painelSenado.CarregarTemasCommand.Execute(null);
                return painelSenado.ConsultaAtual;
            });
            Assert.AreEqual("Sem classificação publicada", painelSenado.Materias.Single(item => item.Proposicao.Tipo == "PEC").TemasExibidos);
            Assert.AreEqual("PL,PEC,PEC", string.Join(',', legislativo.DetalhesConsultados));
            Assert.IsFalse(painelSenado.CarregarTemasCommand.CanExecute(null));
            AguardarSenadoNaInterface(() =>
            {
                vm.AnoBase = ano + 1;
                return vm.CurrentYearLoad;
            });
            Assert.IsEmpty(painelSenado.Parlamentares);
            Assert.IsEmpty(painelSenado.Materias);
            Assert.Contains("indisponíveis", painelSenado.Mensagem);
        }
        finally
        {
            janela.Close();
        }
    });

    [TestMethod]
    public void ColunasDePlDoSenadoAtualizamRecorteEIdentificamOrdemIndisponivel() => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var fonte = new ProposicoesDeTeste(ano);
        var lista = fonte.ConsultarProposicoesAsync(43, ano, CancellationToken.None).GetAwaiter().GetResult();
        var semOrdem = lista[0] with
        {
            Proposicao = lista[0].Proposicao with { Id = 9 },
            DetalheConsultado = true
        };
        fonte.SalvarProposicoesSenado(ano, 43, new(DateTimeOffset.UtcNow, [.. lista, semOrdem]), CancellationToken.None);
        using var vm = new ProposicoesViewModel(fonte, null, fonte, ano, _ => { });
        AguardarSenadoNaInterface(() =>
        {
            vm.AlterarContexto(ano, ativo: true);
            vm.DefinirCadastro([new(43, "Bia", "ABC", "SC")]);
            return vm.ConsultaAtual;
        });

        var linha = vm.Parlamentares.Single();
        Assert.AreEqual(3, linha.Assinadas);
        Assert.AreEqual("—", linha.OutrasExibidas);
        Assert.AreEqual(2, linha.PlsSemOrdem);
        AguardarSenadoNaInterface(() =>
        {
            vm.MostrarOutrasAssinaturasCommand.Execute(linha);
            return vm.ConsultaAtual;
        });

        Assert.AreEqual("1*", linha.OutrasExibidas);
        Assert.AreEqual("0*", linha.PrimeiraExibida);
        Assert.AreEqual(1, linha.PlsSemOrdem);
        Assert.AreEqual(5, vm.Materias.Single().Proposicao.Id);
        Assert.AreEqual(2, vm.Materias.Single().Ordem);
        Assert.Contains("1 PL sem ordem disponível", vm.ResumoMaterias);
        Assert.AreEqual("PL", string.Join(',', fonte.DetalhesConsultados));
    });

    [TestMethod]
    public void CargaDoSenadoCompletaCadastroRetomaLimiteEReusaDetalheEntreAutores() => ExecutarEmSta(() =>
    {
        const int ano = 2026;
        var fonte = new ProposicoesDeTeste(ano) { FalhaInicialPec = HttpStatusCode.TooManyRequests };
        using var vm = new ProposicoesViewModel(fonte, null, fonte, ano, _ => { });
        AguardarSenadoNaInterface(() =>
        {
            vm.AlterarContexto(ano, ativo: true);
            vm.DefinirCadastro([new(42, "Ana", "ABC", "PE"), new(43, "Bia", "ABC", "SC")]);
            vm.SomentePl = true;
            vm.Busca = "Ana";
            return vm.ConsultaAtual;
        });

        Assert.HasCount(1, vm.Parlamentares);
        Assert.IsNull(vm.Selecionado);
        Assert.IsTrue(vm.CarregarTodosSenadoresCommand.CanExecute(null));
        AguardarSenadoNaInterface(() =>
        {
            vm.CarregarTodosSenadoresCommand.Execute(null);
            return vm.ConsultaAtual;
        });

        Assert.Contains("O Senado limitou as consultas", vm.Mensagem);
        var primeiraCarga = fonte.LerProposicoesSenado(ano);
        Assert.HasCount(2, primeiraCarga);
        Assert.IsTrue(primeiraCarga[42].Dados[0].DetalheConsultado);
        Assert.IsFalse(primeiraCarga[42].Dados[1].DetalheConsultado);

        AguardarSenadoNaInterface(() =>
        {
            vm.CarregarTodosSenadoresCommand.Execute(null);
            return vm.ConsultaAtual;
        });

        var dados = fonte.LerProposicoesSenado(ano);
        Assert.AreEqual(2, fonte.ConsultasSenado);
        Assert.AreEqual("PL,PEC,PEC,PL", string.Join(',', fonte.DetalhesConsultados));
        Assert.IsTrue(dados.Values.SelectMany(item => item.Dados).All(item => item.DetalheConsultado));
        Assert.AreEqual(1, dados[42].Dados.Single(item => item.Proposicao.Tipo == "PEC").Ordem);
        Assert.AreEqual(2, dados[43].Dados.Single(item => item.Proposicao.Tipo == "PEC").Ordem);
        Assert.Contains("Carga concluída para 2 senadores", vm.Mensagem);
    });

    private sealed class ProposicoesDeTeste(int ano) : IProposicoesCache, IProposicoesSenadoApi
    {
        private static readonly Uri FichaCamara = new("https://www.camara.leg.br/proposicoesWeb/fichadetramitacao?idProposicao=5");
        private readonly ProposicaoLegislativa _pl = new(5, $"PL 1/{ano}", "PL", "Ementa publicada", new DateOnly(ano, 2, 1),
            "Em tramitação", "Saúde", FichaCamara);
        private readonly Dictionary<int, ProposicoesImportadas<ProposicaoAssinada[]>> _salvas = [];

        public int ConsultasSenado { get; private set; }
        public List<string> DetalhesConsultados { get; } = [];
        public HttpStatusCode FalhaInicialPec { get; init; } = HttpStatusCode.NotFound;
        public ProposicoesImportadas<ProposicoesCamara>? LerProposicoesCamara(int ano) =>
            new(DateTimeOffset.UtcNow, new([_pl, _pl with { Id = 6, Tipo = "PEC" }], [new(42, 5, 1), new(42, 6, 2)], 0));

        public IReadOnlyDictionary<int, ProposicoesImportadas<ProposicaoAssinada[]>> LerProposicoesSenado(int ano) =>
            new Dictionary<int, ProposicoesImportadas<ProposicaoAssinada[]>>(_salvas);

        public void SalvarProposicoesCamara(int ano, ProposicoesImportadas<ProposicoesCamara> importacao, CancellationToken cancellationToken)
        {
        }

        public void SalvarProposicoesSenado(int ano, int senador, ProposicoesImportadas<ProposicaoAssinada[]> importacao,
            CancellationToken cancellationToken)
        {
            _salvas[senador] = importacao;
        }

        public Task<ProposicaoAssinada[]> ConsultarProposicoesAsync(int senador, int ano, CancellationToken cancellationToken)
        {
            ConsultasSenado++;
            return Task.FromResult(new[]
            {
                new ProposicaoAssinada(_pl with { Temas = string.Empty }, null),
                new ProposicaoAssinada(_pl with { Id = 6, Tipo = "PEC", Temas = string.Empty }, null)
            });
        }

        public Task<DetalheProposicaoSenado> DetalharProposicaoAsync(int processoId, CancellationToken cancellationToken)
        {
            var tipo = processoId == 5 ? "PL" : "PEC";
            var primeiraTentativaPec = tipo == "PEC" && !DetalhesConsultados.Contains("PEC");
            DetalhesConsultados.Add(tipo);
            if (primeiraTentativaPec)
            {
                return Task.FromException<DetalheProposicaoSenado>(new HttpRequestException("Falha no detalhe", null, FalhaInicialPec));
            }

            var temas = tipo == "PL" ? "Família e Sucessões" : string.Empty;
            return Task.FromResult(new DetalheProposicaoSenado(temas, null, new Dictionary<int, int?> { [42] = 1, [43] = 2 }, false));
        }
    }
}
