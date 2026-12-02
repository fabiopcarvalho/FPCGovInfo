# Detalhamento dos resultados de despesas

**Estado concluído em 26 de novembro de 2026.**

## Objetivo e decisões

Abrir os lançamentos de uma linha de partido ou deputado da tabela de resultados em uma janela modal com busca, filtros locais, ordenação e total dos registros exibidos.

- O recorte parte do ano, mês e categoria da análise. Quando a linha representa um mês específico, essa competência prevalece sobre a seleção de todos os meses.
- A sigla do partido ou o ID do deputado identifica o grupo. O corte do gráfico seleciona grupos e competências. A janela lista os lançamentos que compõem o total líquido da linha, inclusive valores negativos.
- Gráfico e janela usam o mesmo conjunto de despesas carregado. O filtro local apenas refina o recorte da linha.
- A janela do partido inclui o nome e o ID de cada deputado nos lançamentos. A ordenação por coluna deve permanecer quando os filtros locais mudarem.
- As linhas agregadas de **Fatias por categoria** têm uma categoria como identidade. O comando de detalhamento de parlamentar ou partido fica indisponível nessas linhas.

## Etapas de verificação

- [x] Carregar o recorte com identidade tipada e conferir valores e contagens contra os agregados dos quatro gráficos nos dois agrupamentos.
- [x] Abrir pelo duplo clique ou pelo comando **Ver despesas**. O teste WPF verifica que o duplo clique na linha abre o recorte e que a ordenação e o total acompanham os filtros.
- [x] Atualizar o produto e a arquitetura no harness, validar com `./scripts/verify.ps1` e arquivar o plano.
