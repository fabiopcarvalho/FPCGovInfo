using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

using FPCGovInfo.Api;
using FPCGovInfo.Services;

using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace FPCGovInfo.Presentation;

public sealed class ComprovantePreview : WebView2
{
    private const string Carregando = "Carregando comprovante…";
    private readonly DispatcherTimer _prazo = new() { Interval = TimeSpan.FromSeconds(30) };
    private bool _encerrado;

    public static readonly DependencyProperty DocumentoProperty = DependencyProperty.Register(
        nameof(Documento), typeof(Uri), typeof(ComprovantePreview));

    private static readonly DependencyPropertyKey EstadoPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Estado), typeof(string), typeof(ComprovantePreview), new PropertyMetadata(Carregando));

    public static readonly DependencyProperty EstadoProperty = EstadoPropertyKey.DependencyProperty;

    public ComprovantePreview()
    {
        Loaded += CarregarDocumento;
        _prazo.Tick += AoEsgotarPrazo;
    }

    public Uri? Documento { get => (Uri?)GetValue(DocumentoProperty); set => SetValue(DocumentoProperty, value); }

    public string Estado
    {
        get => (string)GetValue(EstadoProperty);
        private set => SetValue(EstadoPropertyKey, value);
    }

    private async void CarregarDocumento(object sender, RoutedEventArgs args)
    {
        Loaded -= CarregarDocumento;
        if (Window.GetWindow(this) is { } window)
        {
            window.Closed += AoFecharJanela;
        }

        if (ValidarDocumento(Documento?.OriginalString) is not { } documento)
        {
            MostrarFalha("O endereço do comprovante está indisponível.");
            return;
        }

        try
        {
            var pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FPCGovInfo", "ComprovantesWebView");
            var ambiente = await CoreWebView2Environment.CreateAsync(userDataFolder: pasta);
            if (_encerrado)
            {
                return;
            }

            var opcoes = ambiente.CreateCoreWebView2ControllerOptions();
            opcoes.IsInPrivateModeEnabled = true;
            await EnsureCoreWebView2Async(ambiente, opcoes);
            if (_encerrado)
            {
                return;
            }

            ConfigurarVisualizador();
            _prazo.Start();
            CoreWebView2.Navigate(documento.AbsoluteUri);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MostrarFalha("O Microsoft Edge WebView2 Runtime é necessário para exibir o documento.");
        }
        catch (Exception erro) when (erro is COMException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MostrarFalha("Não foi possível iniciar o visualizador de comprovantes.");
        }
    }

    private void ConfigurarVisualizador()
    {
        var navegador = CoreWebView2;
        navegador.Settings.AreHostObjectsAllowed = false;
        navegador.Settings.IsWebMessageEnabled = false;
        navegador.Settings.IsStatusBarEnabled = false;
        navegador.NavigationStarting += AoNavegar;
        navegador.NavigationCompleted += AoConcluirNavegacao;
        navegador.NewWindowRequested += (_, args) => args.Handled = true;
        navegador.LaunchingExternalUriScheme += (_, args) => args.Cancel = true;
        navegador.DownloadStarting += (_, args) =>
        {
            args.Handled = true;
            args.Cancel = true;
            MostrarFalha("A origem ofereceu este documento como download. A URL está disponível abaixo.");
        };
        navegador.ProcessFailed += (_, _) => MostrarFalha("O visualizador foi interrompido. Reabra o comprovante para tentar novamente.");
    }

    private void AoNavegar(object? sender, CoreWebView2NavigationStartingEventArgs args)
    {
        if (ValidarDocumento(args.Uri) is null)
        {
            args.Cancel = true;
            if (Estado == Carregando)
            {
                MostrarFalha("O endereço redirecionou para fora da consulta oficial de comprovantes.");
            }
        }
    }

    private void AoConcluirNavegacao(object? sender, CoreWebView2NavigationCompletedEventArgs args)
    {
        if (_encerrado || Estado != Carregando)
        {
            return;
        }

        _prazo.Stop();
        if (args.IsSuccess && args.HttpStatusCode is < 400 and not 204)
        {
            Estado = string.Empty;
            return;
        }

        MostrarFalha(args.HttpStatusCode >= 400
            ? $"A origem retornou HTTP {args.HttpStatusCode} ao carregar o comprovante."
            : "Não foi possível carregar o comprovante.");
    }

    private Uri? ValidarDocumento(string? endereco) => ComprovanteSenado.ValidarPdf(Documento?.OriginalString) is not null
        ? ComprovanteSenado.ValidarPdf(endereco)
        : ComprovanteCamara.ValidarUrl(endereco);

    private void AoEsgotarPrazo(object? sender, EventArgs args)
    {
        MostrarFalha("O comprovante demorou para responder. Reabra a janela para tentar novamente.");
        CoreWebView2?.Stop();
    }

    private void MostrarFalha(string mensagem)
    {
        if (!_encerrado)
        {
            _prazo.Stop();
            Estado = mensagem;
            Visibility = Visibility.Hidden;
        }
    }

    private void AoFecharJanela(object? sender, EventArgs args)
    {
        _encerrado = true;
        _prazo.Stop();
        Dispose();
    }
}
