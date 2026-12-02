# Migração do cache para SQLite

## Objetivo

Substituir o arquivo JSON usado em produção por um banco SQLite normalizado, mantendo a API da Câmara como fonte oficial e preservando automaticamente o cache legado do usuário.

## Contexto

O JSON atual serializa novamente o grafo completo de deputados e despesas em cada carga. Isso é suficiente para protótipo, mas não oferece índices, consultas relacionais, agregações incrementais, controle de esquema ou uma base segura para proposições, votações e Senado.

## Decisões

- Usar `Microsoft.Data.Sqlite` diretamente, sem acoplar modelos e ViewModels a um ORM.
- Manter `IDeputadoCache` como fronteira nesta etapa; a API local continua sendo cache/projeção, não sistema de registro.
- Armazenar valores monetários em centavos (`INTEGER`) para preservar precisão.
- Usar transações, chaves estrangeiras, WAL, timeout de contenção e índices para deputado, período, tipo e fornecedor.
- Marcar deputados correntes em vez de apagar registros que possam ser úteis ao histórico.
- Importar `deputados-cache.json` uma única vez. O arquivo permanece como backup legado e deixa de ser lido após a marca de migração.

## Critérios de aceitação

- O aplicativo usa `%LocalAppData%/FPCGovInfo/fpcgovinfo.db` no startup.
- Deputados e despesas sobrevivem ao fechamento com valores monetários exatos.
- Um segundo snapshot atualiza dados sem duplicar despesas.
- Cache JSON existente é importado uma vez de forma idempotente.
- Banco possui índices verificáveis e integridade referencial ativa.
- Build Release, análise, testes e smoke test WPF passam sem avisos.

## Etapas

- [x] Estudar o formato atual e escolher o provedor.
- [x] Criar esquema, persistência e importação legada.
- [x] Trocar a raiz de composição para SQLite.
- [x] Adicionar testes de round-trip, atualização e migração.
- [x] Atualizar arquitetura, confiabilidade e dívida técnica.
- [x] Executar o harness completo e registrar o resultado.

## Riscos e mitigação

- Corrupção ou interrupção durante gravação: transação atômica e WAL.
- Perda do JSON anterior: mantê-lo intacto como backup após importação.
- Arredondamento monetário: conversão decimal-centavos com checagem de overflow.
- Bloqueio do arquivo: timeout de cinco segundos e erro visível pela fronteira de cache.
- Evolução do esquema: `PRAGMA user_version` e migrações explícitas por versão.

## Validação

Concluída em 25 de novembro de 2026:

- invariantes arquiteturais e links da documentação aprovados;
- restore em modo bloqueado aprovado, incluindo auditoria NuGet;
- formatação aprovada;
- build Release com 0 avisos e 0 erros;
- 21/21 testes aprovados, incluindo 5 cenários SQLite e o smoke test WPF. O round-trip também cobre textos opcionais nulos.

## Resultado observado

O aplicativo passou a compor `SqliteDeputadoCache`, persiste o retrato atualizado no startup e importa o JSON anterior uma única vez sem apagá-lo. O banco mantém parlamentares que deixaram o retrato atual com `is_current = 0`, substitui despesas do mesmo deputado sem duplicação e preserva valores negativos e positivos em centavos exatos.
