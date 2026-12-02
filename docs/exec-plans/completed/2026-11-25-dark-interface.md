# Interface escura do FPCGovInfo

## Objetivo

Melhorar a leitura da lista e das despesas em uma interface escura, com busca e ações à vista. O tema padrão também se aplica às janelas de links e gráficos.

## Entrega e verificação

- [x] Criar recursos WPF compartilhados para superfícies, tipografia, estados e controles.
- [x] Reorganizar a janela principal em lista e detalhes. Preservar colunas, comandos, filtros e indicadores.
- [x] Verificar abertura das janelas, aparência renderizada e contraste.
- [x] Executar o harness e registrar o resultado.

## Decisões

Usar recursos nativos do WPF, com paleta própria e tema Fluent escuro para a barra de título e os controles padrão. O tema mora na apresentação. As regras de despesas e o cache continuam separados da interface. [Documentação da Microsoft](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/fundamentals/styles-templates-overview)

## Resultado verificado

A prévia WPF com dados sintéticos mostrou seleção, média, cobertura mensal e totais nas duas tabelas. O filtro de falhas exibiu apenas as linhas correspondentes. As janelas de links e gráficos abriram com a paleta escura, incluindo a área de renderização do LiveCharts.

`scripts/verify.ps1` passou com 38 testes e build Release sem avisos. O smoke test verifica que a paleta carrega, as tabelas mantêm os bindings e a virtualização está ativa.
