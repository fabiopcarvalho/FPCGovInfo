using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

public sealed class ComprovanteViewModel : ObservableObject
{
    private string _mensagemCopia = string.Empty;

    public ComprovanteViewModel(Uri endereco, Func<string, bool> copiar, string? falhaConsulta = null)
    {
        ArgumentNullException.ThrowIfNull(endereco);
        ArgumentNullException.ThrowIfNull(copiar);
        Documento = falhaConsulta is null ? endereco : null;
        FalhaConsulta = falhaConsulta;
        Url = endereco.AbsoluteUri;
        CopiarUrlCommand = new RelayCommand(() => MensagemCopia = copiar(Url)
            ? "URL copiada."
            : "A área de transferência está ocupada. Selecione a URL e pressione Ctrl+C.");
    }

    public Uri? Documento { get; }
    public string? FalhaConsulta { get; }

    public string Url { get; }
    public string RotuloUrl => Documento is null ? "URL da consulta oficial" : "URL do comprovante";

    public RelayCommand CopiarUrlCommand { get; }

    public string MensagemCopia
    {
        get => _mensagemCopia;
        private set => SetProperty(ref _mensagemCopia, value);
    }

    public static RelayCommand<string> CriarComandoAbrir(Action<Uri>? abrir) =>
        new(endereco =>
        {
            if (abrir is not null && ComprovanteCamara.ValidarUrl(endereco) is { } uri)
            {
                abrir(uri);
            }
        }, endereco => abrir is not null && ComprovanteCamara.ValidarUrl(endereco) is not null);
}
