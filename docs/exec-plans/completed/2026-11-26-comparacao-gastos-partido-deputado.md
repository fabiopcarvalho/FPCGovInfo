# Comparação de gastos por partido e deputado

**Estado concluído em 26 de novembro de 2026.**

## Objetivo e contexto

Permitir que os quatro gráficos comparem partidos ou deputados com o mesmo seletor e um corte sugerido para a categoria e o período escolhidos. Antes da mudança, cada visão controlava seu agrupamento separadamente, e apenas a contagem mensal oferecia um corte em reais.

A análise já usa as despesas carregadas, pré-agregadas por deputado, mês de competência e rubrica. Essa base permite sugerir um corte local, sem consultar fontes externas, e mantém os valores líquidos com o sinal da fonte.

## Interface entregue

```text
Gráficos             Ano [2026]   Mês [Todos]   Partido [Todos]   Categoria [Combustíveis]
                     Agrupar por  [ Partido | Deputado ✓ ]
Ranking              Valor mínimo no período (R$) [ 12.340,50 ]  [Usar sugestão]
Composição em pizza  Sugerido · 10 de 87 deputados com registros · Digite 0 para mostrar todos
Evolução mensal
Limite mensal        [ Gráfico da visão selecionada ]
                     [ Resultados da visão selecionada ]
```

- O menu mantém quatro visões. **Partido** é o agrupamento inicial. Os filtros de ano, mês, partido e categoria continuam disponíveis nas duas formas de agrupar. Em **Deputado**, o filtro de partido permite comparar apenas integrantes da mesma bancada. A seleção dos deputados decorre dos filtros e do corte.
- O corte inicia em **Sugerido**. O usuário pode digitar um valor no campo para entrar no modo manual ou acionar **Usar sugestão** para voltar ao automático. O campo deixa explícito quando o corte se aplica ao período e quando se aplica a cada mês.
- A sugestão recalcula quando muda a categoria, o período, o filtro de partido, o tipo de agrupamento, a base do corte ou a métrica do ranking. O valor manual permanece ao mudar os filtros do recorte. Trocar entre partido e deputado ou entre corte por período e mensal volta ao sugerido. **Limpar filtros** restaura os padrões.
- O resumo informa quantos grupos passaram em relação ao total com registros no recorte. O campo aceita valores em reais no formato brasileiro e sinaliza entradas inválidas. Um corte válido com resultado vazio mantém os filtros disponíveis para ajuste.

## O que cada gráfico mostra

| Visão | Agrupamento por partido ou deputado | Regra do corte |
|---|---|---|
| Ranking | Uma barra e uma linha da tabela por grupo, ordenadas pelo valor. Em Partido, **Média por deputado** permanece disponível e começa ativa. Em Deputado, a métrica é o total líquido individual. | Valor exibido no período. Quando a média está ativa, usa a média por deputado da bancada atual. |
| Composição em pizza | Participação de cada partido ou deputado no total líquido positivo do recorte filtrado. Uma opção **Fatias por categoria** preserva a leitura por rubrica, usando as despesas dos grupos selecionados. A tabela mantém os totais com sinal. | Total líquido do grupo no período, antes de montar as fatias. |
| Evolução mensal | Um conjunto fixo de partidos ou deputados ao longo dos meses. Cada série mostra o total líquido mensal do grupo. Meses em que o grupo não tem registros ficam sem barra. | Total líquido acumulado no período selecionado. Uma vez incluído, o grupo aparece em todos os meses em que tem registros, mesmo com um mês abaixo do corte. |
| Limite mensal | Uma barra por mês com a quantidade de partidos ou deputados que passaram no corte. A tabela mostra nome, mês, registros e total líquido de cada grupo que passou. | Com valor manual positivo, mantém a regra estrita **acima de** aplicada ao total de cada grupo em cada mês. No automático, classifica os grupos pelo maior total mensal e conta as competências que atingem o corte sugerido dos grupos selecionados. |

## Como o corte é sugerido

1. Aplicar ano, mês, partido e categoria aos registros e só então calcular o valor de cada grupo. Identificar deputados pelo ID e exibir nome e sigla para facilitar a identificação de homônimos.
2. No modo sugerido, selecionar até dez grupos com maior valor usando a métrica da visão. Exibir o valor do décimo como referência quando houver mais de dez candidatos. No **Limite mensal**, comparar o maior total de um mês de cada grupo e manter o teto de dez grupos distintos no período.
3. Desempatar de forma estável pelo nome e pelo ID do deputado ou pela sigla do partido. Quando houver empate no corte, indicar que a seleção automática continua limitada a dez. Se houver até dez candidatos, mostrar todos, incluir todos os seus meses com registros na visão mensal e informar a cobertura. Se o décimo valor for zero ou negativo, apresentar a referência como informação do modo sugerido e manter o ranking com sinal.
4. Um valor manual positivo é um piso em reais. Ranking, pizza e evolução incluem quem atinge o piso. O **Limite mensal** preserva a comparação estrita indicada pelo rótulo **Valor a superar no mês**. A opção existente de ver menores valores no ranking inverte a seleção automática e a ordem da tabela. Se o corte é manual, ela muda a ordem dos resultados que passam no piso.
5. Digitar `0` remove o corte e o teto de dez, incluindo todos os grupos com registros no recorte, inclusive totais zerados ou negativos. Com muitos resultados, a tabela contém todos. Ranking e evolução deixam navegar pelos grupos em páginas de até dez. Quando a pizza tiver mais de dez totais positivos, os nove maiores ganham fatias próprias e os positivos restantes entram em **Demais**, com os nomes disponíveis na tabela. As porcentagens usam os totais positivos da opção de fatias ativa, calculados sobre as despesas dos grupos que passaram no corte.

## Etapas e verificação

- [x] Unificar a consulta no serviço com agrupamento, corte automático ou manual e a métrica de cada visão. A consulta usa a projeção em `decimal` já carregada.
- [x] Unificar os controles na ViewModel e na janela WPF. Os rótulos longos são resumidos no gráfico, com o nome completo no tooltip. Homônimos na mesma bancada incluem o ID no rótulo.
- [x] Verificar os dois agrupamentos e os quatro gráficos. Os testes cobrem filtros, empates, totais com sinal, piso manual, `0`, meses sem registros e comparação estrita mensal. A amostra de 513 deputados e 12 meses verificou 6.156 linhas mensais e 52 páginas de gráfico.
- [x] Validar a janela WPF com dados sintéticos, incluindo atualização do corte, controles alcançáveis pelo teclado, a legenda e os botões de página. `./scripts/verify.ps1` aprovou os 59 testes e a compilação Release sem avisos.
