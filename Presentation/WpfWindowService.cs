using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

using FPCGovInfo.Models;
using FPCGovInfo.Services;
using FPCGovInfo.ViewModels;

namespace FPCGovInfo.Presentation;

public sealed class WpfWindowService : IWindowService
{
    public void ShowLinks(Deputado deputado)
    {
        var links = new List<Link>
        {
            new("Deputado:", deputado.Uri),
            new("Foto:", deputado.UrlFoto),
            new($"Partido ({deputado.SiglaPartido}):", deputado.UriPartido)
        };

        var window = new LinksWindow(links)
        {
            Owner = Application.Current.MainWindow,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        window.ShowDialog();
    }

    public void ShowCharts(IReadOnlyList<Deputado> deputados, int? anoBase = null)
    {
        var window = new ChartsWindow(deputados, anoBase: anoBase)
        {
            Owner = Application.Current.MainWindow
        };
        window.Show();
    }

    public void ShowPropositionCharts(AnaliseProposicoes analise, bool somentePl)
    {
        var window = new GraficosProposicoesWindow(new GraficosProposicoesViewModel(analise, AbrirFonteOficial, somentePl))
        {
            Owner = Application.Current.MainWindow
        };
        window.Show();
    }

    internal static void ShowSenateCharts(AnaliseDespesasSenado analise, ConsultaComprovanteSenado comprovantes)
    {
        var window = new ChartsWindow(analise, (owner, detalhes) => ShowSenateExpenseDetails(owner, detalhes, comprovantes))
        {
            Owner = Application.Current.MainWindow
        };
        window.Show();
    }

    internal static void ShowExpenseDetails(Window owner, DetalhamentoDespesas detalhes)
    {
        var window = new DetalhamentoDespesasWindow(detalhes) { Owner = owner };
        window.ShowDialog();
    }

    private static void ShowSenateExpenseDetails(Window owner, DetalhamentoDespesasSenado detalhes, ConsultaComprovanteSenado comprovantes)
    {
        using var encerramento = new CancellationTokenSource();
        var token = encerramento.Token;
        var window = new DetalhamentoDespesasWindow(detalhes, async (dialogo, despesa) =>
        {
            try
            {
                var resultado = await comprovantes.ConsultarAsync(despesa, token);
                if (!token.IsCancellationRequested)
                {
                    ShowExpenseReceipt(dialogo, resultado.Endereco, resultado.Falha);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // O diálogo foi fechado durante a consulta.
            }
        })
        {
            Owner = owner
        };
        try
        {
            window.ShowDialog();
        }
        finally
        {
            encerramento.Cancel();
        }
    }

    public void ShowExpenseReceipt(Uri documento) => ShowExpenseReceipt(Application.Current.MainWindow, documento);
    internal static void ShowSenateExpenseReceipt(Uri endereco, string? falhaConsulta) =>
        ShowExpenseReceipt(Application.Current.MainWindow, endereco, falhaConsulta);

    public void ShowHelp(int anoCeap)
    {
        var window = new AjudaWindow(new AjudaViewModel(anoCeap, AbrirFonteOficial))
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
    }

    internal static void AbrirFonteOficial(Uri endereco)
    {
        try
        {
            Process.Start(new ProcessStartInfo(endereco.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            new WpfUserNotificationService().ShowWarning("Falha ao abrir a fonte", endereco.AbsoluteUri);
        }
    }

    internal static void ShowExpenseReceipt(Window owner, Uri documento, string? falhaConsulta = null)
    {
        var window = new ComprovanteWindow(new ComprovanteViewModel(documento, TentarCopiarUrl, falhaConsulta)) { Owner = owner };
        window.ShowDialog();
    }

    private static bool TentarCopiarUrl(string url)
    {
        try
        {
            Clipboard.SetText(url);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }
}
