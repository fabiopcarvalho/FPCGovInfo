# Importação anual de despesas da Câmara

## Objetivo

Usar o arquivo oficial da CEAP como fonte principal da carga em massa de despesas, começando pelo ano de 2026. A lista de deputados continua vindo da API. O SQLite serve à consulta local do grid, dos filtros e dos gráficos.

## Fonte e motivo

A Câmara publica o conjunto de despesas de cada ano em CSV, JSON e outros formatos. O primeiro importador usará o [CSV oficial de 2026 compactado em ZIP](https://www.camara.leg.br/cotas/Ano-2026.csv.zip). É o formato já conferido no diagnóstico e permite ler registros em sequência. O JSON anual é outro formato oficial. O JSON legado do aplicativo foi gerado de consultas da API e tem outra finalidade.

A conferência encontrou registros no CSV para todos os 229 IDs pendentes no SQLite. A consulta individual havia retornado listas vazias na amostra, inclusive com ano explícito. Veja [contrato e diagnóstico](../../references/camara-api-contracts.md#respostas-vazias-e-arquivo-anual) e [TD-013](../tech-debt-tracker.md).

## Entrega

- [x] Baixar o ZIP por ano e ler o CSV com cabeçalho, campos entre aspas e validação de ano, identificadores e valores.
- [x] Mapear os campos da CEAP separadamente dos DTOs da API. Vincular por `ideCadastro`, manter o sinal informado pelo arquivo e preservar glosa e restituição. Contabilizar à parte as linhas sem ID.
- [x] Publicar o ano por substituição em uma transação do SQLite. Os registros anteriores ficam visíveis até o commit. Falha na leitura ou cancelamento fazem rollback. Outros anos permanecem armazenados.
- [x] Registrar fonte, ano, data de coleta e contagens. Exibir o ano importado e a cobertura no grid.
- [x] Ligar o importador a **Carregar despesas**. A interface baixa o ZIP automaticamente ao clicar e usa o ano civil atual. O serviço aceita um ano como argumento para futura seleção de histórico.

## Critérios de aceitação

A mesma versão do arquivo pode ser carregada duas vezes com as mesmas contagens e totais. Uma importação incompleta deixa disponível o conjunto anterior. Uma consulta anual no aplicativo consegue identificar a fonte e a data de atualização. Os campos usados pelo grid e pelos gráficos foram conferidos contra a [documentação oficial da CEAP](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html).

## Resultado verificado

Em 25/11/2026, o ZIP oficial de 2026 importou **127.479** registros atribuídos por ID em um SQLite temporário. O relatório separou **606** linhas sem ID. O cruzamento com os IDs correntes do cache local teve cobertura de **512 de 513**. `PRAGMA quick_check` retornou `ok`.

Os testes com ZIP simulado cobrem reimportação, preservação de outros anos, valores negativos, glosa vazia, restituição, recuperação após arquivo inválido e o comando da interface. O harness passou com 34 testes e build Release sem avisos.
