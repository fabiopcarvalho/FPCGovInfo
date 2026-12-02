using System.Globalization;

namespace FPCGovInfo.Services;

internal static class TemasDasProposicoes
{
    private static readonly CompareInfo Comparador = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;
    private static readonly (int Grupo, string[] Termos)[] Regras =
    [
        (3, ["saúde", "sanitária", "medicamento", "saneamento"]),
        (6, ["ambiente", "ambiental", "ambientais", "clima", "animal", "pesca", "agrária", "agropecuária", "agricultura", "fundiária"]),
        (4, ["direitos humanos", "mulheres", "idosos", "crianças", "adolescentes", "trabalho", "emprego", "previdência",
            "assistência social", "proteção social", "desenvolvimento social", "combate à fome", "família", "habitac", "fgts"]),
        (2, ["educação", "ensino", "cultura", "religião", "esporte", "desporto", "ciência", "tecnologia"]),
        (5, ["transporte", "viação", "mobilidade", "trânsito", "infraestrutura", "cidades", "urbano", "energia", "comunicações",
            "telefonia", "internet", "desenvolvimento regional"]),
        (1, ["economia", "econômic", "comércio", "indústria", "finanças", "orçamento", "tribut", "fiscal",
            "sistema financeiro", "crédito", "imposto", "empresas", "fundos públicos", "operação financeira", "contribuição social", "turismo"]),
        (0, ["direito", "justiça", "judiciário", "segurança", "defesa", "penal", "processo civil", "advocacia", "militares"]),
        (7, ["públic", "eleições", "política", "poder legislativo", "parlamentar", "processo legislativo",
            "controle interno", "controle externo", "governança", "licitação", "improbidade", "processo administrativo"])
    ];

    internal static readonly string[] Grupos =
    [
        "Justiça e segurança", "Economia", "Educação e cultura", "Saúde", "Direitos sociais",
        "Infraestrutura", "Meio ambiente e campo", "Governo e política", "Outros temas"
    ];

    internal static int Classificar(string tema)
    {
        foreach (var (grupo, termos) in Regras)
        {
            if (termos.Any(termo => Comparador.IndexOf(tema, termo, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))
            {
                return grupo;
            }
        }

        return Grupos.Length - 1;
    }
}
