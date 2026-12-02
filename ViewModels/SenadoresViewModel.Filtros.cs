using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed partial class SenadoresViewModel
{
    private const string TodasUfs = "Todas";
    private Senador[] _cadastro = [];
    internal IReadOnlyList<Senador> CadastroOficial => _cadastro;
    internal int AnoCadastro => _ano;
    private SenadorDaLista[] _linhas = [];
    private IReadOnlyList<string> _ufs = [TodasUfs];
    private SenadorDaLista? _selecionado;
    private string _busca = string.Empty;
    private string _uf = TodasUfs;
    private bool _somenteDespesasNegativas;
    private bool _somenteLancamentosNegativos;

    public IReadOnlyList<SenadorDaLista> Senadores { get; private set; } = [];
    public IReadOnlyList<string> Ufs => _ufs;
    public int QuantidadeSenadores => Senadores.Count;

    public SenadorDaLista? Selecionado
    {
        get => _selecionado;
        set
        {
            if (SetProperty(ref _selecionado, value))
            {
                MensagemComprovante = string.Empty;
                NotificarDespesas();
            }
        }
    }

    public string Busca
    {
        get => _busca;
        set
        {
            if (SetProperty(ref _busca, value ?? string.Empty))
            {
                AplicarFiltro();
            }
        }
    }

    public string Uf
    {
        get => _uf;
        set
        {
            if (Ufs.Contains(value) && SetProperty(ref _uf, value))
            {
                AplicarFiltro();
            }
        }
    }

    public bool SomenteDespesasNegativas
    {
        get => _somenteDespesasNegativas;
        set
        {
            if (SetProperty(ref _somenteDespesasNegativas, value))
            {
                AplicarFiltro();
            }
        }
    }

    public bool SomenteLancamentosNegativos
    {
        get => _somenteLancamentosNegativos;
        set
        {
            if (SetProperty(ref _somenteLancamentosNegativos, value))
            {
                NotificarDespesas();
            }
        }
    }

    private void AtualizarCadastro(IReadOnlyList<Senador> senadores)
    {
        _cadastro = senadores.OrderBy(senador => senador.Nome, StringComparer.Create(Brasil, ignoreCase: true)).ToArray();
        var ufs = _cadastro.Select(senador => senador.Uf).Where(uf => uf.Length != 0).Distinct().Order().Prepend(TodasUfs).ToArray();
        if (_cadastro.Length != 0 && !_ufs.SequenceEqual(ufs))
        {
            _ufs = ufs;
            if (!ufs.Contains(_uf))
            {
                _uf = TodasUfs;
            }

            OnPropertyChanged(nameof(Ufs));
            OnPropertyChanged(nameof(Uf));
        }

        AtualizarLinhas();
        OnPropertyChanged(nameof(StatusCadastro));
        OnPropertyChanged(nameof(CadastroOficial));
    }

    private void AtualizarLinhas()
    {
        _linhas = _cadastro.Select(senador => SenadorDaLista.Criar(senador, _despesasPorSenador[senador.Codigo])).ToArray();
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        var codigoSelecionado = Selecionado?.Codigo;
        var busca = Busca.Trim();
        Senadores = _linhas.Where(senador => (Uf == TodasUfs || senador.Uf == Uf) &&
            (!SomenteDespesasNegativas || senador.TotalNegativo < 0) &&
            (busca.Length == 0 || new[] { senador.Nome, senador.Partido, senador.Email, senador.Codigo.ToString(Brasil) }
                .Any(campo => Brasil.CompareInfo.IndexOf(campo, busca, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)))
            .ToArray();
        OnPropertyChanged(nameof(Senadores));
        OnPropertyChanged(nameof(QuantidadeSenadores));
        Selecionado = Senadores.FirstOrDefault(senador => senador.Codigo == codigoSelecionado);
    }

    private void NotificarDespesas()
    {
        IEnumerable<DespesaSenado> despesas = Selecionado is { } senador ? _despesasPorSenador[senador.Codigo] : [];
        Despesas = despesas.Where(despesa => !SomenteLancamentosNegativos || despesa.TemValorReembolsadoNegativo).ToArray();
        OnPropertyChanged(nameof(Despesas));
        OnPropertyChanged(nameof(QuantidadeDespesas));
        OnPropertyChanged(nameof(TotalSelecionado));
    }
}
