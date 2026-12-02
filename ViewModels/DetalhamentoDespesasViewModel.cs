using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed class DetalhamentoDespesasViewModel : ObservableObject
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private const CompareOptions OpcoesBusca = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private readonly IReadOnlyList<LinhaDetalhamentoDespesas> _lancamentos;
    private readonly ColecaoLancamentos _visiveis = [];
    private string _busca = string.Empty;
    private int _mes;
    private CategoriaGraficoDespesas _categoria = CategoriaGraficoDespesas.Todas;
    private bool _somenteNegativos;
    private bool _consultandoComprovante;

    public DetalhamentoDespesasViewModel(DetalhamentoDespesas detalhes, Action<Uri>? abrirComprovante = null)
        : this(detalhes.Nome, detalhes.Recorte, detalhes.Lancamentos, false, abrirComprovante, null)
    {
    }

    public DetalhamentoDespesasViewModel(DetalhamentoDespesasSenado detalhes, Func<DespesaSenado, Task> abrirComprovante)
        : this(detalhes.Nome, detalhes.Recorte, detalhes.Lancamentos, true, null, abrirComprovante)
    {
    }

    private DetalhamentoDespesasViewModel(string nome, RecorteDetalhamentoDespesas recorte,
        IReadOnlyList<LinhaDetalhamentoDespesas> lancamentos, bool senado,
        Action<Uri>? abrirComprovante, Func<DespesaSenado, Task>? abrirComprovanteSenado)
    {
        Nome = nome;
        Senado = senado;
        var periodo = recorte.Mes == 0
            ? recorte.Ano.ToString(Brasil)
            : string.Create(Brasil, $"{Brasil.DateTimeFormat.GetMonthName(recorte.Mes)} de {recorte.Ano}");
        Escopo = $"{periodo} · {recorte.Categoria.Nome}";
        _lancamentos = lancamentos;
        Linhas = new ReadOnlyObservableCollection<LinhaDetalhamentoDespesas>(_visiveis);
        Meses = [new(0, "Todos no recorte"), .. _lancamentos.Select(item => item.Mes).Distinct().Order()
            .Select(mes => new OpcaoMes(mes, Brasil.TextInfo.ToTitleCase(Brasil.DateTimeFormat.GetMonthName(mes))))];
        Categorias = [CategoriaGraficoDespesas.Todas, .. _lancamentos.Select(item => item.Categoria).Distinct()
            .OrderBy(categoria => categoria.Nome, StringComparer.Create(Brasil, ignoreCase: true))];
        LimparFiltrosCommand = new RelayCommand(LimparFiltros);
        AbrirComprovanteCommand = ComprovanteViewModel.CriarComandoAbrir(abrirComprovante);
        AbrirComprovanteSenadoCommand = new RelayCommand<DespesaSenado>(async despesa =>
        {
            if (abrirComprovanteSenado is null || _consultandoComprovante)
            {
                return;
            }

            AlterarConsultaComprovante(true);
            try
            {
                await abrirComprovanteSenado(despesa);
            }
            finally
            {
                AlterarConsultaComprovante(false);
            }
        }, _ => abrirComprovanteSenado is not null && !_consultandoComprovante);
        Filtrar();
    }

    public string Nome { get; }
    public string Escopo { get; }
    public string Titulo => $"Despesas · {Nome}";
    public bool Senado { get; }
    public bool Camara => !Senado;
    public string RotuloParlamentar => Senado ? "Senador" : "Deputado";
    public string RotuloCodigo => Senado ? "Código do senador" : "ID do deputado";
    public string RotuloValor => Senado ? "Reembolso" : "Valor líquido";
    public string RotuloTotal => Senado ? "Total reembolsado exibido" : "Total líquido exibido";
    public string RotuloBusca => Senado ? "Buscar senador, fornecedor ou documento" : "Buscar deputado, fornecedor ou documento";
    public string ConsultaComprovante => _consultandoComprovante ? "Consultando comprovante no Senado…" : string.Empty;
    public IReadOnlyList<OpcaoMes> Meses { get; }
    public IReadOnlyList<CategoriaGraficoDespesas> Categorias { get; }
    public ReadOnlyObservableCollection<LinhaDetalhamentoDespesas> Linhas { get; }
    public int Quantidade => Linhas.Count;
    public decimal TotalLiquido { get; private set; }
    public RelayCommand LimparFiltrosCommand { get; }
    public RelayCommand<string> AbrirComprovanteCommand { get; }
    public RelayCommand<DespesaSenado> AbrirComprovanteSenadoCommand { get; }

    public string Busca { get => _busca; set => AtualizarFiltro(ref _busca, value ?? string.Empty); }
    public int Mes { get => _mes; set => AtualizarFiltro(ref _mes, value); }
    public CategoriaGraficoDespesas Categoria
    {
        get => _categoria;
        set => AtualizarFiltro(ref _categoria, value ?? CategoriaGraficoDespesas.Todas);
    }

    public bool SomenteNegativos { get => _somenteNegativos; set => AtualizarFiltro(ref _somenteNegativos, value); }

    private void AtualizarFiltro<T>(ref T campo, T valor, [System.Runtime.CompilerServices.CallerMemberName] string? propriedade = null)
    {
        if (SetProperty(ref campo, valor, propriedade))
        {
            Filtrar();
        }
    }

    private void Filtrar()
    {
        var termo = Busca.Trim();
        _visiveis.Substituir(_lancamentos.Where(item =>
            (Mes == 0 || item.Mes == Mes) &&
            Categoria.Aceita(item.Categoria.Rubrica!) &&
            (!SomenteNegativos || item.Negativo) &&
            (termo.Length == 0 || Encontra(item, termo))));
        TotalLiquido = Linhas.Sum(item => item.Valor);
        OnPropertyChanged(nameof(Quantidade));
        OnPropertyChanged(nameof(TotalLiquido));
    }

    private static bool Encontra(LinhaDetalhamentoDespesas item, string termo) =>
        Contem(item.NomeParlamentar, termo) ||
        Contem(item.ParlamentarId.ToString(Brasil), termo) ||
        Contem(item.Fornecedor, termo) ||
        Contem(item.IdentificacaoFornecedor, termo) ||
        Contem(item.Documento, termo) ||
        Contem(item.Categoria.Nome, termo) ||
        (item is LancamentoDetalhadoSenado senador && Contem(senador.Despesa.Detalhamento, termo));

    private void AlterarConsultaComprovante(bool consultando)
    {
        _consultandoComprovante = consultando;
        OnPropertyChanged(nameof(ConsultaComprovante));
        AbrirComprovanteSenadoCommand.NotifyCanExecuteChanged();
    }

    private static bool Contem(string? valor, string termo) =>
        valor is not null && Brasil.CompareInfo.IndexOf(valor, termo, OpcoesBusca) >= 0;

    private void LimparFiltros()
    {
        SetProperty(ref _busca, string.Empty, nameof(Busca));
        SetProperty(ref _mes, 0, nameof(Mes));
        SetProperty(ref _categoria, CategoriaGraficoDespesas.Todas, nameof(Categoria));
        SetProperty(ref _somenteNegativos, false, nameof(SomenteNegativos));
        Filtrar();
    }

    public sealed record OpcaoMes(int Valor, string Nome);

    private sealed class ColecaoLancamentos : ObservableCollection<LinhaDetalhamentoDespesas>
    {
        public void Substituir(IEnumerable<LinhaDetalhamentoDespesas> lancamentos)
        {
            CheckReentrancy();
            Items.Clear();
            foreach (var lancamento in lancamentos)
            {
                Items.Add(lancamento);
            }

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }
}
