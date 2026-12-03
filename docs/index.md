# Base de conhecimento

Este diretório é o sistema de registro do FPCGovInfo. `AGENTS.md` aponta para cá; decisões duráveis devem ser registradas aqui e verificadas junto do código.

## Produto e engenharia

- [Apresentação pública](../README.md) e [galeria de capturas](../Site/README.md).
- [Produto](PRODUCT.md): usuários, fluxos e limites funcionais.
- [Arquitetura](ARCHITECTURE.md): componentes, dados e dependências permitidas.
- [Confiabilidade](RELIABILITY.md): falhas esperadas e recuperação.
- [Segurança](SECURITY.md): fronteiras de confiança e controles.
- [Qualidade](QUALITY_SCORE.md): avaliação e lacunas atuais.
- [Contratos da API da Câmara](references/camara-api-contracts.md): paginação e formatos observados.
- [Fontes e contratos observados do Senado](references/senado-dados-abertos.md): cadastro, despesas, comprovantes e atividade legislativa.
- [Processo legislativo](references/processo-legislativo.md): iniciativa, apoio técnico, tramitação e fontes usadas na Ajuda.
- [Proposições com assinatura](references/proposicoes.md): fontes oficiais, junção dos arquivos, contagem e limites de cobertura.
- [Indicadores de atuação legislativa](references/atuacao-legislativa.md): contratos de relatorias, pareceres, comissões, votos, frequência e desfechos.
- [Armazenamento SQLite](references/sqlite-storage.md): esquema, precisão, migração e limites.

## Decisões e execução

- [Princípios de engenharia](design-docs/core-beliefs.md)
- [Índice de decisões](design-docs/index.md)
- [Como usar planos](exec-plans/README.md)
- [Dívida técnica](exec-plans/tech-debt-tracker.md)
- [Aplicação inicial do harness](exec-plans/completed/2026-11-24-harness-engineering.md)
- [Migração MVVM e paginação](exec-plans/completed/2026-11-25-mvvm-pagination.md)
- [Migração do cache para SQLite](exec-plans/completed/2026-11-25-sqlite-storage.md)
- [Situação da consulta de despesas](exec-plans/completed/2026-11-25-expense-query-status.md)
- [Importação anual de despesas da CEAP](exec-plans/completed/2026-11-25-ceap-annual-import.md)
- [Interface escura do FPCGovInfo](exec-plans/completed/2026-11-25-dark-interface.md)
- [Painel de gráficos de despesas](exec-plans/completed/2026-11-25-expense-charts.md)
- [Comparação de gastos por partido e deputado](exec-plans/completed/2026-11-26-comparacao-gastos-partido-deputado.md)
- [Detalhamento dos resultados de despesas](exec-plans/completed/2026-11-26-detalhamento-resultados-despesas.md)
- [Visualizador de comprovantes](exec-plans/completed/2026-11-26-visualizador-comprovantes.md)
- [Cota-base mensal e ajuda do aplicativo](exec-plans/completed/2026-11-26-cota-base-ajuda.md)
- [Seleção de ano-base das despesas](exec-plans/completed/2026-11-26-ano-base-despesas.md)
- [Aba de senadores](exec-plans/completed/2026-11-27-aba-senadores.md)
- [Guia visual do processo legislativo](exec-plans/completed/2026-11-27-guia-processo-legislativo.md)
- [Ícone na barra de tarefas](exec-plans/completed/2026-11-27-icone-barra-de-tarefas.md)
- [Gráficos de despesas do Senado](exec-plans/completed/2026-11-28-graficos-ceaps.md)
- [Mapa de despesas do Brasil](exec-plans/completed/2026-11-28-mapa-despesas.md)
- [Indicadores de atuação legislativa](exec-plans/completed/2026-12-02-indicadores-atuacao-legislativa.md)
- [Carga geral da atuação legislativa](exec-plans/completed/2026-12-03-carga-geral-atuacao-legislativa.md)
