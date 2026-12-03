using System.Globalization;

using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed class ParlamentarProposicoes(int id, string nome, string partido, string uf) : ObservableObject
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private Contagem _contagem;

    public int Id { get; } = id;
    public string Nome { get; } = nome;
    public string Partido { get; } = partido;
    public string Uf { get; } = uf;

    public int? Assinadas => _contagem.Assinadas;
    public int? PlsPrimeiraAssinatura => _contagem.Primeira;
    public int? PlsOutrasAssinaturas => _contagem.Outras;
    public int PlsSemOrdem => _contagem.SemOrdem;
    public string PrimeiraExibida => FormatarOrdem(PlsPrimeiraAssinatura);
    public string OutrasExibidas => FormatarOrdem(PlsOutrasAssinaturas);
    public string AvisoOrdemPl => PlsSemOrdem switch
    {
        1 => "1 PL sem ordem disponível",
        > 1 => string.Create(Brasil, $"{PlsSemOrdem:N0} PLs sem ordem disponível"),
        _ => string.Empty
    };

    internal void AtualizarContagens(IEnumerable<ProposicaoAssinada>? dados, bool somentePl)
    {
        var contagem = dados is null ? default : Contar(dados, somentePl);
        if (SetProperty(ref _contagem, contagem, nameof(Assinadas)))
        {
            OnPropertyChanged(nameof(PlsPrimeiraAssinatura));
            OnPropertyChanged(nameof(PlsOutrasAssinaturas));
            OnPropertyChanged(nameof(PlsSemOrdem));
            OnPropertyChanged(nameof(PrimeiraExibida));
            OnPropertyChanged(nameof(OutrasExibidas));
            OnPropertyChanged(nameof(AvisoOrdemPl));
        }
    }

    private string FormatarOrdem(int? quantidade) => quantidade is { } total
        ? total.ToString("N0", Brasil) + (PlsSemOrdem > 0 ? "*" : string.Empty)
        : "—";

    private static Contagem Contar(IEnumerable<ProposicaoAssinada> dados, bool somentePl)
    {
        var assinadas = 0;
        var primeira = 0;
        var outras = 0;
        var semOrdem = 0;
        foreach (var item in dados)
        {
            var pl = item.Proposicao.Tipo == "PL";
            if (pl || !somentePl)
            {
                assinadas++;
            }

            if (pl)
            {
                switch (item.Ordem)
                {
                    case 1:
                        primeira++;
                        break;
                    case > 1:
                        outras++;
                        break;
                    default:
                        semOrdem++;
                        break;
                }
            }
        }

        return primeira + outras == 0 && semOrdem > 0
            ? new Contagem(assinadas, null, null, semOrdem)
            : new Contagem(assinadas, primeira, outras, semOrdem);
    }

    private readonly record struct Contagem(int? Assinadas, int? Primeira, int? Outras, int SemOrdem);
}
