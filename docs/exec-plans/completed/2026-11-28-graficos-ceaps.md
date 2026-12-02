# Gráficos de despesas do Senado

**Entregue em 28 de novembro de 2026.**

## Objetivo e dados disponíveis

Dar aos senadores as quatro visões já usadas para deputados, com a opção **Senadores → Abrir gráficos** no menu lateral e o ano-base selecionado. A fonte do Senado é a CEAPS oficial já importada no SQLite. Cada registro tem código do senador, ano e mês de competência, categoria oficial e valor de reembolso com sinal. O cadastro oficial do mesmo ano fornece nome, partido e UF. Valores e campos dos comprovantes continuam sendo os da fonte correspondente. [Fontes e contratos do Senado](../../references/senado-dados-abertos.md).

Na base local conferida, o cadastro de 2026 tem 81 pessoas e 13 siglas. A CEAPS de janeiro a novembro tem 17.388 lançamentos e R$ 28.671.222,51 líquidos, com 58 valores negativos e 66 lançamentos sem rubrica. O cruzamento por ano e código vincula 16.506 lançamentos a 80 pessoas do cadastro, somando R$ 27.169.395,43. Fora do cadastro daquele ano ficam 882 lançamentos de 11 códigos, somando R$ 1.501.827,08. São valores da importação local, sujeitos a mudança em futuras cargas.

## Interface e regras

| Visão | Comportamento no Senado |
| --- | --- |
| **Ranking** | Ordenar o reembolso líquido por partido ou senador. Em **Partido**, **Média por senador** inicia ativa e divide o total pelo número de integrantes de cada bancada no cadastro anual, incluindo os que não têm registro na categoria. Desmarcar mostra o total da bancada. **Menores valores primeiro** mantém a regra da Câmara. |
| **Composição em pizza** | Mostrar a participação por partido, senador ou categoria. Calcular as fatias sobre totais líquidos positivos, com agrupamento **Demais** quando necessário. A tabela preserva os totais com sinal que passaram no corte. |
| **Evolução mensal** | Comparar os reembolsos líquidos mensais do mesmo conjunto de partidos ou senadores. Selecionar os grupos pelo total do período. Uma competência sem registro para um grupo fica sem barra. |
| **Limite mensal** | Contar por mês quantos partidos ou senadores passaram no corte e listar nome, mês, total reembolsado e número de lançamentos. O cálculo usa o mês de competência. Com valor manual positivo, a comparação é estrita. O corte é um filtro escolhido na análise. A cota-base oficial é uma referência distinta. |

- Manter os filtros por ano, mês, partido e categoria, o agrupamento **Partido / Senador**, o corte automático de até dez grupos, a edição do valor e `0` para todos os grupos com registros no recorte. Preservar as regras documentadas para empate, paginação e corte por mês. No primeiro recorte, carregar o ano-base da janela principal. A lista principal e os filtros dela têm escopo próprio.
- Listar todas as rubricas oficiais encontradas no exercício e disponibilizar **Sem categoria** quando houver rubrica ausente. Usar a rubrica inteira **Locomoção, hospedagem, alimentação, combustíveis e lubrificantes**. **Passagens aéreas, aquáticas e terrestres nacionais** tem rubrica própria e deve manter o nome completo. O atalho **Viagens** da Câmara é específico da CEAP. A análise exclusiva de combustível ou de voo exige evidência adicional, como o detalhamento e o comprovante, e fica para um trabalho próprio. [Orientação do Senado sobre abastecimento](https://www12.senado.leg.br/perguntas-frequentes/canais-de-atendimento/transparencia-1/onde-posso-acessar-dados-de-gastos-com-abastecimento-dos-senadores).
- Para a primeira versão, usar os senadores identificados pelo cadastro oficial do ano e mostrar a cobertura do exercício no painel. Exibir separadamente o valor e a quantidade de lançamentos fora do cadastro. O total anual da tela principal continua somando todos os registros importados. Usar o partido e a UF do cadastro disponível, com indicação de que o cadastro é um retrato e pode não refletir filiação na competência do lançamento. Em anos encerrados, o retrato atual do aplicativo é o exercício em 31 de dezembro.
- Ao abrir uma linha de senador ou partido, preservar o recorte de ano, mês e categoria. Na visão de partido, identificar o senador em cada lançamento. Reutilizar a resolução de comprovantes do Senado. Um ano sem importação ou sem cadastro oficial precisa de estado vazio próprio, sem buscar dados de outro ano.

## Implementação e verificação

1. `AnaliseDespesasSenado` cria uma projeção anual vinculada por código. `AnaliseDespesas` calcula os quatro gráficos para as duas Casas. `Despesa` e `DespesaSenado` são preservados nas linhas de origem para o detalhamento.
2. O mesmo painel ajusta rótulos, categorias, cobertura e abertura dos detalhes conforme a Casa. O botão do Senado informa os estados sem cadastro, sem importação ou sem vínculo por ano-base. O diálogo do Senado mostra reembolso, data, fornecedor, documento e detalhamento, com consulta do comprovante pelo resolvedor oficial compartilhado.
3. Os testes exercitaram as quatro visões nos dois agrupamentos, o denominador por bancada, negativos, corte estrito mensal, rubrica ausente, exclusões e consistência de valores com o detalhamento. O teste WPF cobriu a disponibilidade ao mudar de ano, os rótulos e o comprovante com o lançamento original. `./scripts/verify.ps1` aprovou 116 testes e o build Release sem avisos.
4. A conferência no aplicativo com o SQLite de 2026 exibiu 80 de 81 senadores com registros e os 882 lançamentos fora do cadastro. O subtotal e o número de lançamentos do detalhamento bateram com a linha do ranking na rubrica combinada. Os seletores quebram nomes longos em linhas, e a tabela tem larguras mínimas para os valores monetários e demais colunas essenciais.

O filtro de UF pode ser incluído depois da paridade. Nesse caso, o numerador e o denominador de **Média por senador** precisam usar a mesma UF selecionada.
