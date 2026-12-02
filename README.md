<h1 align="center">FPCGovInfo</h1>

<p align="center"><strong>Despesas e atividade legislativa no Congresso Nacional</strong></p>

<p align="center">
  <a href="#despesas-e-comprovantes">Despesas</a> ·
  <a href="#atividade-legislativa">Atividade legislativa</a> ·
  <a href="#fontes-oficiais">Fontes oficiais</a> ·
  <a href="#como-executar">Como executar</a> ·
  <a href="Site/README.md">Galeria</a>
</p>

O **FPCGovInfo** é um aplicativo independente para Windows que reúne dados públicos da Câmara dos Deputados e do Senado Federal. Escolha um ano-base para consultar como deputados e senadores usam suas cotas parlamentares e em quais matérias legislativas aparecem como signatários.

[![Janela principal do FPCGovInfo, com a lista de deputados, a cota-base mensal e o detalhamento das despesas](Site/Deputados.png)](Site/Deputados.png)

## Despesas e comprovantes

Consulte os lançamentos da **Cota para o Exercício da Atividade Parlamentar**, chamada **CEAP** na Câmara e **CEAPS** no Senado. Ao selecionar um parlamentar, você pode conferir as despesas do ano-base, a média mensal, o total e os lançamentos negativos. Quando o portal oficial disponibiliza um comprovante que o aplicativo consegue vincular ao lançamento, abra a prévia e copie o endereço da fonte.

Nos gráficos, compare totais por partido e parlamentar, veja a composição por categoria, acompanhe a evolução mensal ou filtre pelo valor de corte. O **Mapa do Brasil** agrupa os gastos por estado ou região usando a UF do cadastro do parlamentar. [Guia de despesas e comprovantes na galeria](Site/README.md#despesas-e-comprovantes)

| Comparação por partido | Categorias e mapa |
| --- | --- |
| [![Gráfico de barras com despesas agregadas por partido](Site/Gastos.png)](Site/Gastos.png) | [![Mapa com despesas por UF e seletor de categorias oficiais](Site/GastosCategoria.png)](Site/GastosCategoria.png) |

## Atividade legislativa

No modo **Proposições**, selecione um deputado ou senador para consultar as matérias em que sua assinatura aparece. A tabela reúne ementa, temas, papel, situação publicada e acesso à ficha oficial. O filtro **Só projetos de lei (PL)** aplica o mesmo recorte à contagem e à lista.

Abra os gráficos de uma das Casas e clique nos cartões ilustrados ou no seletor de temas oficiais. A visualização central alterna entre pizza, barras e tabela. A mesma participação é contada uma vez por parlamentar e matéria em cada recorte. Os totais do modo geral podem incluir pareceres e requerimentos. Eles descrevem os registros de participação disponíveis, e a ficha oficial oferece o contexto de cada matéria. [Metodologia e cobertura](docs/references/proposicoes.md)

[![Gráfico de participações em proposições dos deputados, com cartões temáticos ilustrados e pizza de Justiça e segurança](Site/ProposicoesGraficoPizza.png)](Site/ProposicoesGraficoPizza.png)

Explore a [lista de proposições e a ficha oficial](Site/README.md#proposições-e-fichas-oficiais) e os [formatos de barras e tabela](Site/README.md#gráficos-de-participação).

## Fontes oficiais

As listas de parlamentares, despesas e matérias vêm de publicações abertas das duas Casas. O aplicativo guarda as consultas em um banco SQLite local e informa o ano-base, a origem e a cobertura disponível. Os totais dependem da data da carga e dos dados publicados para o recorte.

| Casa | Dados usados pelo FPCGovInfo | Onde consultar |
| --- | --- | --- |
| **Câmara dos Deputados** | Cadastro por API, CSV anual de despesas da CEAP e arquivos de proposições, autores e temas. | [Dados Abertos da Câmara](https://dadosabertos.camara.leg.br/swagger/api.html) · [Arquivos para download](https://dadosabertos.camara.leg.br/swagger/api.html#staticfile) · [Gastos parlamentares](https://www.camara.leg.br/transparencia/gastos-parlamentares/) |
| **Senado Federal** | Cadastro e matérias pela API legislativa, despesas anuais da CEAPS pela API administrativa e comprovantes no portal de transparência. | [API legislativa](https://legis.senado.leg.br/dadosabertos/v3/api-docs) · [Catálogo da CEAPS](https://www12.senado.leg.br/dados-abertos/conjuntos?grupo=senadores&portal=Administrativo) · [Portal de Transparência do Senado](https://www12.senado.leg.br/transparencia) |

## Como executar

Use o Windows 10 ou superior, o SDK .NET 10 e o PowerShell 7 ou Windows PowerShell 5.1. A prévia de comprovantes usa o Microsoft Edge WebView2 Runtime. A versão do SDK está definida no [global.json](global.json).

```powershell
git clone https://github.com/fabiopcarvalho/FPCGovInfo.git
Set-Location FPCGovInfo
.\scripts\run.ps1
```

1. Abra o menu pelo ícone do cabeçalho e escolha o **Ano-base**.
2. Em **Gastos**, clique em **Carregar despesas** para deputados ou **Carregar gastos** para senadores.
3. Em **Proposições**, use **Atualizar Câmara** ou **Carregar todos os senadores**. Você também pode selecionar um senador para consultar apenas as matérias dele.
4. Abra **Ajuda** ou pressione **F1** para consultar o guia de cotas, filtros, valores negativos e processo legislativo. [Prévia da Ajuda](Site/README.md#ajuda)

## Documentação do projeto

O projeto usa **C#**, **WPF**, **SQLite** e **LiveCharts**. As regras do produto, as decisões técnicas e os contratos das fontes estão no [índice da documentação](docs/index.md).

<details>
<summary>Cache local e validação para desenvolvimento</summary>

O cache fica em `%LocalAppData%/FPCGovInfo/fpcgovinfo.db`. Quando existe um `deputados-cache.json` da versão anterior, ele é importado uma vez e preservado como backup legado.

Na raiz do projeto, rode o comando abaixo para validar estrutura, formatação, build Release e testes.

```powershell
.\scripts\verify.ps1
```

Ao alterar dependências, use `.\scripts\verify.ps1 -UpdateLocks` e revise os lockfiles. Consulte o [mapa para agentes](AGENTS.md) e a [arquitetura](docs/ARCHITECTURE.md).

</details>
