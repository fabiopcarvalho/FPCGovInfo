# Arquitetura

## Contexto

O FPCGovInfo é um aplicativo WPF de processo único. Câmara dos Deputados e Senado Federal mantêm as fontes externas. O SQLite local é uma projeção/cache sob controle do usuário.

## Componentes

| Camada | Local | Responsabilidade |
|---|---|---|
| Views | XAML e `Presentation/` | Renderização, diálogos e abertura de janelas |
| ViewModels | `ViewModels/` | Estado observável, comandos e coordenação da interação |
| API | `API/` | Contratos tipados, paginação e chamadas HTTP à Câmara e ao Senado |
| Serviços | `Services/` | Persistência SQLite, migração legada, carga concorrente, busca e mesclagem |
| Domínio/dados | `Models/` | Formatos serializados e cálculos puros |

Direção permitida:

```text
Views ──> ViewModels ──> API ──────> Models
   │           │
   │           └──────> Services ──> Models/API
   └──────────────────> Presentation
```

`Models` não conhece WPF, HTTP ou sistema de arquivos. `API` e `Services` não conhecem WPF. `ViewModels` só pode usar `ICommand` da biblioteca base, nunca controles ou diálogos WPF. Essas regras e o limite de 400 linhas são verificados por `scripts/Test-Repository.ps1`.

Os recursos de apresentação compartilhados ficam em `Presentation/DarkTheme.xaml`. O aplicativo ativa o Fluent escuro em XAML. A janela principal usa os estilos do projeto sobre os controles WPF e mantém a virtualização das tabelas. O LiveCharts tem fundo e textos configurados separadamente para legibilidade.

O painel de gráficos recebe uma projeção das despesas carregadas. `AnaliseDespesas` pré-agrega por parlamentar, competência e rubrica e aplica os filtros em memória, com cálculos em `decimal`. A consulta agrupa o recorte por sigla ou identificador do parlamentar, aplica o corte e prepara os pontos da página do gráfico e as linhas completas da tabela filtrada. Na consulta, corte nulo usa a sugestão e zero inclui todos os grupos com registros. `ChartsWindowViewModel` coordena filtros e paginação, e `GraficoDespesasConverter` transforma os pontos em séries do LiveCharts para renderização.

`AnaliseDespesasSenado` vincula o recorte carregado da CEAPS ao cadastro oficial pelo código do senador e passa a projeção comum para `AnaliseDespesas`. A cobertura do exercício informa o subtotal ligado ao cadastro e os lançamentos sem vínculo. A janela captura os dados ao abrir, e o detalhamento conserva o `DespesaSenado` original para `ConsultaComprovanteSenado`. `SenadoresViewModel` e o detalhamento gráfico compartilham o mesmo resolvedor oficial de comprovantes.

