using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;

using FPCGovInfo.Models;

namespace FPCGovInfo.Api;

public sealed partial class CamaraApiClient
{
    private const string LegadoCamara = "https://www.camara.leg.br/SitCamaraWS/";
    private CadastroMatriculas? _matriculasEmExercicio;

    private async Task<DadosAtuacao> CarregarPresencaCamaraAsync(int ano, int parlamentar, CancellationToken token)
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var inicio = new DateOnly(ano, (ano - 2023) % 4 == 0 ? 2 : 1, 1);
        var legislatura = LegislaturaCamara(inicio);
        if (inicio > hoje || legislatura != LegislaturaCamara(hoje))
        {
            return new([], "O vínculo com a matrícula é publicado para o cadastro em exercício.", Disponivel: false);
        }

        var matriculas = _matriculasEmExercicio;
        if (matriculas?.Data != hoje)
        {
            var cadastro = await LerFrequenciaXmlAsync(new Uri(LegadoCamara + "Deputados.asmx/ObterDeputados"), token)
                .ConfigureAwait(false);
            if (cadastro.Name.LocalName != "deputados")
            {
                throw new InvalidDataException("A Câmara não retornou o cadastro de matrículas.");
            }

            var vinculos = cadastro.Elements("deputado")
                .Select(item => (Id: Inteiro((string?)item.Element("ideCadastro")), Matricula: Inteiro((string?)item.Element("matricula")),
                    Nome: ((string?)item.Element("nomeParlamentar"))?.Trim()))
                .Where(item => item is { Id: not null, Matricula: not null, Nome.Length: > 0 }).Distinct()
                .GroupBy(item => item.Matricula!.Value).Where(grupo => grupo.Count() == 1)
                .Select(grupo => grupo.Single()).GroupBy(item => item.Id!.Value).Where(grupo => grupo.Count() == 1)
                .Select(grupo => grupo.Single()).ToDictionary(item => item.Id!.Value, item => (item.Matricula!.Value, item.Nome!));
            matriculas = new(hoje, vinculos);
            _matriculasEmExercicio = matriculas;
        }

        if (!matriculas.Vinculos.TryGetValue(parlamentar, out var pessoa))
        {
            return new([], "Matrícula indisponível no cadastro em exercício.", Disponivel: false);
        }

        var fim = ano == hoje.Year ? hoje : new DateOnly(ano, 12, 31);
        var endereco = string.Create(CultureInfo.InvariantCulture,
            $"SessoesReunioes.asmx/ListarPresencasParlamentar?dataIni={inicio:dd/MM/yyyy}&dataFim={fim:dd/MM/yyyy}&numMatriculaParlamentar={pessoa.Matricula}");
        var resposta = await LerFrequenciaXmlAsync(new Uri(LegadoCamara + endereco), token).ConfigureAwait(false);
        var nomePublicado = ((string?)resposta.Element("nomeParlamentar"))?.Trim() ?? string.Empty;
        var siglaPartido = ((string?)resposta.Element("siglaPartido"))?.Trim() ?? string.Empty;
        var siglaUf = ((string?)resposta.Element("siglaUF"))?.Trim() ?? string.Empty;
        var sufixo = $"-{siglaPartido}/{siglaUf}";
        var nome = nomePublicado.EndsWith(sufixo, StringComparison.OrdinalIgnoreCase) ? nomePublicado[..^sufixo.Length].TrimEnd() : nomePublicado;
        if (resposta.Name.LocalName != "parlamentar" ||
            Inteiro((string?)resposta.Element("carteiraParlamentar")) != pessoa.Matricula ||
            Inteiro((string?)resposta.Element("legislatura")) != legislatura ||
            !string.Equals(nome, pessoa.Nome, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("A Câmara não confirmou a identidade e a legislatura para a consulta.");
        }

        var perfil = new Uri(string.Create(CultureInfo.InvariantCulture,
            $"https://www.camara.leg.br/deputados/{parlamentar}/presenca-plenario/{ano}"));
        var dias = resposta.Element("diasDeSessoes2");
        if (dias is null)
        {
            return new([], "Sem lista de frequência publicada para a matrícula no período.", Disponivel: false);
        }

        var registros = new List<RegistroAtuacao>();
        foreach (var dia in dias.Elements("dia"))
        {
            token.ThrowIfCancellationRequested();
            var campoData = (string?)dia.Element("data") ?? string.Empty;
            if (campoData.Length < 10 || !DateOnly.TryParseExact(campoData.AsSpan(0, 10), "dd/MM/yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var data) || data < inicio || data > fim)
            {
                throw new InvalidDataException("A Câmara retornou um dia de frequência inválido.");
            }

            var frequencia = ((string?)dia.Element("frequencianoDia"))?.Trim();
            if (!string.IsNullOrEmpty(frequencia))
            {
                registros.Add(new(parlamentar, data.ToString("O", CultureInfo.InvariantCulture), data,
                    "Dia de sessão", "Plenário", frequencia, ((string?)dia.Element("justificativa"))?.Trim() ?? string.Empty, perfil));
            }
        }

        return new(registros.Distinct().ToArray(), inicio.Month == 2 ? "Cobertura desta legislatura a partir de fevereiro." : string.Empty);
    }

    private async Task<XElement> LerFrequenciaXmlAsync(Uri endereco, CancellationToken token)
    {
        await WaitForRateLimitAsync(token).ConfigureAwait(false);
        using var resposta = await _httpClient.GetAsync(endereco, token).ConfigureAwait(false);
        resposta.EnsureSuccessStatusCode();
        using var stream = await resposta.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true, MaxCharactersInDocument = 8_000_000 });
        var documento = await XDocument.LoadAsync(reader, LoadOptions.None, token).ConfigureAwait(false);
        return documento.Root ?? throw new InvalidDataException("A Câmara retornou um XML sem conteúdo.");
    }

    private static int LegislaturaCamara(DateOnly data) =>
        57 + (int)Math.Floor((data.AddMonths(-1).Year - 2023) / 4d);

    private sealed record CadastroMatriculas(DateOnly Data, Dictionary<int, (int Matricula, string Nome)> Vinculos);
}
