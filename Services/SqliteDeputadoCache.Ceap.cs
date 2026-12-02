using System.Globalization;
using System.IO;

using FPCGovInfo.Models;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

public sealed partial class SqliteDeputadoCache
{
    public CeapImportacao? LoadLatestCeapImport()
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            return ReadImport(connection);
        }
        catch (SqliteException exception)
        {
            throw CreateStorageException("Não foi possível ler a importação da CEAP.", exception);
        }
    }

    public RecorteCeap LoadCeapYear(int ano)
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction(deferred: true);
            var anos = ReadImportedYears(connection, transaction);
            var importacao = ReadImport(connection, ano, transaction);
            decimal? totalLiquido = importacao is null ? null : ReadCeapTotal(connection, transaction, ano);
            var deputados = ReadDeputados(connection, transaction);
            ReadDespesas(connection, deputados, ano, transaction);
            transaction.Commit();

            var consultaLegadaDisponivel = anos.Count == 0 && ano == DateTime.Today.Year;
            foreach (var deputado in deputados.Where(item => item.Despesas.Count == 0))
            {
                if (!consultaLegadaDisponivel)
                {
                    deputado.SituacaoDespesas = DespesaConsultaStatus.SemRegistros;
                }
                else if (deputado.SituacaoDespesas == DespesaConsultaStatus.ComDados)
                {
                    deputado.SituacaoDespesas = DespesaConsultaStatus.Pendente;
                }
            }

            return new RecorteCeap(deputados, anos.Order().ToArray(), importacao, totalLiquido);
        }
        catch (SqliteException exception)
        {
            throw CreateStorageException("Não foi possível ler o recorte anual da CEAP.", exception);
        }
    }

    private static decimal ReadCeapTotal(SqliteConnection connection, SqliteTransaction transaction, int ano)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COALESCE(SUM(valor_liquido_centavos), 0) FROM despesas WHERE ano = $ano;";
        command.Parameters.AddWithValue("$ano", ano);
        return FromCents((long)command.ExecuteScalar()!);
    }

    internal CeapImportacao ImportCeapYear(
        int ano,
        Uri source,
        Stream zip,
        CancellationToken cancellationToken)
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            DeleteYear(connection, transaction, ano);

            var deputadoIds = new HashSet<int>();
            var registros = 0;
            var semId = 0;
            var importadoEm = DateTimeOffset.UtcNow;
            using var deputadoInsert = PrepareCeapDeputadoInsert(connection, transaction);
            using var expenseInsert = PrepareExpenseInsert(connection, transaction);
            foreach (var row in CeapCsvReader.Read(zip, ano, cancellationToken))
            {
                if (row.DeputadoId is not { } id)
                {
                    semId++;
                    continue;
                }

                if (deputadoIds.Add(id))
                {
                    WriteCeapDeputado(deputadoInsert, id, row, importadoEm);
                }

                WriteExpense(expenseInsert, id, row.Despesa);
                registros++;
            }

            if (registros == 0)
            {
                throw new InvalidDataException($"O arquivo da CEAP de {ano} está sem registros vinculados a deputados.");
            }

            var importacao = new CeapImportacao(ano, source, importadoEm, registros, semId);
            SaveCeapImport(connection, transaction, importacao);
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
            return importacao;
        }
        catch (SqliteException exception)
        {
            throw CreateStorageException("Não foi possível gravar a importação da CEAP.", exception);
        }
    }

    private static void DeleteYear(SqliteConnection connection, SqliteTransaction transaction, int ano)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM despesas WHERE ano = $ano;";
        command.Parameters.AddWithValue("$ano", ano);
        command.ExecuteNonQuery();
    }

    private static SqliteCommand PrepareCeapDeputadoInsert(SqliteConnection connection, SqliteTransaction transaction)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO deputados (
                id, uri, nome, sigla_partido, uri_partido, sigla_uf,
                id_legislatura, url_foto, email, is_current, updated_at_utc)
            VALUES ($id, '', $nome, $partido, '', $uf, $legislatura, '', '', 0, $importadoEm)
            ON CONFLICT(id) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$id", DBNull.Value);
        command.Parameters.AddWithValue("$nome", DBNull.Value);
        command.Parameters.AddWithValue("$partido", DBNull.Value);
        command.Parameters.AddWithValue("$uf", DBNull.Value);
        command.Parameters.AddWithValue("$legislatura", DBNull.Value);
        command.Parameters.AddWithValue("$importadoEm", DBNull.Value);
        command.Prepare();
        return command;
    }

    private static void WriteCeapDeputado(
        SqliteCommand command,
        int id,
        CeapCsvReader.Registro row,
        DateTimeOffset importadoEm)
    {
        command.Parameters[0].Value = id;
        command.Parameters[1].Value = row.Nome;
        command.Parameters[2].Value = row.Partido;
        command.Parameters[3].Value = row.Uf;
        command.Parameters[4].Value = row.Legislatura;
        command.Parameters[5].Value = importadoEm.ToString("O", CultureInfo.InvariantCulture);
        command.ExecuteNonQuery();
    }

    private static void SaveCeapImport(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CeapImportacao importacao)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO ceap_importacoes (ano, fonte_url, importado_em_utc, registros, sem_id)
            VALUES ($ano, $fonte, $data, $registros, $semId)
            ON CONFLICT(ano) DO UPDATE SET
                fonte_url = excluded.fonte_url, importado_em_utc = excluded.importado_em_utc,
                registros = excluded.registros, sem_id = excluded.sem_id;
            """;
        command.Parameters.AddWithValue("$ano", importacao.Ano);
        command.Parameters.AddWithValue("$fonte", importacao.Fonte.AbsoluteUri);
        command.Parameters.AddWithValue("$data", importacao.ImportadoEm.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$registros", importacao.Registros);
        command.Parameters.AddWithValue("$semId", importacao.SemId);
        command.ExecuteNonQuery();
    }

    private static CeapImportacao? ReadImport(
        SqliteConnection connection, int? ano = null, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT ano, fonte_url, importado_em_utc, registros, sem_id
            FROM ceap_importacoes
            WHERE $ano IS NULL OR ano = $ano
            ORDER BY ano DESC LIMIT 1;
            """;
        command.Parameters.AddWithValue("$ano", ano is { } year ? year : DBNull.Value);
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? new CeapImportacao(
                reader.GetInt32(0),
                new Uri(reader.GetString(1), UriKind.Absolute),
                DateTimeOffset.ParseExact(reader.GetString(2), "O", CultureInfo.InvariantCulture),
                reader.GetInt32(3),
                reader.GetInt32(4))
            : null;
    }

    private static HashSet<int> ReadImportedYears(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT ano FROM ceap_importacoes;";
        using var reader = command.ExecuteReader();
        var years = new HashSet<int>();
        while (reader.Read())
        {
            years.Add(reader.GetInt32(0));
        }

        return years;
    }
}
