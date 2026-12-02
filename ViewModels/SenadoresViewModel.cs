using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

using FPCGovInfo.Api;
using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class SenadoresViewModel : ObservableObject, IDisposable
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private readonly ISenadoApiClient _api;
    private readonly ISenadoCache _cache;
    private readonly Action<Uri, string?> _mostrarComprovante;
    private readonly ConsultaComprovanteSenado _comprovantes;
    private readonly Action<AnaliseDespesasSenado, ConsultaComprovanteSenado>? _mostrarGraficos;
    private readonly CancellationTokenSource _encerramento = new();
    private ILookup<int, DespesaSenado> _despesasPorSenador = Array.Empty<DespesaSenado>().ToLookup(despesa => despesa.CodigoSenador);
    private string _fonte = string.Empty;
    private string _mensagem = string.Empty;
    private string _mensagemComprovante = string.Empty;
    private DateTimeOffset? _importadoEm;
    private int _ano;
    private int _versaoLeitura;
    private bool _lendoAno;
    private bool _importando;
    private bool _resolvendoComprovante;
    private bool _disposed;

    public SenadoresViewModel(ISenadoApiClient api, ISenadoCache cache, Action<Uri, string?> mostrarComprovante,
        Action<AnaliseDespesasSenado, ConsultaComprovanteSenado>? mostrarGraficos = null)
    {
        _api = api;
        _cache = cache;
        _mostrarComprovante = mostrarComprovante;
        _comprovantes = new ConsultaComprovanteSenado(api);
        _mostrarGraficos = mostrarGraficos;
        AbrirGraficosCommand = new RelayCommand(AbrirGraficos, PodeAbrirGraficos);
        CarregarGastosCommand = new AsyncRelayCommand(ImportarAsync, () => _ano > 0 && !_lendoAno);
        CancelarCargaCommand = new RelayCommand(CarregarGastosCommand.Cancel, () => Importando);
        AbrirComprovanteCommand = new RelayCommand<DespesaSenado>(async despesa => await AbrirComprovanteAsync(despesa),
            _ => !_disposed && !_resolvendoComprovante);
    }

    public AsyncRelayCommand CarregarGastosCommand { get; }
    public RelayCommand CancelarCargaCommand { get; }
    public RelayCommand<DespesaSenado> AbrirComprovanteCommand { get; }
    public RelayCommand AbrirGraficosCommand { get; }

    public string StatusCadastro => _cadastro.Length != 0 ? string.Empty
        : _lendoAno || _ano == 0 ? "Carregando lista oficial do Senado…" : $"Lista indisponível para {_ano}.";

    public string StatusGraficos => (_lendoAno || _ano == 0, _cadastro.Length, _importadoEm) switch
    {
        (true, _, _) => "Carregando os dados do ano-base…",
        (_, 0, _) => $"Lista oficial indisponível para {_ano}.",
        (_, _, null) => $"Use Carregar gastos para importar a CEAPS de {_ano}.",
        _ => TemDespesasVinculadas ? "Analisar reembolsos da CEAPS no ano-base."
            : $"A CEAPS de {_ano} está sem lançamentos vinculados ao cadastro oficial."
    };

    private bool TemDespesasVinculadas => _cadastro.Any(senador => _despesasPorSenador.Contains(senador.Codigo));
    public IReadOnlyList<DespesaSenado> Despesas { get; private set; } = [];
    public int QuantidadeDespesas => Despesas.Count;
    public decimal TotalSelecionado => Despesas.Sum(despesa => despesa.ValorReembolsado);
    public string TotalAnoFormatado { get; private set; } = "Sem importação";

    public string Fonte
    {
        get => _fonte;
        private set => SetProperty(ref _fonte, value);
    }

    public string Mensagem
    {
        get => _mensagem;
        private set => SetProperty(ref _mensagem, value);
    }

    public string MensagemComprovante
    {
        get => _mensagemComprovante;
        private set => SetProperty(ref _mensagemComprovante, value);
    }

    public bool Importando
    {
        get => _importando;
        private set
        {
            if (SetProperty(ref _importando, value))
            {
                CancelarCargaCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public Task InitializeAsync(int ano) => CarregarAnoAsync(ano);

    public async Task CarregarAnoAsync(int ano)
    {
        if (_disposed)
        {
            return;
        }

        var versao = ++_versaoLeitura;
        var mudouAno = _ano != ano;
        _lendoAno = true;
        CarregarGastosCommand.NotifyCanExecuteChanged();
        if (mudouAno)
        {
            _ano = ano;
            Mensagem = string.Empty;
            MensagemComprovante = string.Empty;
            AtualizarCadastro([]);
            AplicarDespesas([], null);
        }

        OnPropertyChanged(nameof(StatusCadastro));
        NotificarGraficos();

        try
        {
            var recorte = await Task.Run(() => _cache.LerSenado(ano));
            if (!_disposed && versao == _versaoLeitura)
            {
                if (mudouAno || _cadastro.Length == 0)
                {
                    AtualizarCadastro(recorte.Senadores);
                }

                AplicarDespesas(recorte.Despesas, recorte.ImportadoEm);
            }

            if (mudouAno && !_disposed && versao == _versaoLeitura)
            {
                await AtualizarCadastroDoAnoAsync(ano, versao);
            }
        }
        catch (Exception erro) when (FalhaDeDados(erro))
        {
            if (!_disposed && versao == _versaoLeitura)
            {
                Mensagem = "Não foi possível ler o cache do Senado.";
            }
        }
        finally
        {
            if (!_disposed && versao == _versaoLeitura)
            {
                _lendoAno = false;
                CarregarGastosCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(StatusCadastro));
                NotificarGraficos();
            }
        }
    }

    private async Task AtualizarCadastroDoAnoAsync(int ano, int versao)
    {
        try
        {
            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(_encerramento.Token);
            prazo.CancelAfter(TimeSpan.FromSeconds(20));
            var token = prazo.Token;
            var senadores = await _api.GetSenadoresAsync(ano, token);
            if (senadores.Count == 0)
            {
                return;
            }

            await Task.Run(() => _cache.SalvarSenadores(ano, senadores, token), token);
            if (!_disposed && versao == _versaoLeitura)
            {
                AtualizarCadastro(senadores);
            }
        }
        catch (Exception erro) when (FalhaDeDados(erro))
        {
            if (!_disposed && versao == _versaoLeitura && _cadastro.Length != 0)
            {
                Mensagem = $"Falha ao atualizar a lista oficial. Exibindo a lista de {ano} salva no SQLite.";
            }
        }
    }

    private async Task ImportarAsync(CancellationToken token)
    {
        var ano = _ano;
        Importando = true;
        Mensagem = $"Carregando gastos do Senado de {ano}…";
        try
        {
            var despesas = await _api.GetDespesasAsync(ano, token);
            if (despesas.Count == 0)
            {
                Mensagem = $"A CEAPS de {ano} ainda não retornou lançamentos.";
                return;
            }

            await Task.Run(() => _cache.SalvarDespesasSenado(ano, despesas, token), token);
            if (!_disposed && _ano == ano)
            {
                Mensagem = string.Empty;
                await CarregarAnoAsync(ano);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            Mensagem = "Carga cancelada.";
        }
        catch (HttpRequestException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
        {
            Mensagem = $"As despesas do Senado de {ano} ainda não estão disponíveis na fonte oficial.";
        }
        catch (Exception erro) when (FalhaDeDados(erro))
        {
            Mensagem = $"Falha ao carregar a CEAPS de {ano}. Os dados anteriores continuam disponíveis.";
        }
        finally
        {
            Importando = false;
        }
    }

    private void AplicarDespesas(IReadOnlyList<DespesaSenado> despesas, DateTimeOffset? importadoEm)
    {
        _despesasPorSenador = despesas.ToLookup(despesa => despesa.CodigoSenador);
        _importadoEm = importadoEm;
        TotalAnoFormatado = importadoEm.HasValue ? despesas.Sum(despesa => despesa.ValorReembolsado).ToString("C2", Brasil) : "Sem importação";
        Fonte = importadoEm is { } data
            ? string.Create(Brasil, $"Fonte: API oficial da CEAPS · {_ano} · Importada em {data.ToLocalTime():dd/MM/yyyy HH:mm} · {despesas.Count:N0} registros")
            : $"CEAPS {_ano} ainda não importada.";
        OnPropertyChanged(nameof(TotalAnoFormatado));
        AtualizarLinhas();
        NotificarDespesas();
    }

    private bool PodeAbrirGraficos() => !_disposed && !_lendoAno && _mostrarGraficos is not null &&
        _importadoEm.HasValue && TemDespesasVinculadas;

    private void AbrirGraficos()
    {
        if (PodeAbrirGraficos())
        {
            var despesas = _despesasPorSenador.SelectMany(grupo => grupo).ToArray();
            _mostrarGraficos!(new AnaliseDespesasSenado(_ano, new RecorteSenado(_cadastro, despesas, _importadoEm)), _comprovantes);
        }
    }

    private void NotificarGraficos()
    {
        OnPropertyChanged(nameof(StatusGraficos));
        AbrirGraficosCommand.NotifyCanExecuteChanged();
    }

    private async Task AbrirComprovanteAsync(DespesaSenado despesa)
    {
        _resolvendoComprovante = true;
        AbrirComprovanteCommand.NotifyCanExecuteChanged();
        MensagemComprovante = "Consultando comprovante no Senado…";
        ResultadoComprovanteSenado resultado;
        try
        {
            resultado = await _comprovantes.ConsultarAsync(despesa, _encerramento.Token);
        }
        catch (OperationCanceledException) when (_disposed)
        {
            return;
        }
        finally
        {
            _resolvendoComprovante = false;
            AbrirComprovanteCommand.NotifyCanExecuteChanged();
        }

        if (_disposed || _ano != despesa.Ano || Selecionado?.Codigo != despesa.CodigoSenador)
        {
            if (!_disposed)
            {
                MensagemComprovante = string.Empty;
            }

            return;
        }

        MensagemComprovante = string.Empty;
        _mostrarComprovante(resultado.Endereco, resultado.Falha);
    }

    private static bool FalhaDeDados(Exception erro) => erro is IOException or InvalidDataException or HttpRequestException or JsonException
        or UnauthorizedAccessException or OperationCanceledException or OverflowException;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _encerramento.Cancel();
        _encerramento.Dispose();
        CarregarGastosCommand.Dispose();
    }
}