O mapa reaproveita a projeção filtrada de `AnaliseDespesas`, com a UF do cadastro e o vínculo oficial de cada UF à sua grande região. `Models/GeografiaBrasil.cs` define os códigos e as siglas. `Presentation/MalhaBrasil.cs` carrega e projeta o GeoJSON incluído no aplicativo, e `MapaBrasilSurface` renderiza e permite escolher uma área. O recorte mantém a seleção geográfica ao abrir o detalhamento. A malha é simplificada para visualização. [Malha de UFs do IBGE](https://servicodados.ibge.gov.br/api/v3/malhas/paises/BR?formato=application%2Fvnd.geo%2Bjson&qualidade=minima&intrarregiao=UF) · [Divisão política e regiões do IBGE](https://www.ibge.gov.br/geociencias/cartas-e-mapas/mapas-de-referencia/2308-np-politico/15816-politico.html).

As linhas de partido ou deputado carregam um recorte tipado para detalhamento. O serviço recupera os lançamentos da mesma lista de despesas capturada ao abrir o gráfico. A identidade usa ID ou sigla, e linhas mensais levam sua própria competência. A ViewModel do diálogo atualiza uma coleção estável para preservar a ordenação WPF ao refinar os filtros.

As tabelas da Câmara compartilham a célula de comprovante, e `ComprovanteCamara` valida a URL armazenada. O Senado resolve o link oficial sob demanda. `WpfWindowService` abre o diálogo vinculado à janela de origem e `ComprovantePreview` inicializa e libera o WebView2 com a janela. O visualizador usa uma pasta de perfil própria em `%LocalAppData%/FPCGovInfo/ComprovantesWebView` e navegação em modo privado.

## Composição e ciclo de vida

`App.xaml.cs` é a raiz de composição. Ela cria `CamaraApiClient`, `SenadoApiClient`, cache, carregadores, serviços WPF e ViewModels. O cliente de importações oficiais é compartilhado com as consultas administrativas e de comprovantes do Senado. A janela apenas associa a ViewModel ao `DataContext`. Recursos canceláveis e HTTP são liberados no encerramento.

Antes de exibir a janela principal, `WindowsTaskbar` registra `FPCGovInfo.Desktop` no processo e informa o ícone, o nome e o comando de reabertura ao Shell. O projeto inclui o ICO no executável e o copia para `Images/FPCGovInfo.ico` na saída de compilação e publicação. O atalho da barra usa esse arquivo. A configuração preserva o ícone WPF se a operação no Shell falhar. [Propriedade de ícone da barra de tarefas do Windows](https://learn.microsoft.com/pt-br/windows/win32/properties/props-system-appusermodel-relaunchiconresource)

## Fluxos de dados

1. A ViewModel lê o banco `fpcgovinfo.db` em `%LocalAppData%/FPCGovInfo`.
2. O cliente percorre todas as páginas de deputados e a ViewModel mescla dados atuais com despesas em cache.
3. Alterações em `SearchText` filtram a coleção exibida sem consultar a rede.
4. O ano-base selecionado define a leitura de despesas e metadados no SQLite. Antes da primeira importação, a seleção individual de deputado no exercício corrente pode consultar a API de despesas.
5. A carga em massa baixa o ZIP da CEAP do ano selecionado. O importador lê o CSV linha a linha fora da thread da interface e publica o exercício no SQLite em uma transação.
6. Comandos delegam links e gráficos aos serviços de apresentação.
7. `SenadoresViewModel` lê o cadastro do ano selecionado em cache e o atualiza pela API legislativa. A composição de anos encerrados usa o exercício no último dia do ano. Anos futuros aguardam a lista oficial em exercício. A carga de CEAPS solicita o JSON anual pela API administrativa, grava o exercício no SQLite e atualiza a aba. O detalhe de comprovante consulta o portal apenas ao clicar na ação.

## Persistência local

`SqliteDeputadoCache` implementa a fronteira `IDeputadoCache`; ViewModels e modelos não conhecem SQL. O esquema normaliza deputados e despesas, mantém chaves estrangeiras e índices para nome, UF/partido, período, tipo e fornecedor. Valores monetários são inteiros em centavos e voltam a `decimal` na fronteira, evitando aproximação binária.

Cada snapshot marca o conjunto corrente sem apagar parlamentares anteriores do banco. Apenas registros `is_current = 1` alimentam a tela atual. O esquema usa `PRAGMA user_version`; uma versão de banco mais nova que a aplicação é recusada explicitamente em vez de sofrer downgrade.

O modo Proposições da janela principal reutiliza um `ProposicoesView` por Casa. Cada instância tem ViewModel independente e ativa consultas apenas na aba visível. A Câmara publica um snapshot anual lido por `ICamaraApiClient`; o Senado conserva uma consulta por parlamentar e ano via `IProposicoesSenadoApi`. `IProposicoesCache` é implementada pelo SQLite e guarda publicações completas na fronteira de armazenamento, com chave de Casa e ano.

Os gráficos de proposições capturam dados do SQLite e o cadastro da Casa ao abrir, em tarefa fora da thread WPF. `AnaliseProposicoes` agrupa vínculos por ID da matéria, mantém as classificações oficiais e conserva os registros que compõem a contagem de cada parlamentar no recorte. `GraficosProposicoesViewModel` mantém a seleção central e revela o detalhe sobre o mesmo resultado. A camada de apresentação renderiza a pizza pelo LiveCharts e usa controles WPF para a legenda clicável, as barras e a tabela.

`AtuacaoLegislativaViewModel` usa o cadastro e ano do modo Proposições. Os clientes de cada Casa normalizam atos e vínculos para `RegistroAtuacao`. `ConsultaAtuacaoLegislativa` cruza desfechos com os IDs do cache de assinaturas e projeta pareceres da Câmara a partir do lote existente. `IAtuacaoCache` grava cada consulta por Casa, ano, indicador e parlamentar. Dados anuais entram em um snapshot e os indicadores individuais podem retomar o cadastro após falha ou cancelamento. [Fontes e critérios](references/atuacao-legislativa.md).

A carga geral de atuação compartilha o caminho de consulta e de gravação dos comandos individuais. `ProposicoesViewModel` prepara as listas oficiais faltantes para as etapas que dependem de assinaturas. A vida útil da carga acompanha Casa, ano e aba. O indicador exibido pode mudar durante a execução e recebe atualizações do próprio recorte.

Na primeira abertura após a migração, o JSON legado é importado uma vez e recebe uma marca em `cache_metadata`. O arquivo antigo permanece intacto como backup, mas deixa de participar dos startups seguintes. Veja [contrato do armazenamento SQLite](references/sqlite-storage.md).

## Paginação

`CamaraApiClient` começa com 100 itens por página e segue somente o link `rel=next`. Links precisam manter esquema, host e porta da origem configurada; páginas repetidas e mais de 1.000 páginas geram erro explícito. Veja [contratos da Câmara](references/camara-api-contracts.md).

## Testabilidade

Rede, cache, carga em massa, notificações e janelas entram por interfaces. Testes exercitam paginação, contratos JSON, mesclagem de cache, filtragem, seleção e comandos sem abrir WPF nem acessar a internet.

Um smoke test STA constrói e exibe `MainWindow` com dependências falsas. Ele existe porque propriedades de dependência WPF podem escolher `TwoWay` por padrão; bindings de propriedades somente leitura da ViewModel devem declarar `Mode=OneWay` quando necessário. Build e análise XAML isolados não detectam todos esses erros de ativação.

## Próxima fronteira

O cliente do Senado mapeia DTOs externos para modelos de domínio na fronteira. Essa separação ainda precisa ser aplicada à Câmara. As consultas analíticas podem ganhar repositórios específicos sobre o SQLite. Essas lacunas estão no [rastreador de dívida](exec-plans/tech-debt-tracker.md).
