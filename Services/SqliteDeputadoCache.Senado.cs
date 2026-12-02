using System.Globalization;
using System.IO;

using FPCGovInfo.Models;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

public sealed partial class SqliteDeputadoCache
{
    public RecorteSenado LerSenado(int ano)
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction(deferred: true);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT codigo, nome, partido, uf, email, foto FROM senadores WHERE ano = $ano;";
            command.Parameters.AddWithValue("$ano", ano);
            var senadores = new List<Senador>();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    senadores.Add(new Senador(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.GetString(3), reader.GetString(4), reader.GetString(5)));
                }
            }

            command.CommandText = "SELECT importado_em_utc FROM ceaps_importacoes WHERE ano = $ano;";
            DateTimeOffset? importadoEm = command.ExecuteScalar() is string data
                ? DateTimeOffset.ParseExact(data, "O", CultureInfo.InvariantCulture)
                : null;
            command.CommandText = """
                SELECT id, codigo_senador, mes, categoria, emissao, fornecedor, cpf_cnpj,
                       documento, detalhamento, valor_reembolsado_centavos
                FROM despesas_senado WHERE ano = $ano ORDER BY mes DESC, emissao DESC, id DESC;
                """;
            var despesas = new List<DespesaSenado>();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    DateOnly? emissao = reader.IsDBNull(4) ? null
                        : DateOnly.ParseExact(reader.GetString(4), "O", CultureInfo.InvariantCulture);
                    despesas.Add(new DespesaSenado(reader.GetInt64(0), reader.GetInt32(1), ano, reader.GetInt32(2),
                        reader.GetString(3), emissao, reader.GetString(5), reader.GetString(6), reader.GetString(7),
                        reader.GetString(8), FromCents(reader.GetInt64(9))));
                }
            }

            transaction.Commit();
            return new RecorteSenado(senadores, despesas, importadoEm);
        }
        catch (Exception erro) when (erro is SqliteException or FormatException)
        {
            throw new IOException("Não foi possível ler o cache do Senado.", erro);
        }
    }

    public void SalvarSenadores(int ano, IReadOnlyList<Senador> senadores, CancellationToken cancellationToken)
    {
        GravarSenado(transaction =>
        {
            using var command = transaction.Connection!.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM senadores WHERE ano = $ano;";
            command.Parameters.AddWithValue("$ano", ano);
            command.ExecuteNonQuery();
            command.CommandText = "INSERT INTO senadores VALUES ($ano, $codigo, $nome, $partido, $uf, $email, $foto);";
            command.Parameters.Clear();
            PrepararParametros(command, "$ano", "$codigo", "$nome", "$partido", "$uf", "$email", "$foto");
            foreach (var senador in senadores)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ExecutarLinha(command, ano, senador.Codigo, senador.Nome, senador.Partido, senador.Uf, senador.Email, senador.Foto);
            }
        }, cancellationToken);
    }

    public void SalvarDespesasSenado(int ano, IReadOnlyList<DespesaSenado> despesas, CancellationToken cancellationToken)
    {
        GravarSenado(transaction =>
        {
            using var command = transaction.Connection!.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM despesas_senado WHERE ano = $ano;";
            command.Parameters.AddWithValue("$ano", ano);
            command.ExecuteNonQuery();

            command.CommandText = """
                INSERT INTO despesas_senado VALUES ($ano, $id, $codigo, $mes, $categoria,
                    $emissao, $fornecedor, $cpfCnpj, $documento, $detalhamento, $valor);
                """;
            command.Parameters.Clear();
            PrepararParametros(command, "$ano", "$id", "$codigo", "$mes", "$categoria", "$emissao",
                "$fornecedor", "$cpfCnpj", "$documento", "$detalhamento", "$valor");
            foreach (var despesa in despesas)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (despesa.Ano != ano)
                {
                    throw new InvalidDataException("O lançamento do Senado não pertence ao exercício da importação.");
                }

                ExecutarLinha(command, ano, despesa.Id, despesa.CodigoSenador, despesa.Mes, despesa.Categoria,
                    despesa.Emissao?.ToString("O", CultureInfo.InvariantCulture), despesa.Fornecedor, despesa.CpfCnpj,
                    despesa.Documento, despesa.Detalhamento, ToCents(despesa.ValorReembolsado));
            }

            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO ceaps_importacoes (ano, importado_em_utc) VALUES ($ano, $agora)
                ON CONFLICT(ano) DO UPDATE SET importado_em_utc = excluded.importado_em_utc;
                """;
            command.Parameters.AddWithValue("$ano", ano);
            command.Parameters.AddWithValue("$agora", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            command.ExecuteNonQuery();
        }, cancellationToken);
    }

    private void GravarSenado(Action<SqliteTransaction> gravar, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            EnsureInitialized();
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            gravar(transaction);
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
        }
        catch (SqliteException erro)
        {
            throw CreateStorageException("Não foi possível gravar o cache do Senado.", erro);
        }
    }

    private static void PrepararParametros(SqliteCommand command, params string[] nomes)
    {
        foreach (var nome in nomes)
        {
            command.Parameters.AddWithValue(nome, DBNull.Value);
        }

        command.Prepare();
    }

    private static void ExecutarLinha(SqliteCommand command, params object?[] valores)
    {
        for (var indice = 0; indice < valores.Length; indice++)
        {
            command.Parameters[indice].Value = valores[indice] ?? DBNull.Value;
        }

        command.ExecuteNonQuery();
    }
}
