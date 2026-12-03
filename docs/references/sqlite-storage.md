# Contrato do armazenamento SQLite

Registro criado em 25 de novembro de 2026.

## Papel do banco

`fpcgovinfo.db` é uma projeção local da Câmara e do Senado. Os cadastros vêm das APIs legislativas, e as despesas são importadas pelo CSV anual da CEAP e pelo JSON anual da CEAPS. O banco fica em `%LocalAppData%/FPCGovInfo`.

## Tecnologia e acesso

- Provedor: `Microsoft.Data.Sqlite` 10.0.12, compatível com o alvo .NET 10.
- Acesso SQL direto atrás de `IDeputadoCache` e `ISenadoCache`. ViewModels não conhecem o provedor.
- Uma conexão curta por operação, pooling do provedor e transação única por snapshot.
- `foreign_keys = ON`, `journal_mode = WAL` e `busy_timeout = 5000`.
- SQL parametrizado para todo dado recebido da API.
- Textos opcionais nulos são normalizados para vazio na fronteira de persistência.

Foi preferido o provedor ADO.NET leve ao EF Core nesta etapa: o esquema é pequeno, as consultas precisam ser explícitas e valores `decimal` possuem limitações de tradução no provedor EF Core para SQLite. A decisão pode ser revisada quando o domínio crescer, mas modelos de UI não devem virar entidades de persistência.

## Esquema versão 7

- `deputados`: identidade da Câmara, dados correntes, marcador `is_current` e situação de consulta em `despesas_status`.
- `despesas`: relação por `deputado_id`, período, documento, fornecedor, valores e restituições.
- `ceap_importacoes`: ano, URL oficial, data em UTC, registros gravados e linhas sem ID.
- `cache_metadata`: marcas operacionais, incluindo importação do JSON legado.
- `senadores`: cadastro publicado por ano e código parlamentar, com nome, partido, UF, e-mail e foto.
- `senadores_sem_ano`: retrato legado da versão 4, preservado com a informação original. A grade usa o cadastro anual conferido pela API.
- `despesas_senado`: lançamentos identificados por `(ano, id)`, com competência, emissão, fornecedor, documento, detalhamento e reembolso em centavos. O índice cobre ano, código do senador e mês. Os lançamentos dos senadores fora do cadastro em exercício continuam disponíveis no banco.
- `ceaps_importacoes`: ano e data da coleta em UTC.
- `proposicoes_importacoes`: publicação JSON tipada independente das despesas, com data da consulta e chave `(casa, ano, parlamentar_id)`. O valor `0` identifica a carga anual da Câmara. A carga do Senado usa o código oficial do senador, inclusive para respostas vazias. O detalhe acrescenta temas, ordem e a marca `DetalheConsultado` ao registro da matéria. Publicações anteriores sem a marca entram como pendentes, sem migração do esquema.
- `atuacao_importacoes` guarda cada publicação de atuação por Casa, ano, indicador e parlamentar. O ID zero representa uma carga geral. Em desfechos do Senado, o snapshot também guarda os códigos cuja lista de assinaturas foi consultada.
- `PRAGMA user_version = 7` acrescenta a tabela de atuação. A versão 6 acrescentou proposições e a versão 5 acrescentou a chave anual ao cadastro do Senado. Cada migração preserva as tabelas anteriores.

Índices cobrem o retrato atual por nome, UF/partido, despesas por deputado/período, tipo e CNPJ/CPF do fornecedor. Isso prepara filtros e agregações futuras, mas a busca atual de 513 deputados ainda ocorre em memória; mover análises e rankings para SQL será uma etapa de produto separada.

## Dinheiro

`valorDocumento`, `valorLiquido` e `valorGlosa` são persistidos como centavos em colunas `INTEGER`. A conversão usa arredondamento explícito e overflow verificado. Não use `REAL` para indicadores financeiros nem converta para `double` na camada analítica.

`valorReembolsado` da CEAPS segue a mesma regra de centavos. A importação em uma transação substitui as linhas do exercício selecionado e atualiza apenas `ceaps_importacoes` para esse ano. Respostas vazias, cancelamento e falhas preservam os exercícios já importados.

Antes de criar rankings, defina como tratar estornos negativos, glosas, parcelas e alterações retroativas da fonte. Soma bruta não é sinônimo de eficiência.

## Snapshot e histórico

Ao gravar a lista corrente, todos os deputados ficam inicialmente não correntes e os IDs presentes são reativados por `UPSERT`. Registros ausentes deixam de aparecer na tela, mas permanecem no banco. Isso evita perda imediata e permite uma futura modelagem temporal.

Essa retenção não equivale a um histórico completo: mudanças de partido e situação ainda sobrescrevem a linha principal. Uma futura tabela de mandatos/eventos deverá ter chave temporal e proveniência da coleta.

## Quando as despesas são gravadas

