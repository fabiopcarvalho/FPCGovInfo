using FPCGovInfo.Models;

namespace FPCGovInfo.ViewModels;

public sealed partial class AtuacaoLegislativaViewModel
{
    private const string Ausencia = "Ausência";
    private const string AusenciaJustificada = "Ausência justificada";
    private const string AusenciaNaoJustificada = "Ausência não justificada";
    private const string PresenteSemVoto = "Presente sem voto";
    private const string NaoCompareceu = "Não compareceu";

    private static readonly RecorteLegislativo[] TodosOsRegistros = [new("Todos")];
    private static readonly RecorteLegislativo[] PapeisComissao =
        [new("Todos"), new("Titular", "Titular"), new("Suplente", "Suplente")];
    private static readonly RecorteLegislativo[] Frequencias =
    [
        new("Todos os dias"), new("Presenças", "Presença"), new("Faltas justificadas", AusenciaJustificada),
        new("Faltas sem justificativa", AusenciaNaoJustificada)
    ];
    private static readonly RecorteLegislativo[] ComparecimentoEmVotacoes =
        [new("Todas as marcações"), new(NaoCompareceu, NaoCompareceu), new(PresenteSemVoto, PresenteSemVoto)];

    internal static readonly Uri GuiaAssiduidadeSenado = new(
        "https://www12.senado.leg.br/assessoria-de-imprensa/guia-para-jornalistas/tutorial-de-verificacao-da-assiduidade-dos-senadores");

    private static IndicadorLegislativo[] CriarIndicadores(bool senado) =>
    [
        new(IndicadorAtuacao.Relatorias, "Matérias relatadas", "matérias distintas",
            "Designações registradas no ano-base, inclusive em matérias apresentadas em anos anteriores.", Individual: !senado),
        new(IndicadorAtuacao.Pareceres, "Pareceres", "pareceres",
            senado ? "Documentos do tipo Parecer recebidos no ano-base com autoria parlamentar publicada."
                : "Documentos de parecer com assinatura parlamentar nos arquivos anuais de proposições."),
        new(IndicadorAtuacao.Comissoes, "Vínculos em comissões", "comissões distintas",
            "Titularidades e suplências com vigência no ano-base. A lista mostra cada vínculo publicado.", Individual: true),
        new(IndicadorAtuacao.Votos, senado ? "Votos nominais" : "Votos registrados", "votações com registro",
            senado ? "Votações públicas de Plenário com voto ou obstrução registrados."
                : "Votos e posições individuais publicados para Plenário e comissões. A fonte também pode incluir manifestações em votações simbólicas."),
        new(IndicadorAtuacao.Presenca, senado ? "Comparecimento em votações" : "Presenças e faltas",
            senado ? "marcações em votações" : "dias de sessão",
            senado ? "Marcações de comparecimento em votações públicas. Consulte Votos nominais para ver como cada senador votou."
                : "Frequência diária de Plenário na legislatura atual. Faltas inclui ausências justificadas e sem justificativa.",
            Individual: !senado),
        new(IndicadorAtuacao.Aprovados, "PLs com aprovação registrada", "projetos de lei",
            senado ? "PLs assinados do ano-base com aprovação de Plenário ou em decisão terminativa registrada no Senado."
                : "PLs assinados do ano-base com aprovação registrada pelo portal da Câmara, com data e órgão publicados."),
        new(IndicadorAtuacao.Rejeitados, "PLs com rejeição registrada", "projetos de lei",
            senado ? "PLs assinados do ano-base com rejeição de Plenário ou em decisão terminativa registrada no Senado."
                : "PLs assinados do ano-base que o portal da Câmara identifica como rejeitados."),
        new(IndicadorAtuacao.Leis, "PLs que viraram lei", "projetos de lei",
            "PLs assinados do ano-base com lei identificada na fonte oficial. A publicação pode ocorrer em outro ano.")
    ];
}
