using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FPCGovInfo.Presentation;

internal static class WindowsTaskbar
{
    private const string AppId = "FPCGovInfo.Desktop";
    private static readonly Guid FormatoAppUserModel = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    private static readonly PropertyKey Comando = new(FormatoAppUserModel, 2);
    private static readonly PropertyKey Icone = new(FormatoAppUserModel, 3);
    private static readonly PropertyKey Nome = new(FormatoAppUserModel, 4);
    private static readonly PropertyKey Identificador = new(FormatoAppUserModel, 5);

    public static void IdentificarProcesso()
    {
        var resultado = SetCurrentProcessExplicitAppUserModelID(AppId);
        if (resultado < 0)
        {
            Trace.TraceWarning("Falha ao identificar o FPCGovInfo na barra de tarefas: 0x{0:X8}", resultado);
        }
    }

    public static void ConfigurarJanela(Window janela, string? executavel)
    {
        if (executavel is null || string.Equals(Path.GetFileName(executavel), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var icone = Path.Combine(AppContext.BaseDirectory, "Images", "FPCGovInfo.ico");
        if (!File.Exists(icone))
        {
            Trace.TraceWarning("Arquivo de ícone para a barra de tarefas não encontrado: {0}", icone);
            return;
        }

        var hwnd = new WindowInteropHelper(janela).EnsureHandle();
        janela.Closing += (_, args) =>
        {
            if (!args.Cancel)
            {
                AtualizarPropriedades(hwnd, null, null);
            }
        };
        AtualizarPropriedades(hwnd, executavel, icone);
    }

    private static void AtualizarPropriedades(nint hwnd, string? executavel, string? icone)
    {
        var iid = typeof(IPropertyStore).GUID;
        var resultado = SHGetPropertyStoreForWindow(hwnd, in iid, out var propriedades);
        if (resultado < 0)
        {
            Trace.TraceWarning("Falha ao consultar as propriedades da janela para a barra de tarefas: 0x{0:X8}", resultado);
            return;
        }

        try
        {
            Escrever(propriedades, Comando, executavel is null ? null : $"\"{executavel}\"");
            Escrever(propriedades, Icone, icone is null ? null : $"{icone},0");
            Escrever(propriedades, Nome, executavel is null ? null : "FPCGovInfo");
            // O Shell atualiza a barra de tarefas quando a janela recebe o AppUserModelID.
            Escrever(propriedades, Identificador, executavel is null ? null : AppId);
        }
        finally
        {
            Marshal.ReleaseComObject(propriedades);
        }
    }

    private static void Escrever(IPropertyStore propriedades, PropertyKey chave, string? texto)
    {
        const ushort vtLpwstr = 31;
        var valor = texto is null ? default : new PropVariant
        {
            Tipo = vtLpwstr,
            Texto = Marshal.StringToCoTaskMemUni(texto)
        };
        try
        {
            var resultado = propriedades.SetValue(in chave, in valor);
            if (resultado < 0)
            {
                Trace.TraceWarning("Falha ao atualizar uma propriedade da barra de tarefas: 0x{0:X8}", resultado);
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(valor.Texto);
        }
    }

    [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetPropertyStoreForWindow(nint hwnd, in Guid riid, out IPropertyStore propriedades);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct PropertyKey(Guid formato, uint propriedade)
    {
        private readonly Guid _formato = formato;
        private readonly uint _propriedade = propriedade;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort Tipo;
        [FieldOffset(8)] public nint Texto;
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint quantidade);
        void GetAt(uint indice, out PropertyKey chave);
        void GetValue(in PropertyKey chave, out PropVariant valor);
        [PreserveSig] int SetValue(in PropertyKey chave, in PropVariant valor);
    }
}