- **Carregar despesas** baixa o ZIP do ano-base selecionado e lê o CSV dentro dele. A versão validada desse ano substitui os registros anteriores do mesmo ano em uma transação. Outros anos são preservados. Cancelamento, ZIP inválido e erros de leitura desfazem a tentativa.
- A grade lê o cadastro corrente, as despesas filtradas por `despesas.ano` e os metadados do mesmo exercício em `ceap_importacoes` numa única transação de leitura. Assim, os exercícios coexistem no esquema atual. A grade indica a fonte e a data quando existe importação. Um exercício sem registros mantém o cadastro disponível com os detalhes vazios. Antes da primeira importação anual, a seleção individual no exercício corrente permite consultar a API de despesas.
- Salvar o retrato dos deputados preserva os anos publicados pelo importador. Reimportar o arquivo substitui o ano inteiro, mantendo linhas distintas que compartilham o mesmo documento.
- A importação vincula `ideCadastro` ao ID da API. Linhas sem ID são contadas no relatório. IDs válidos ausentes da lista corrente são armazenados como não correntes. O campo de CPF do próprio parlamentar no CSV não é copiado.
- Valores de documento, líquido, glosa e restituição seguem o arquivo. Glosa em branco é exibida como zero e restituição em branco permanece ausente. A data e o valor de restituição são preservados em campos próprios, sem recalcular o líquido.
- O total líquido anual soma `valor_liquido_centavos` por `despesas.ano` na mesma leitura dos metadados da importação. Inclui todos os deputados com registros, inclusive os fora do cadastro corrente. Linhas sem ID ficam fora da soma assim como da tabela `despesas`. A presença de metadados da CEAP distingue um total de R$ 0,00 de um ano que aguarda importação.

Em 26/11/2026, os 127.479 registros de 2026 no SQLite da carga de 25/11 somavam R$ 158.221.821,65. O ZIP mais recente consultado, de 26/11, somava R$ 163.483.520,13 nas linhas com ID e R$ 947.867,74 nas linhas sem ID. O portal mostrava R$ 202.876.976,45 para a legislatura 57. Esses valores registram o recorte e a data observados. A regra exata do consolidado do portal permanece sem confirmação. [Resumo de gastos da Câmara](https://www.camara.leg.br/transparencia/gastos-parlamentares/), [CSV oficial de 2026](https://www.camara.leg.br/cotas/Ano-2026.csv.zip)

## Comprovantes de exercícios encerrados

Cada lançamento preserva a URL fornecida em `urlDocumento` no CSV. O visualizador carrega o arquivo hospedado pela Câmara ao abrir a despesa. A persistência local guarda o link, e a consulta ao arquivo depende da disponibilidade do endereço oficial. O seletor de exercício usa o cadastro corrente, portanto despesas de ex-deputados podem permanecer no SQLite sem aparecer na grade.

Em 26/11/2026, um comprovante público de junho de 2024 retornou HTTP 200 com conteúdo PDF no portal da Câmara. A virada do exercício é compatível com a consulta a documentos de anos anteriores. A publicação é prevista pelo art. 18 do Ato da Mesa nº 43/2009, com as ressalvas legais de sigilo. A norma consultada não estabelece um prazo mínimo de funcionamento de cada URL. [Dicionário da CEAP](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html) · [Ato da Mesa nº 43/2009](https://www2.camara.leg.br/legin/int/atomes/2009/atodamesa-43-21-maio-2009-588364-normaatualizada-cd-mesa.html)

## Situação das consultas

| Valor | Rótulo no grid | Significado |
|---|---|---|
| 0 | Pendente | Situação desconhecida ou consulta ainda por fazer |
| 1 | Com dados | Há despesas carregadas |
| 2 | Sem registros | Nenhuma linha associada ao ID no ano importado. No fluxo legado, a API devolveu uma lista vazia |
| 3 | Falha na consulta | A última tentativa terminou com erro |

O filtro **Só falhas de despesas** mostra apenas o estado 3. Depois de uma consulta bem-sucedida, a indicação de falha é removida. Cancelamento e pausa global por HTTP 429 preservam o estado anterior dos itens interrompidos.

A versão 1 armazenava o total de falhas apenas na interface. Para bancos dessa versão, a ausência de linhas deixa a situação como pendente até uma nova consulta. O estado local representa o resultado da consulta anterior e pode ficar desatualizado.

Uma atualização anual pode mudar qualquer situação de despesa. Veja o [diagnóstico do contrato da API](camara-api-contracts.md#respostas-vazias-e-arquivo-anual).

## Migração do JSON

Se `deputados-cache.json` existir e a marca `legacy_json_import` ainda não existir, seu conteúdo é importado. Após sucesso, a marca impede reimportação. O JSON não é apagado nem renomeado; permanece como backup legado.

Importação repetida após interrupção é idempotente: deputados usam `UPSERT` e despesas do parlamentar são substituídas dentro de transação.

## Fontes técnicas

- [Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/)
- [Transações no Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/transactions)
- [Limitações do provedor EF Core SQLite](https://learn.microsoft.com/ef/core/providers/sqlite/limitations)
