using System.ComponentModel;
using System.IO;
using System.Text.Json;

using FPCGovInfo.Api;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed partial class MainWindowViewModel
{
    private int _modoPrincipal;
    private int _abaPrincipal;

    public ProposicoesViewModel? ProposicoesDeputados { get; private set; }
    public ProposicoesViewModel? ProposicoesSenadores { get; private set; }
    public AsyncRelayCommand? GraficosProposicoesDeputadosCommand { get; private set; }
    public AsyncRelayCommand? GraficosProposicoesSenadoresCommand { get; private set; }
    public bool MostraProposicoes => ModoPrincipal == 1;
    public bool MostraGastos => !MostraProposicoes;

    public int ModoPrincipal
    {
        get => _modoPrincipal;
        set
        {
            if (value is 0 or 1 && SetProperty(ref _modoPrincipal, value))
            {
                OnPropertyChanged(nameof(MostraGastos));
                OnPropertyChanged(nameof(MostraProposicoes));
                AtualizarContextoLegislativo();
            }
        }
    }

    public int AbaPrincipal
    {
        get => _abaPrincipal;
        set
        {
            if (SetProperty(ref _abaPrincipal, value))
            {
                AtualizarContextoLegislativo();
            }
        }
    }

    internal void ConfigurarProposicoes(IProposicoesCache cache, IProposicoesSenadoApi senado, Action<Uri> abrirFicha)
    {
        ProposicoesDeputados = new ProposicoesViewModel(cache, _apiClient, null, _anoCivil, abrirFicha);
        ProposicoesSenadores = new ProposicoesViewModel(cache, null, senado, _anoCivil, abrirFicha);
        if (cache is IAtuacaoCache atuacaoCache)
        {
            if (_apiClient is IAtuacaoCamaraApi camaraAtuacao)
            {
                ProposicoesDeputados.ConfigurarAtuacao(new(false, _anoCivil, atuacaoCache,
                    new(camaraAtuacao, cache, false), abrirFicha, ProposicoesDeputados.PrepararAssinaturasParaAtuacaoAsync));
            }

            if (senado is IAtuacaoApi senadoAtuacao)
            {
                ProposicoesSenadores.ConfigurarAtuacao(new(true, _anoCivil, atuacaoCache,
                    new(senadoAtuacao, cache, true), abrirFicha, ProposicoesSenadores.PrepararAssinaturasParaAtuacaoAsync));
            }
        }

        GraficosProposicoesDeputadosCommand = CriarComandoDeGraficos(ProposicoesDeputados);
        GraficosProposicoesSenadoresCommand = CriarComandoDeGraficos(ProposicoesSenadores);
        if (Senado is not null)
        {
            Senado.PropertyChanged += LeituraDoCadastroSenado;
        }

        AtualizarContextoLegislativo();
        AtualizarDeputadosLegislativos();
    }

    private AsyncRelayCommand CriarComandoDeGraficos(ProposicoesViewModel painel) => new(async token =>
    {
        try
        {
            var analise = await painel.CriarAnaliseAsync(token);
            if (!_disposed && !token.IsCancellationRequested)
            {
                _windows.ShowPropositionCharts(analise, painel.SomentePl);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // A janela principal foi encerrada durante a leitura.
        }
        catch (Exception erro) when (erro is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
        {
            _notifications.ShowWarning("Falha ao abrir os gráficos de proposições", erro.Message);
        }
    });

    private void AtualizarContextoLegislativo()
    {
        ProposicoesDeputados?.AlterarContexto(AnoBase, MostraProposicoes && AbaPrincipal == 0);
        ProposicoesSenadores?.AlterarContexto(AnoBase, MostraProposicoes && AbaPrincipal == 1);
        AtualizarSenadoresLegislativos();
    }

    private void AtualizarDeputadosLegislativos() => ProposicoesDeputados?.DefinirCadastro(AnoBase <= _anoCivil
        ? _allDeputados.Select(item => new ParlamentarProposicoes(item.Id, item.Nome, item.SiglaPartido, item.SiglaUF)).ToArray()
        : []);

    private void AtualizarSenadoresLegislativos() => ProposicoesSenadores?.DefinirCadastro(
        Senado is { } senado && senado.AnoCadastro == AnoBase
            ? senado.CadastroOficial.Select(item => new ParlamentarProposicoes(item.Codigo, item.Nome, item.Partido, item.Uf)).ToArray()
            : []);

    private void LeituraDoCadastroSenado(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(SenadoresViewModel.CadastroOficial))
        {
            AtualizarSenadoresLegislativos();
        }
    }

    private void EncerrarProposicoes()
    {
        if (Senado is not null)
        {
            Senado.PropertyChanged -= LeituraDoCadastroSenado;
        }

        ProposicoesDeputados?.Dispose();
        ProposicoesSenadores?.Dispose();
        GraficosProposicoesDeputadosCommand?.Dispose();
        GraficosProposicoesSenadoresCommand?.Dispose();
    }
}
