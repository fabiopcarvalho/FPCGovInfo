using System.Globalization;
using System.IO;

using FPCGovInfo.Models;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

public sealed partial class SqliteDeputadoCache : IDeputadoCache, ISenadoCache, IProposicoesCache, IAtuacaoCache
{
    private const string LegacyImportKey = "legacy_json_import";
    private readonly Lock _initializationLock = new();
    private readonly string _databasePath;
    private readonly string _legacyJsonPath;
    private bool _initialized;

    public static readonly string DefaultDatabasePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FPCGovInfo",
        "fpcgovinfo.db");

    public SqliteDeputadoCache(string? databasePath = null, string? legacyJsonPath = null)
    {
        _databasePath = Path.GetFullPath(databasePath ?? DefaultDatabasePath);
        _legacyJsonPath = Path.GetFullPath(legacyJsonPath ?? JsonDeputadoCache.DefaultFilePath);
    }

    public IReadOnlyList<Deputado> Load()
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            var deputados = ReadDeputados(connection);
            var anoImportado = ReadImport(connection)?.Ano;
            ReadDespesas(connection, deputados, anoImportado);
            if (anoImportado.HasValue)
            {
                foreach (var deputado in deputados.Where(item => item.Despesas.Count == 0))
                {
                    deputado.SituacaoDespesas = DespesaConsultaStatus.SemRegistros;
                }
            }

            return deputados;
        }
        catch (SqliteException exception)
        {
            throw CreateStorageException("Não foi possível ler o banco SQLite local.", exception);
        }
    }

    public void Save(IReadOnlyCollection<Deputado> deputados)
    {
        ArgumentNullException.ThrowIfNull(deputados);

        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            SaveSnapshot(connection, deputados);
        }
        catch (SqliteException exception)
        {
            throw CreateStorageException("Não foi possível gravar o banco SQLite local.", exception);
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        lock (_initializationLock)
        {
            if (_initialized)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
            using var connection = OpenConnection();
            SqliteCacheSchema.Initialize(connection);
            ImportLegacyJson(connection);
            _initialized = true;
        }
    }

    private SqliteConnection OpenConnection()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true
        }.ToString();
        var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
        command.ExecuteNonQuery();
        return connection;
    }

    private void ImportLegacyJson(SqliteConnection connection)
    {
        if (ReadMetadata(connection, LegacyImportKey) is not null)
        {
            return;
        }

        if (File.Exists(_legacyJsonPath))
        {
            var deputados = FileService.LoadFromFile<List<Deputado>>(_legacyJsonPath) ?? [];
            SaveSnapshot(connection, deputados);
            WriteMetadata(connection, LegacyImportKey, "imported");
            return;
        }

        WriteMetadata(connection, LegacyImportKey, "not_found");
    }

    private static List<Deputado> ReadDeputados(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, uri, nome, sigla_partido, uri_partido, sigla_uf,
                   id_legislatura, url_foto, email, despesas_status
            FROM deputados
            WHERE is_current = 1
            ORDER BY nome COLLATE NOCASE;
            """;
        using var reader = command.ExecuteReader();
        var deputados = new List<Deputado>();
        while (reader.Read())
        {
            deputados.Add(new Deputado
            {
                Id = reader.GetInt32(0),
                Uri = reader.GetString(1),
                Nome = reader.GetString(2),
                SiglaPartido = reader.GetString(3),
                UriPartido = reader.GetString(4),
                SiglaUF = reader.GetString(5),
                IdLegislatura = reader.GetInt32(6),
                UrlFoto = reader.GetString(7),
                Email = reader.GetString(8),
                SituacaoDespesas = (DespesaConsultaStatus)reader.GetInt32(9)
            });
        }

        return deputados;
    }

    private static void ReadDespesas(
        SqliteConnection connection,
        IReadOnlyCollection<Deputado> deputados,
        int? ano,
        SqliteTransaction? transaction = null)
    {
        var byId = deputados.ToDictionary(deputado => deputado.Id);
        if (byId.Count == 0)
        {
            return;
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var filtroAno = ano.HasValue ? "AND ano = $ano" : string.Empty;
        command.CommandText = $"""
            SELECT deputado_id, ano, mes, tipo_despesa, cod_documento,
                   tipo_documento, cod_tipo_documento, data_documento,
                   num_documento, valor_documento_centavos, url_documento,
                   nome_fornecedor, cnpj_cpf_fornecedor, valor_liquido_centavos,
                   valor_glosa_centavos, num_ressarcimento, cod_lote, parcela,
                   valor_restituicao_centavos, data_pagamento_restituicao
            FROM despesas
            WHERE deputado_id IN (SELECT id FROM deputados WHERE is_current = 1)
              {filtroAno}
            ORDER BY deputado_id, ano DESC, mes DESC, id;
            """;
        if (ano is { } year)
        {
            command.Parameters.AddWithValue("$ano", year);
        }
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (!byId.TryGetValue(reader.GetInt32(0), out var deputado))
            {
                continue;
            }

            deputado.Despesas.Add(new Despesa
            {
                Ano = reader.GetInt32(1),
                Mes = reader.GetInt32(2),
                TipoDespesa = reader.GetString(3),
                CodDocumento = reader.GetString(4),
                TipoDocumento = reader.GetString(5),
                CodTipoDocumento = reader.GetInt32(6),
                DataDocumento = reader.GetString(7),
                NumDocumento = reader.GetString(8),
                ValorDocumento = FromCents(reader.GetInt64(9)),
                UrlDocumento = reader.GetString(10),
                NomeFornecedor = reader.GetString(11),
                CnpjCpfFornecedor = reader.GetString(12),
                ValorLiquido = FromCents(reader.GetInt64(13)),
                ValorGlosa = FromCents(reader.GetInt64(14)),
                NumRessarcimento = reader.GetString(15),
                CodLote = reader.GetInt32(16),
                Parcela = reader.GetInt32(17),
                ValorRestituicao = reader.IsDBNull(18) ? null : FromCents(reader.GetInt64(18)),
                DataPagamentoRestituicao = reader.GetString(19)
            });
        }
    }

    private static void SaveSnapshot(SqliteConnection connection, IReadOnlyCollection<Deputado> deputados)
    {
        using var transaction = connection.BeginTransaction();
        var importedYears = ReadImportedYears(connection, transaction);
        Execute(connection, transaction, "UPDATE deputados SET is_current = 0;");

        foreach (var deputado in deputados)
        {
            UpsertDeputado(connection, transaction, deputado);
            if (deputado.Despesas.Count > 0)
            {
                ReplaceDespesas(connection, transaction, deputado, importedYears);
            }
        }

        transaction.Commit();
    }

    private static void UpsertDeputado(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Deputado deputado)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO deputados (
                id, uri, nome, sigla_partido, uri_partido, sigla_uf,
                id_legislatura, url_foto, email, is_current, updated_at_utc, despesas_status)
            VALUES (
                $id, $uri, $nome, $partido, $uriPartido, $uf,
                $legislatura, $foto, $email, 1, $updatedAt, $despesasStatus)
            ON CONFLICT(id) DO UPDATE SET
                uri = excluded.uri,
                nome = excluded.nome,
                sigla_partido = excluded.sigla_partido,
                uri_partido = excluded.uri_partido,
                sigla_uf = excluded.sigla_uf,
                id_legislatura = excluded.id_legislatura,
                url_foto = excluded.url_foto,
                email = excluded.email,
                is_current = 1,
                despesas_status = excluded.despesas_status,
                updated_at_utc = excluded.updated_at_utc;
            """;
        command.Parameters.AddWithValue("$id", deputado.Id);
        command.Parameters.AddWithValue("$uri", DbText(deputado.Uri));
        command.Parameters.AddWithValue("$nome", DbText(deputado.Nome));
        command.Parameters.AddWithValue("$partido", DbText(deputado.SiglaPartido));
        command.Parameters.AddWithValue("$uriPartido", DbText(deputado.UriPartido));
        command.Parameters.AddWithValue("$uf", DbText(deputado.SiglaUF));
        command.Parameters.AddWithValue("$legislatura", deputado.IdLegislatura);
        command.Parameters.AddWithValue("$foto", DbText(deputado.UrlFoto));
        command.Parameters.AddWithValue("$email", DbText(deputado.Email));
        command.Parameters.AddWithValue("$despesasStatus", (int)deputado.SituacaoDespesas);
        command.Parameters.AddWithValue(
            "$updatedAt",
            DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    }

    private static string? ReadMetadata(SqliteConnection connection, string key)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM cache_metadata WHERE key = $key;";
        command.Parameters.AddWithValue("$key", key);
        return command.ExecuteScalar() as string;
    }

    private static void WriteMetadata(SqliteConnection connection, string key, string value)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO cache_metadata(key, value) VALUES($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }

    private static void Execute(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string commandText)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = commandText;
        command.ExecuteNonQuery();
    }

    private static long ToCents(decimal value)
    {
        var rounded = decimal.Round(value * 100m, 0, MidpointRounding.AwayFromZero);
        return checked((long)rounded);
    }

    private static decimal FromCents(long value) => value / 100m;

    private static string DbText(string? value) => value ?? string.Empty;

    private static IOException CreateStorageException(string message, SqliteException exception)
        => new(message, exception);
}
