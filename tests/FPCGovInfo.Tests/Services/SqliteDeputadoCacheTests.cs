using System.IO;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Tests.Services;

[TestClass]
public sealed class SqliteDeputadoCacheTests
{
    [TestMethod]
    public void RoundTripPreservaDadosEValoresMonetarios()
    {
        using var environment = new CacheTestEnvironment();
        var cache = environment.CreateCache();
        var expected = CreateDeputado(42, "Deputada Teste", -387.83m);
        expected.Email = null!;
        expected.Despesas[0].NumRessarcimento = null!;

        cache.Save([expected]);
        var actual = cache.Load();

        Assert.HasCount(1, actual);
        Assert.AreEqual(expected.Id, actual[0].Id);
        Assert.AreEqual(expected.Nome, actual[0].Nome);
        Assert.AreEqual(string.Empty, actual[0].Email);
        Assert.HasCount(1, actual[0].Despesas);
        Assert.AreEqual(-387.83m, actual[0].Despesas[0].ValorLiquido);
        Assert.AreEqual(400.01m, actual[0].Despesas[0].ValorDocumento);
        Assert.AreEqual(12.34m, actual[0].Despesas[0].ValorGlosa);
        Assert.AreEqual(string.Empty, actual[0].Despesas[0].NumRessarcimento);
    }

    [TestMethod]
    public void SegundoSnapshotAtualizaSemDuplicarDespesas()
    {
        using var environment = new CacheTestEnvironment();
        var cache = environment.CreateCache();
        cache.Save([CreateDeputado(42, "Nome Antigo", 10m)]);

        cache.Save([CreateDeputado(42, "Nome Atual", 20m)]);
        var actual = cache.Load();

        Assert.HasCount(1, actual);
        Assert.AreEqual("Nome Atual", actual[0].Nome);
        Assert.HasCount(1, actual[0].Despesas);
        Assert.AreEqual(20m, actual[0].Despesas[0].ValorLiquido);
    }

