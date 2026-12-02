using System.IO;
using System.Text.Json;

using FPCGovInfo.Models;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

public sealed partial class SqliteDeputadoCache
{
    public ProposicoesImportadas<ProposicoesCamara>? LerProposicoesCamara(int ano) =>
        LerProposicoes<ProposicoesCamara>("CD", ano).GetValueOrDefault(0);

    public IReadOnlyDictionary<int, ProposicoesImportadas<ProposicaoAssinada[]>> LerProposicoesSenado(int ano) =>
        LerProposicoes<ProposicaoAssinada[]>("SF", ano);

    public void SalvarProposicoesCamara(int ano, ProposicoesImportadas<ProposicoesCamara> importacao,
        CancellationToken cancellationToken) => SalvarProposicoes("CD", ano, 0, importacao, cancellationToken);

    public void SalvarProposicoesSenado(int ano, int senador, ProposicoesImportadas<ProposicaoAssinada[]> importacao,
        CancellationToken cancellationToken) => SalvarProposicoes("SF", ano, senador, importacao, cancellationToken);

    private Dictionary<int, ProposicoesImportadas<T>> LerProposicoes<T>(string casa, int ano)
    {
        try
        {
            EnsureInitialized();
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT parlamentar_id, dados_json FROM proposicoes_importacoes WHERE casa = $casa AND ano = $ano;
                """;
            command.Parameters.AddWithValue("$casa", casa);
            command.Parameters.AddWithValue("$ano", ano);

            using var reader = command.ExecuteReader();
            var resultado = new Dictionary<int, ProposicoesImportadas<T>>();
            while (reader.Read())
            {
                var registro = JsonSerializer.Deserialize<ProposicoesImportadas<T>>(reader.GetString(1));
                if (registro is null || registro.Dados is null)
                {
                    throw new InvalidDataException("A consulta legislativa salva está vazia.");
                }

                resultado.Add(reader.GetInt32(0), registro);
            }

            return resultado;
        }
        catch (SqliteException erro)
        {
            throw CreateStorageException("Não foi possível ler as proposições no SQLite.", erro);
        }
    }

    private void SalvarProposicoes<T>(string casa, int ano, int parlamentar, ProposicoesImportadas<T> importacao,
        CancellationToken cancellationToken)
    {
        try
        {
            var dados = JsonSerializer.Serialize(importacao);
            cancellationToken.ThrowIfCancellationRequested();
            EnsureInitialized();
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO proposicoes_importacoes(casa, ano, parlamentar_id, dados_json)
                VALUES($casa, $ano, $parlamentar, $dados)
                ON CONFLICT(casa, ano, parlamentar_id) DO UPDATE SET dados_json = excluded.dados_json;
                """;
            command.Parameters.AddWithValue("$casa", casa);
            command.Parameters.AddWithValue("$ano", ano);
            command.Parameters.AddWithValue("$parlamentar", parlamentar);
            command.Parameters.AddWithValue("$dados", dados);
            command.ExecuteNonQuery();
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
        }
        catch (SqliteException erro)
        {
            throw CreateStorageException("Não foi possível salvar as proposições no SQLite.", erro);
        }
    }
}
