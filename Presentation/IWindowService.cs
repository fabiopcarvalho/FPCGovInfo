using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.Presentation;

public interface IWindowService
{
    void ShowLinks(Deputado deputado);

    void ShowCharts(IReadOnlyList<Deputado> deputados, int? anoBase = null);
    void ShowPropositionCharts(AnaliseProposicoes analise, bool somentePl);

    void ShowExpenseReceipt(Uri documento);

    void ShowHelp(int anoCeap);
}
