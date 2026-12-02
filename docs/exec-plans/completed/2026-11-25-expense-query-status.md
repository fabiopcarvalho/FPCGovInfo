# Situação da consulta de despesas

## Objetivo e critérios

Exibir uma situação de consulta por deputado e permitir mostrar apenas as falhas. Consulta vazia, consulta com erro, situação pendente e registros carregados têm significados distintos. Uma tentativa posterior bem-sucedida remove a indicação de falha.

## Implementação

- [x] Registrar o resultado por deputado na seleção e na carga em massa.
- [x] Exibir a coluna e o filtro no grid.
- [x] Migrar o SQLite para a versão 2 preservando as despesas existentes.
- [x] Testar atualização de estado, filtro, migração e retenção entre sessões.

## Dados existentes

A versão 1 só preserva as linhas de despesa e não indica quais consultas falharam. Na migração, deputados com linhas locais recebem a situação `ComDados`. Os demais começam como `Pendente`. O estado será confirmado nas próximas consultas.

Cancelamento e pausa global por HTTP 429 preservam o estado anterior dos itens interrompidos. A gravação da carga em massa continua transacional.

## Validação

`scripts/verify.ps1` aprovou as invariantes, a formatação, o build Release sem avisos e os 31 testes. A migração foi testada em um banco temporário de versão 1 com despesas existentes. O SQLite em uso será migrado na próxima abertura da versão atualizada.
