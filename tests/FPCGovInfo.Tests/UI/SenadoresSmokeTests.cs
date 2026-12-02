using System.Net.Http;
using System.Windows.Controls;
using System.Windows.Threading;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Presentation;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Tests.UI;

public sealed partial class MainWindowSmokeTests
{
    [TestMethod]
    public void AbaSenadoresFiltraPorUfCarregaAnoExibeFaturaEAbreComprovante() => ExecutarEmSta(() =>
    {
        var ano = DateTime.Today.Year;
        var camara = new EmptyApiClient();
        var fonte = new SenadoDeTeste(ano);
        Uri? enderecoAberto = null;
        string? falha = null;
        AnaliseDespesasSenado? graficos = null;
        using var senado = new SenadoresViewModel(fonte, fonte, (endereco, erro) => (enderecoAberto, falha) = (endereco, erro),
            (analise, _) => graficos = analise);
        using var vm = new MainWindowViewModel(camara, new EmptyCache(), new DeputadoExpenseLoader(camara),
            new SilentNotifications(), new SilentWindows(), new ImportadorDeTeste(ano), senado);
        var janela = new MainWindow(vm) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0, Width = 960 };
        janela.Show();
        try
        {
            AguardarSenadoNaInterface(() => Task.WhenAll(vm.InitializeAsync(), senado.InitializeAsync(ano)));
            var abas = (TabControl)janela.FindName("AbasPrincipais");
            abas.SelectedIndex = 1;
            janela.UpdateLayout();

            var aba = (SenadoresView)janela.FindName("AbaSenadores");
            var tabela = (DataGrid)aba.FindName("TabelaSenadores");
            var despesas = (DataGrid)aba.FindName("TabelaDespesasSenado");
            var filtro = (ComboBox)aba.FindName("FiltroUfSenado");
            var carregar = (Button)aba.FindName("CarregarGastosSenado");
            var status = (TextBlock)aba.FindName("StatusCadastroSenado");
            var total = (TextBlock)janela.FindName("TotalCeapAnoBase");
            var abrirGraficos = (Button)janela.FindName("AbrirGraficosSenadores");
            var filtroSenadoresNegativos = (CheckBox)aba.FindName("FiltroDespesasNegativasSenado");
            var filtroLancamentosNegativos = (CheckBox)aba.FindName("FiltroLancamentosNegativosSenado");
            Assert.IsTrue(aba.IsVisible);
            Assert.HasCount(2, tabela.Items);
            Assert.AreEqual("Sem importação", total.Text);
            Assert.IsFalse(abrirGraficos.IsEnabled);
            Assert.IsNull(((SenadorDaLista)tabela.Items[0]).MediaMensal);

            filtro.SetCurrentValue(ComboBox.SelectedItemProperty, "PE");
            Assert.HasCount(1, tabela.Items);
            tabela.SelectedIndex = 0;
            Assert.IsEmpty(despesas.Items);
            Assert.IsTrue(carregar.IsEnabled);
            Assert.AreSame(senado.CarregarGastosCommand, carregar.Command);
            AguardarSenadoNaInterface(senado.CarregarGastosCommand.ExecuteAsync);

            Assert.AreEqual(ano, fonte.AnoSolicitado);
            Assert.AreEqual("Ana", senado.Selecionado?.Nome);
            Assert.HasCount(4, despesas.Items);
            Assert.Contains("150,00", total.Text);
            Assert.IsTrue(abrirGraficos.IsEnabled);
            Assert.AreSame(senado.AbrirGraficosCommand, abrirGraficos.Command);
            abrirGraficos.Command.Execute(null);
            Assert.IsNotNull(graficos);
            Assert.AreEqual(ano, graficos.Ano);
            Assert.Contains("1/2", graficos.Cobertura);
            Assert.Contains("R$ 50,00", graficos.Cobertura);
            var resumo = (SenadorDaLista)tabela.Items[0];
            Assert.AreEqual(47_470.60m, resumo.CotaBaseMensal);
            Assert.AreEqual(50m, resumo.MediaMensal);
            Assert.AreEqual(-30m, resumo.TotalNegativo);
            var gasto = (DespesaSenado)despesas.Items[0];
            senado.AbrirComprovanteCommand.Execute(gasto);
            Assert.AreEqual("/transparencia/sen/download/ceaps/documento/1", enderecoAberto?.AbsolutePath);
            Assert.IsNull(falha);
            fonte.TemComprovante = false;
            senado.AbrirComprovanteCommand.Execute(gasto);
            Assert.AreEqual("/transparencia/sen/42/ceaps/2/detalhe/", enderecoAberto?.AbsolutePath);
            Assert.IsNotNull(falha);
            Assert.Contains("confirmar o comprovante", falha);

            fonte.FalhaAoConsultarComprovante = true;
            senado.AbrirComprovanteCommand.Execute(gasto);
            Assert.AreEqual($"https://www6g.senado.leg.br/transparencia/sen/42/?ano={ano}", enderecoAberto?.AbsoluteUri);
            Assert.IsNotNull(falha);
            Assert.Contains("Falha na consulta", falha);

            filtroLancamentosNegativos.SetCurrentValue(CheckBox.IsCheckedProperty, true);
            Assert.HasCount(2, despesas.Items);
            Assert.AreEqual(-30m, senado.TotalSelecionado);
            Assert.AreEqual(50m, senado.Selecionado?.MediaMensal);
            Assert.Contains("150,00", total.Text);
            var colunaReembolso = (DataGridTextColumn)despesas.Columns.Single(coluna => Equals(coluna.Header, "Reembolso"));
            var negativo = (DespesaSenado)despesas.Items[0];
            despesas.ScrollIntoView(negativo, colunaReembolso);
            janela.UpdateLayout();
            var texto = (TextBlock?)colunaReembolso.GetCellContent(negativo);
            Assert.IsNotNull(texto);
            Assert.IsInstanceOfType<ToolTip>(texto.ToolTip);
            Assert.AreSame(aba.FindResource("WarningBrush"), texto.Foreground);
            filtroLancamentosNegativos.SetCurrentValue(CheckBox.IsCheckedProperty, false);
            Assert.HasCount(4, despesas.Items);

            filtro.SetCurrentValue(ComboBox.SelectedItemProperty, "Todas");
            filtroSenadoresNegativos.SetCurrentValue(CheckBox.IsCheckedProperty, true);
            Assert.HasCount(1, tabela.Items);
            Assert.AreEqual("Ana", ((SenadorDaLista)tabela.Items[0]).Nome);
            filtro.SetCurrentValue(ComboBox.SelectedItemProperty, "SC");
            Assert.IsEmpty(tabela.Items);
            filtro.SetCurrentValue(ComboBox.SelectedItemProperty, "PE");
            filtroSenadoresNegativos.SetCurrentValue(CheckBox.IsCheckedProperty, false);

            AguardarSenadoNaInterface(() =>
            {
                vm.AnoBase = ano + 1;
                return vm.CurrentYearLoad;
            });
            Assert.IsEmpty(despesas.Items);
            Assert.IsEmpty(tabela.Items);
            Assert.AreEqual($"Lista indisponível para {ano + 1}.", status.Text);
            Assert.AreEqual("Sem importação", total.Text);
            Assert.AreEqual("PE", filtro.SelectedItem);
            Assert.IsFalse(abrirGraficos.IsEnabled);
            Assert.Contains($"{ano + 1}", senado.StatusGraficos);

            AguardarSenadoNaInterface(() =>
            {
                vm.AnoBase = ano;
                return vm.CurrentYearLoad;
            });
            Assert.HasCount(1, tabela.Items);
            Assert.AreEqual("Ana", ((SenadorDaLista)tabela.Items[0]).Nome);
            Assert.AreEqual(string.Empty, status.Text);
            Assert.Contains("150,00", total.Text);
            Assert.IsTrue(abrirGraficos.IsEnabled);
        }
        finally
        {
            janela.Close();
        }
    });

    private static void AguardarSenadoNaInterface(Func<Task> executar)
    {
        var frame = new DispatcherFrame();
        var tarefa = Dispatcher.CurrentDispatcher.InvokeAsync(executar).Task.Unwrap().WaitAsync(TimeSpan.FromSeconds(10));
        _ = tarefa.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
        Dispatcher.PushFrame(frame);
        tarefa.GetAwaiter().GetResult();
    }

    private sealed class SenadoDeTeste(int anoDisponivel) : ISenadoApiClient, ISenadoCache
    {
        private readonly Dictionary<int, IReadOnlyList<Senador>> _cadastros = [];
        private readonly Dictionary<int, IReadOnlyList<DespesaSenado>> _despesas = [];

        public int AnoSolicitado { get; private set; }
        public bool TemComprovante { get; set; } = true;
        public bool FalhaAoConsultarComprovante { get; set; }

        public Task<IReadOnlyList<Senador>> GetSenadoresAsync(int ano, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Senador>>(ano == anoDisponivel ? [
                new(42, "Ana", "ABC", "PE", string.Empty, string.Empty),
                new(43, "Bia", "ABC", "SC", string.Empty, string.Empty)
            ] : []);

        public Task<IReadOnlyList<DespesaSenado>> GetDespesasAsync(int ano, CancellationToken cancellationToken)
        {
            AnoSolicitado = ano;
            return Task.FromResult<IReadOnlyList<DespesaSenado>>([
                new(1, 42, ano, 2, "Aquisição de material de consumo", null, "Fornecedor", string.Empty, "12", string.Empty, 100m),
                new(2, 44, ano, 2, "Material", null, "Fornecedor", string.Empty, "13", string.Empty, 50m),
                new(3, 42, ano, 2, "Material", null, "Fornecedor", string.Empty, "14", string.Empty, 30m),
                new(4, 42, ano, 4, "Material", null, "Fornecedor", string.Empty, "15", string.Empty, -10m),
                new(5, 42, ano, 4, "Material", null, "Fornecedor", string.Empty, "16", string.Empty, -20m)
            ]);
        }

        public Task<Uri?> LocalizarComprovanteAsync(DespesaSenado despesa, CancellationToken cancellationToken) =>
            FalhaAoConsultarComprovante ? Task.FromException<Uri?>(new HttpRequestException("HTTP 500"))
                : Task.FromResult(TemComprovante ? new Uri("https://www6g.senado.leg.br/transparencia/sen/download/ceaps/documento/1") : null);

        public RecorteSenado LerSenado(int ano) => _despesas.TryGetValue(ano, out var despesas)
            ? new RecorteSenado(_cadastros.GetValueOrDefault(ano) ?? [], despesas, DateTimeOffset.UtcNow)
            : new RecorteSenado(_cadastros.GetValueOrDefault(ano) ?? [], [], null);

        public void SalvarSenadores(int ano, IReadOnlyList<Senador> senadores, CancellationToken cancellationToken) => _cadastros[ano] = senadores;

        public void SalvarDespesasSenado(int ano, IReadOnlyList<DespesaSenado> despesas, CancellationToken cancellationToken) => _despesas[ano] = despesas;
    }
}
