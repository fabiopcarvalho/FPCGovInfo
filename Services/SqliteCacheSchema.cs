using System.Globalization;
using System.IO;

using Microsoft.Data.Sqlite;

namespace FPCGovInfo.Services;

internal static class SqliteCacheSchema
{
    public const int CurrentVersion = 7;

    public static void Initialize(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        Execute(connection, "PRAGMA foreign_keys = ON;");
        Execute(connection, "PRAGMA busy_timeout = 5000;");
        Execute(connection, "PRAGMA journal_mode = WAL;");

        using var transaction = connection.BeginTransaction();
        var version = ReadVersion(connection, transaction);
        if (version > CurrentVersion)
        {
            throw new InvalidDataException(
                $"O banco local usa o esquema {version}, mas esta versão do aplicativo suporta até {CurrentVersion}.");
        }

        if (version == 0)
        {
            CreateVersion1(connection, transaction);
        }

        if (version < 2)
        {
            Execute(connection, """
                ALTER TABLE deputados ADD COLUMN despesas_status INTEGER NOT NULL DEFAULT 0
                    CHECK (despesas_status IN (0, 1, 2, 3));
                UPDATE deputados SET despesas_status = 1
                WHERE EXISTS (SELECT 1 FROM despesas WHERE deputado_id = deputados.id);
                PRAGMA user_version = 2;
                """, transaction);
        }

        if (version < 3)
        {
            Execute(connection, """
                ALTER TABLE despesas ADD COLUMN valor_restituicao_centavos INTEGER;
                ALTER TABLE despesas ADD COLUMN data_pagamento_restituicao TEXT NOT NULL DEFAULT '';
                CREATE TABLE ceap_importacoes (
                    ano INTEGER PRIMARY KEY,
                    fonte_url TEXT NOT NULL,
                    importado_em_utc TEXT NOT NULL,
                    registros INTEGER NOT NULL,
                    sem_id INTEGER NOT NULL
                );
                PRAGMA user_version = 3;
                """, transaction);
        }

        if (version < 4)
        {
            Execute(connection, """
                CREATE TABLE senadores (
                    codigo INTEGER PRIMARY KEY, nome TEXT NOT NULL, partido TEXT NOT NULL,
                    uf TEXT NOT NULL, email TEXT NOT NULL, foto TEXT NOT NULL
                );
                CREATE TABLE despesas_senado (
                    ano INTEGER NOT NULL, id INTEGER NOT NULL, codigo_senador INTEGER NOT NULL,
                    mes INTEGER NOT NULL CHECK (mes BETWEEN 1 AND 12), categoria TEXT NOT NULL,
                    emissao TEXT, fornecedor TEXT NOT NULL, cpf_cnpj TEXT NOT NULL, documento TEXT NOT NULL,
                    detalhamento TEXT NOT NULL, valor_reembolsado_centavos INTEGER NOT NULL,
                    PRIMARY KEY (ano, id)
                );
                CREATE INDEX ix_despesas_senado_competencia ON despesas_senado(ano, codigo_senador, mes DESC);
                CREATE TABLE ceaps_importacoes (
                    ano INTEGER PRIMARY KEY, importado_em_utc TEXT NOT NULL
                );
                PRAGMA user_version = 4;
                """, transaction);
        }

        if (version < 5)
        {
            Execute(connection, """
                ALTER TABLE senadores RENAME TO senadores_sem_ano;
                CREATE TABLE senadores (
                    ano INTEGER NOT NULL, codigo INTEGER NOT NULL, nome TEXT NOT NULL, partido TEXT NOT NULL,
                    uf TEXT NOT NULL, email TEXT NOT NULL, foto TEXT NOT NULL,
                    PRIMARY KEY (ano, codigo)
                );
                PRAGMA user_version = 5;
                """, transaction);
        }

        if (version < 6)
        {
            Execute(connection, """
                CREATE TABLE proposicoes_importacoes (
                    casa TEXT NOT NULL CHECK (casa IN ('CD', 'SF')),
                    ano INTEGER NOT NULL,
                    parlamentar_id INTEGER NOT NULL,
                    dados_json TEXT NOT NULL,
                    PRIMARY KEY (casa, ano, parlamentar_id)
                );
                PRAGMA user_version = 6;
                """, transaction);
        }

        if (version < 7)
        {
            Execute(connection, """
                CREATE TABLE atuacao_importacoes (
                    casa TEXT NOT NULL CHECK (casa IN ('CD', 'SF')),
                    ano INTEGER NOT NULL,
                    indicador INTEGER NOT NULL,
                    parlamentar_id INTEGER NOT NULL,
                    dados_json TEXT NOT NULL,
                    PRIMARY KEY (casa, ano, indicador, parlamentar_id)
                );
                PRAGMA user_version = 7;
                """, transaction);
        }

        transaction.Commit();
    }

    private static void CreateVersion1(SqliteConnection connection, SqliteTransaction transaction)
    {
        Execute(connection, """
            CREATE TABLE IF NOT EXISTS cache_metadata (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS deputados (
                id INTEGER PRIMARY KEY,
                uri TEXT NOT NULL,
                nome TEXT NOT NULL,
                sigla_partido TEXT NOT NULL,
                uri_partido TEXT NOT NULL,
                sigla_uf TEXT NOT NULL,
                id_legislatura INTEGER NOT NULL,
                url_foto TEXT NOT NULL,
                email TEXT NOT NULL,
                is_current INTEGER NOT NULL DEFAULT 1 CHECK (is_current IN (0, 1)),
                updated_at_utc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS despesas (
                id INTEGER PRIMARY KEY,
                deputado_id INTEGER NOT NULL,
                ano INTEGER NOT NULL,
                mes INTEGER NOT NULL,
                tipo_despesa TEXT NOT NULL,
                cod_documento TEXT NOT NULL,
                tipo_documento TEXT NOT NULL,
                cod_tipo_documento INTEGER NOT NULL,
                data_documento TEXT NOT NULL,
                num_documento TEXT NOT NULL,
                valor_documento_centavos INTEGER NOT NULL,
                url_documento TEXT NOT NULL,
                nome_fornecedor TEXT NOT NULL,
                cnpj_cpf_fornecedor TEXT NOT NULL,
                valor_liquido_centavos INTEGER NOT NULL,
                valor_glosa_centavos INTEGER NOT NULL,
                num_ressarcimento TEXT NOT NULL,
                cod_lote INTEGER NOT NULL,
                parcela INTEGER NOT NULL,
                FOREIGN KEY (deputado_id) REFERENCES deputados(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS ix_deputados_current_nome
                ON deputados(is_current, nome COLLATE NOCASE);
            CREATE INDEX IF NOT EXISTS ix_deputados_uf_partido
                ON deputados(sigla_uf, sigla_partido);
            CREATE INDEX IF NOT EXISTS ix_despesas_deputado_periodo
                ON despesas(deputado_id, ano DESC, mes DESC);
            CREATE INDEX IF NOT EXISTS ix_despesas_tipo
                ON despesas(tipo_despesa);
            CREATE INDEX IF NOT EXISTS ix_despesas_fornecedor
                ON despesas(cnpj_cpf_fornecedor);
            """, transaction);
    }

    private static int ReadVersion(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void Execute(
        SqliteConnection connection,
        string commandText,
        SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = commandText;
        command.ExecuteNonQuery();
    }
}
