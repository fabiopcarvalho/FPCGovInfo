# Painel de gráficos de despesas

## Objetivo

Substituir o gráfico único com centenas de barras por visões para comparar totais, analisar a composição e localizar despesas acima de um limite mensal.

## Entrega

- [x] Criar agregações por partido, categoria, mês e deputado por mês sobre as despesas carregadas.
- [x] Implementar menu de gráficos, filtros por partido, ano, mês e categoria, e uma tabela para os resultados do recorte.
- [x] Mostrar valores em reais, limitar a densidade visual e tratar recortes vazios e limites inválidos.
- [x] Verificar a janela WPF, os cálculos e os vínculos. Executar o harness.

## Critérios

Os filtros se aplicam às quatro visões. O comparativo por partido permite alternar entre os maiores e menores totais, e a composição permite pizza por categoria ou partido. O gráfico por mês apresenta totais líquidos. O limite estrito é aplicado por deputado e por mês depois da soma dos registros filtrados.

## Fonte e decisões

O painel usa os dados já carregados no aplicativo. Os partidos são os do cadastro atual, e os totais usam o valor líquido com o sinal da fonte. A rubrica oficial de combustível também cobre lubrificantes. O atalho **Viagens** agrupa passagens e hospedagem a partir dos rótulos encontrados no CSV, e todas as rubricas originais continuam acessíveis. [Campos oficiais da CEAP](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html)

As barras têm escala com origem incluída e o comparativo exibe até dez partidos na ordem selecionada. A pizza usa os totais positivos para calcular percentuais e apresenta até oito fatias, agrupando as menores quando necessário. A tabela mantém os totais com seus sinais e o resultado completo do recorte.

## Resultado verificado

A prévia WPF com dados sintéticos mostrou as quatro visões. O filtro de combustíveis permaneceu ativo ao alternar entre limite mensal, evolução e pizza. Os 44 testes do harness passaram e o build Release terminou sem avisos.
