# Temas de proposições do Senado

## Entrega

- A consulta de detalhe é automática para o recorte do senador selecionado, com cancelamento, progresso e retomada. O painel distingue temas ausentes de detalhes pendentes e grava os resultados em lotes no SQLite.
- O resumo da API do Senado não fornece `classificacoes`. O detalhe oficial fornece temas estruturados e ordem de assinatura quando publicados. [Contrato e exemplo](../../references/proposicoes.md#senado).

## Verificação

- Em uma cópia SQLite anterior à mudança, o painel consultou os detalhes dos 11 PLs de Ana Paula Lobato no recorte de 2026. A seleção inicial fez 11 consultas de detalhe, e a reabertura reproduziu as 11 linhas com detalhe sem chamadas adicionais. O PL 3053/2026 exibiu Ciência, Tecnologia e Informática, Telefonia e Internet e Família e Sucessões.
- O teste STA da janela principal cobre filtro PL, consulta automática de temas e ordem, cache de resultados, indicação para detalhe pendente, retomada após falha e ausência de classificação pela fonte.