    [TestMethod]
    public void SnapshotMantemExDeputadoNoBancoMasForaDoRetratoAtual()
    {
        using var environment = new CacheTestEnvironment();
        var cache = environment.CreateCache();
        cache.Save([
            CreateDeputado(1, "Deputado Atual", 10m),
            CreateDeputado(2, "Ex-deputado", 20m)
        ]);

        cache.Save([CreateDeputado(1, "Deputado Atual", 10m)]);

        Assert.HasCount(1, cache.Load());
        using var connection = new SqliteConnection($"Data Source={environment.DatabasePath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM deputados;";
        Assert.AreEqual(2L, (long)command.ExecuteScalar()!);
    }

    [TestMethod]
    public void JsonLegadoEImportadoApenasUmaVez()
    {
        using var environment = new CacheTestEnvironment();
        FileService.SaveToFile(
            environment.LegacyJsonPath,
            new List<Deputado> { CreateDeputado(1, "Importado", 15m) });

        var firstLoad = environment.CreateCache().Load();
        FileService.SaveToFile(
            environment.LegacyJsonPath,
            new List<Deputado> { CreateDeputado(2, "Não deve substituir", 30m) });
        var secondLoad = environment.CreateCache().Load();

        Assert.AreEqual(1, firstLoad.Single().Id);
        Assert.AreEqual(1, secondLoad.Single().Id);
    }

    [TestMethod]
    public void ProposicoesMantemCasasAnosEConsultaVaziaSeparadosQuandoAtualizacaoECancelada()
    {
        using var ambiente = new CacheTestEnvironment();
        var cache = ambiente.CreateCache();
        var agora = DateTimeOffset.UtcNow;
        var dados = new ProposicoesCamara([], [], 2);
        cache.SalvarProposicoesCamara(2026, new(agora, dados), CancellationToken.None);
        cache.SalvarProposicoesSenado(2026, 6009, new(agora, []), CancellationToken.None);
        cache.SalvarProposicoesCamara(2027, new(agora, dados with { MateriasSemCorrespondencia = 0 }), CancellationToken.None);
        Assert.ThrowsExactly<OperationCanceledException>(() => cache.SalvarProposicoesCamara(2026,
            new(agora, dados with { MateriasSemCorrespondencia = 9 }), new CancellationToken(canceled: true)));

        var reaberto = ambiente.CreateCache();
        Assert.AreEqual(2, reaberto.LerProposicoesCamara(2026)?.Dados.MateriasSemCorrespondencia);
        Assert.AreEqual(0, reaberto.LerProposicoesCamara(2027)?.Dados.MateriasSemCorrespondencia);
        Assert.IsEmpty(reaberto.LerProposicoesSenado(2027));
        Assert.IsEmpty(reaberto.LerProposicoesSenado(2026)[6009].Dados);
    }

    [TestMethod]
    public void CacheAtuacaoSeparaCasaAnoIndicadorEParlamentarEProtegeImportacaoCancelada()
    {
        using var ambiente = new CacheTestEnvironment();
        var cache = ambiente.CreateCache();
        var agora = DateTimeOffset.UtcNow;
        var lote = new ProposicoesImportadas<DadosAtuacao>(agora,
            new([new(42, "6", new DateOnly(2026, 2, 1), "CE", "", "Titular", "Comissão de Educação", null)]));
        cache.SalvarAtuacao(false, 2026, IndicadorAtuacao.Comissoes, 42, lote, CancellationToken.None);
        cache.SalvarAtuacao(false, 2026, IndicadorAtuacao.Comissoes, 43, new(agora, new([])), CancellationToken.None);
        Assert.ThrowsExactly<OperationCanceledException>(() => cache.SalvarAtuacao(false,
            2026, IndicadorAtuacao.Comissoes, 42, new(agora, new([])), new CancellationToken(canceled: true)));

        var reaberto = ambiente.CreateCache();
        var dados = reaberto.LerAtuacao(false, 2026, IndicadorAtuacao.Comissoes);
        Assert.AreEqual("Titular", dados[42].Dados.Registros.Single().Papel);
        Assert.IsEmpty(dados[43].Dados.Registros);
        Assert.IsEmpty(reaberto.LerAtuacao(true, 2026, IndicadorAtuacao.Comissoes));
        Assert.IsEmpty(reaberto.LerAtuacao(false, 2027, IndicadorAtuacao.Comissoes));
        Assert.IsEmpty(reaberto.LerAtuacao(false, 2026, IndicadorAtuacao.Votos));
    }

    [TestMethod]
    public void CriaVersaoEIndicesDoEsquema()
    {
        using var environment = new CacheTestEnvironment();
        _ = environment.CreateCache().Load();

        using var connection = new SqliteConnection($"Data Source={environment.DatabasePath}");
        connection.Open();
        using var versionCommand = connection.CreateCommand();
        versionCommand.CommandText = "PRAGMA user_version;";
        Assert.AreEqual(7L, (long)versionCommand.ExecuteScalar()!);

        using var indexCommand = connection.CreateCommand();
        indexCommand.CommandText = """
            SELECT COUNT(*) FROM sqlite_master
            WHERE type = 'index' AND name LIKE 'ix_%';
            """;
        Assert.AreEqual(6L, (long)indexCommand.ExecuteScalar()!);
    }

    [TestMethod]
    public void MigracaoDoSenadoPreservaCamaraEImportaCadaExercicioEmSeparado()
    {
        using var environment = new CacheTestEnvironment();
        environment.CreateCache().Save([CreateDeputado(42, "Deputado", 10m)]);
        using (var connection = new SqliteConnection($"Data Source={environment.DatabasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                DROP TABLE senadores;
                DROP TABLE atuacao_importacoes;
                DROP TABLE proposicoes_importacoes;
                ALTER TABLE senadores_sem_ano RENAME TO senadores;
                INSERT INTO senadores VALUES (1, 'Retrato sem ano', 'ABC', 'PE', '', '');
                PRAGMA user_version = 4;
                """;
            command.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();
        var cache = environment.CreateCache();
        var despesa = new DespesaSenado(42, 42, 2026, 1, "Material", new DateOnly(2026, 1, 12),
            "Fornecedor", string.Empty, "1", string.Empty, -10.55m);
        Assert.IsEmpty(cache.LerSenado(2027).Senadores);
        Assert.IsEmpty(cache.LerSenado(2026).Senadores);
        cache.SalvarSenadores(2026, [new Senador(42, "Senador", "ABC", "PE", string.Empty, string.Empty)], CancellationToken.None);
        cache.SalvarSenadores(2027, [new Senador(43, "Nova composição", "ABC", "PE", string.Empty, string.Empty)], CancellationToken.None);
        cache.SalvarDespesasSenado(2026, [despesa], CancellationToken.None);
        cache.SalvarDespesasSenado(2027, [despesa with { Ano = 2027, ValorReembolsado = 50.55m }], CancellationToken.None);

        Assert.ThrowsExactly<System.IO.IOException>(() => cache.SalvarDespesasSenado(2026,
            [despesa with { ValorReembolsado = 999m }, despesa], CancellationToken.None));
        Assert.AreEqual(despesa, cache.LerSenado(2026).Despesas.Single());
        Assert.AreEqual("Senador", cache.LerSenado(2026).Senadores.Single().Nome);
        Assert.AreEqual("Nova composição", cache.LerSenado(2027).Senadores.Single().Nome);
        Assert.AreEqual(50.55m, cache.LerSenado(2027).Despesas.Single().ValorReembolsado);
        Assert.AreEqual(10m, cache.Load().Single().Despesas.Single().ValorLiquido);
    }

    [TestMethod]
    public void MigracaoDaVersaoUmMantemDespesasEDeixaSituacaoDesconhecidaPendente()
    {
        using var environment = new CacheTestEnvironment();
        environment.CreateCache().Save([
            CreateDeputado(42, "Com registros locais", 10m),
            new Deputado { Id = 43, Nome = "Sem histórico de consulta" }
        ]);
        using (var connection = new SqliteConnection($"Data Source={environment.DatabasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                ALTER TABLE deputados DROP COLUMN despesas_status;
                ALTER TABLE despesas DROP COLUMN valor_restituicao_centavos;
                ALTER TABLE despesas DROP COLUMN data_pagamento_restituicao;
                DROP TABLE ceap_importacoes;
                DROP TABLE despesas_senado;
                DROP TABLE senadores;
                DROP TABLE senadores_sem_ano;
                DROP TABLE ceaps_importacoes;
                DROP TABLE atuacao_importacoes;
                DROP TABLE proposicoes_importacoes;
                PRAGMA user_version = 1;
                """;
            command.ExecuteNonQuery();
        }

        // A aplicação abre o banco da versão anterior em um novo processo.
        SqliteConnection.ClearAllPools();
        var deputados = environment.CreateCache().Load().ToDictionary(deputado => deputado.Id);

        Assert.AreEqual(DespesaConsultaStatus.ComDados, deputados[42].SituacaoDespesas);
        Assert.AreEqual(10m, deputados[42].Despesas.Single().ValorLiquido);
        Assert.AreEqual(DespesaConsultaStatus.Pendente, deputados[43].SituacaoDespesas);
    }

    [TestMethod]
    public void CacheDistingueFalhaDeConsultaVaziaDepoisDeReabrir()
    {
        using var environment = new CacheTestEnvironment();
        var falha = new Deputado { Id = 42, Nome = "Consulta com erro" };
        falha.RegistrarFalhaDeDespesas();
        var vazia = new Deputado { Id = 43, Nome = "Consulta vazia" };
        vazia.RegistrarConsultaDeDespesas([]);
        environment.CreateCache().Save([falha, vazia]);

        var deputados = environment.CreateCache().Load().ToDictionary(deputado => deputado.Id);

        Assert.AreEqual(DespesaConsultaStatus.Falha, deputados[42].SituacaoDespesas);
        Assert.AreEqual(DespesaConsultaStatus.SemRegistros, deputados[43].SituacaoDespesas);
    }

    private static Deputado CreateDeputado(int id, string nome, decimal valorLiquido)
    {
        return new Deputado
        {
            Id = id,
            Uri = $"https://example.test/deputados/{id}",
            Nome = nome,
            SiglaPartido = "ABC",
            UriPartido = "https://example.test/partidos/1",
            SiglaUF = "SP",
            IdLegislatura = 57,
            UrlFoto = "https://example.test/foto.jpg",
            Email = "teste@example.test",
            Despesas =
            [
                new Despesa
                {
                    Ano = 2026,
                    Mes = 11,
                    TipoDespesa = "TESTE",
                    CodDocumento = "documento-1",
                    TipoDocumento = "Nota fiscal",
                    CodTipoDocumento = 1,
                    DataDocumento = "2026-11-25",
                    NumDocumento = "NF-1",
                    ValorDocumento = 400.01m,
                    UrlDocumento = "https://example.test/documento",
                    NomeFornecedor = "Fornecedor Teste",
                    CnpjCpfFornecedor = "00000000000100",
                    ValorLiquido = valorLiquido,
                    ValorGlosa = 12.34m,
                    NumRessarcimento = "R-1",
                    CodLote = 9,
                    Parcela = 0
                }
            ]
        };
    }

    private sealed class CacheTestEnvironment : IDisposable
    {
        private readonly string _directory = Path.Combine(
            Path.GetTempPath(),
            $"FPCGovInfo-Sqlite-{Guid.NewGuid():N}");

        public string DatabasePath => Path.Combine(_directory, "cache.db");

        public string LegacyJsonPath => Path.Combine(_directory, "legacy.json");

        public SqliteDeputadoCache CreateCache() => new(DatabasePath, LegacyJsonPath);

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
    }
}
