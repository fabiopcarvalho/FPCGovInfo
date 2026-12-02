using FPCGovInfo.Models;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

public sealed partial class SqliteDeputadoCache
{
    private static void ReplaceDespesas(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Deputado deputado,
        HashSet<int> importedYears)
    {
        var expenses = deputado.Despesas.Where(item => !importedYears.Contains(item.Ano));
        using var delete = connection.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = """
            DELETE FROM despesas
            WHERE deputado_id = $id AND ano = $ano;
            """;
        delete.Parameters.AddWithValue("$id", deputado.Id);
        var yearParameter = delete.Parameters.Add("$ano", SqliteType.Integer);
        using var insert = PrepareExpenseInsert(connection, transaction);
        foreach (var year in expenses.GroupBy(despesa => despesa.Ano))
        {
            yearParameter.Value = year.Key;
            delete.ExecuteNonQuery();
            foreach (var despesa in year)
            {
                WriteExpense(insert, deputado.Id, despesa);
            }
        }
    }

    private static SqliteCommand PrepareExpenseInsert(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO despesas (
                deputado_id, ano, mes, tipo_despesa, cod_documento,
                tipo_documento, cod_tipo_documento, data_documento,
                num_documento, valor_documento_centavos, url_documento,
                nome_fornecedor, cnpj_cpf_fornecedor, valor_liquido_centavos,
                valor_glosa_centavos, num_ressarcimento, cod_lote, parcela,
                valor_restituicao_centavos, data_pagamento_restituicao)
            VALUES (
                $deputadoId, $ano, $mes, $tipoDespesa, $codDocumento,
                $tipoDocumento, $codTipoDocumento, $dataDocumento,
                $numDocumento, $valorDocumento, $urlDocumento,
                $nomeFornecedor, $cnpjCpfFornecedor, $valorLiquido,
                $valorGlosa, $numRessarcimento, $codLote, $parcela, $valorRestituicao, $dataRestituicao);
            """;
        command.Parameters.AddWithValue("$deputadoId", DBNull.Value);
        command.Parameters.AddWithValue("$ano", DBNull.Value);
        command.Parameters.AddWithValue("$mes", DBNull.Value);
        command.Parameters.AddWithValue("$tipoDespesa", DBNull.Value);
        command.Parameters.AddWithValue("$codDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$tipoDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$codTipoDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$dataDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$numDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$valorDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$urlDocumento", DBNull.Value);
        command.Parameters.AddWithValue("$nomeFornecedor", DBNull.Value);
        command.Parameters.AddWithValue("$cnpjCpfFornecedor", DBNull.Value);
        command.Parameters.AddWithValue("$valorLiquido", DBNull.Value);
        command.Parameters.AddWithValue("$valorGlosa", DBNull.Value);
        command.Parameters.AddWithValue("$numRessarcimento", DBNull.Value);
        command.Parameters.AddWithValue("$codLote", DBNull.Value);
        command.Parameters.AddWithValue("$parcela", DBNull.Value);
        command.Parameters.AddWithValue("$valorRestituicao", DBNull.Value);
        command.Parameters.AddWithValue("$dataRestituicao", DBNull.Value);
        command.Prepare();
        return command;
    }

    private static void WriteExpense(SqliteCommand command, int id, Despesa despesa)
    {
        var parameters = command.Parameters;
        parameters[0].Value = id;
        parameters[1].Value = despesa.Ano;
        parameters[2].Value = despesa.Mes;
        parameters[3].Value = DbText(despesa.TipoDespesa);
        parameters[4].Value = DbText(despesa.CodDocumento);
        parameters[5].Value = DbText(despesa.TipoDocumento);
        parameters[6].Value = despesa.CodTipoDocumento;
        parameters[7].Value = DbText(despesa.DataDocumento);
        parameters[8].Value = DbText(despesa.NumDocumento);
        parameters[9].Value = ToCents(despesa.ValorDocumento);
        parameters[10].Value = DbText(despesa.UrlDocumento);
        parameters[11].Value = DbText(despesa.NomeFornecedor);
        parameters[12].Value = DbText(despesa.CnpjCpfFornecedor);
        parameters[13].Value = ToCents(despesa.ValorLiquido);
        parameters[14].Value = ToCents(despesa.ValorGlosa);
        parameters[15].Value = DbText(despesa.NumRessarcimento);
        parameters[16].Value = despesa.CodLote;
        parameters[17].Value = despesa.Parcela;
        parameters[18].Value = despesa.ValorRestituicao is { } valor ? ToCents(valor) : DBNull.Value;
        parameters[19].Value = DbText(despesa.DataPagamentoRestituicao);
        command.ExecuteNonQuery();
    }
}
