namespace FPCGovInfo.ViewModels;

public sealed class ParlamentarProposicoes(int id, string nome, string partido, string uf) : ObservableObject
{
    private int? _assinadas;

    public int Id { get; } = id;
    public string Nome { get; } = nome;
    public string Partido { get; } = partido;
    public string Uf { get; } = uf;

    public int? Assinadas
    {
        get => _assinadas;
        internal set => SetProperty(ref _assinadas, value);
    }
}
