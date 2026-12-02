using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed class AjudaViewModel : ObservableObject
{
    private AjudaTopico _topicoSelecionado;

    public AjudaViewModel(int anoCeap, Action<Uri> abrirFonte)
    {
        ArgumentNullException.ThrowIfNull(abrirFonte);
        Topicos = AjudaConteudo.CriarTopicos(anoCeap);
        _topicoSelecionado = Topicos[0];
        AbrirFonteCommand = new RelayCommand<AjudaFonte>(fonte => abrirFonte(fonte.Endereco));
    }

    public IReadOnlyList<AjudaTopico> Topicos { get; }

    public AjudaTopico TopicoSelecionado
    {
        get => _topicoSelecionado;
        set => SetProperty(ref _topicoSelecionado, value);
    }

    public IReadOnlyList<CotaCeapUf> Cotas { get; } = CotaBaseCeap.Valores;

    public RelayCommand<AjudaFonte> AbrirFonteCommand { get; }
}

public sealed record AjudaTopico(
    string Nome, string Titulo, IReadOnlyList<AjudaSecao> Secoes, IReadOnlyList<AjudaFonte> Fontes, bool ExibeTabelaCotas = false)
{
    public string SecaoMenu => Caminhos.Count == 0 ? "Uso do aplicativo" : "Processo legislativo";

    public IReadOnlyList<AjudaCaminho> Caminhos { get; init; } = [];
}

public sealed record AjudaSecao(string Titulo, string Texto);

public sealed record AjudaFonte(string Nome, Uri Endereco);

public sealed record AjudaCaminho(string Titulo, AjudaEtapa Inicio, IReadOnlyList<AjudaEtapa> Opcoes, AjudaEtapa Fim);

public sealed record AjudaEtapa(string Titulo, string Texto);
