using System.IO;
using System.Text.Json;

using FPCGovInfo.Models;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

public sealed partial class SqliteDeputadoCache
{
    public IReadOnlyDictionary<int, ProposicoesImportadas<DadosAtuacao>> LerAtuacao(
        bool senado, int ano, IndicadorAtuacao indicador)
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT parlamentar_id, dados_json FROM atuacao_importacoes
                WHERE casa = $casa AND ano = $ano AND indicador = $indicador;
                """;
            AdicionarRecorteAtuacao(command, senado, ano, indicador);
            using var reader = command.ExecuteReader();
            var dados = new Dictionary<int, ProposicoesImportadas<DadosAtuacao>>();
            while (reader.Read())
            {
                var item = JsonSerializer.Deserialize<ProposicoesImportadas<DadosAtuacao>>(reader.GetString(1));
                if (item?.Dados?.Registros is null)
                {
                    throw new InvalidDataException("A consulta de atuação salva está vazia.");
                }

                dados.Add(reader.GetInt32(0), item);
            }

            return dados;
        }
        catch (SqliteException erro)
        {
            throw CreateStorageException("Não foi possível ler a atuação legislativa no SQLite.", erro);
        }
    }

    public void SalvarAtuacao(bool senado, int ano, IndicadorAtuacao indicador, int parlamentar,
        ProposicoesImportadas<DadosAtuacao> dados, CancellationToken cancellationToken)
    {
        try
        {
            var json = JsonSerializer.Serialize(dados);
            cancellationToken.ThrowIfCancellationRequested();
            EnsureInitialized();
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO atuacao_importacoes(casa, ano, indicador, parlamentar_id, dados_json)
                VALUES ($casa, $ano, $indicador, $parlamentar, $dados)
                ON CONFLICT(casa, ano, indicador, parlamentar_id) DO UPDATE SET dados_json = excluded.dados_json;
                """;
            AdicionarRecorteAtuacao(command, senado, ano, indicador);
            command.Parameters.AddWithValue("$parlamentar", parlamentar);
            command.Parameters.AddWithValue("$dados", json);
            command.ExecuteNonQuery();
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
        }
        catch (SqliteException erro)
        {
            throw CreateStorageException("Não foi possível salvar a atuação legislativa no SQLite.", erro);
        }
    }

    private static void AdicionarRecorteAtuacao(SqliteCommand command, bool senado, int ano, IndicadorAtuacao indicador)
    {
        command.Parameters.AddWithValue("$casa", senado ? "SF" : "CD");
        command.Parameters.AddWithValue("$ano", ano);
        command.Parameters.AddWithValue("$indicador", (int)indicador);
    }
}
