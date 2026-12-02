# Proposições na janela principal

## Entrega

- Seletor **Visualização** ao lado dos controles de ano-base no menu lateral. **Gastos** abre por padrão. **Proposições** ocupa a mesma janela e usa as abas Deputados e Senadores.
- Lista de pessoas com contagem ordenável e grade de matérias por seleção. Busca por nome, partido ou UF, filtro de PL, consulta de temas e assinatura no Senado e links de ficha oficial.
- Importação anual da Câmara e consulta individual ao Senado com cache SQLite. Ano futuro aparece indisponível. A saída da tela cancela a consulta em curso.

## Decisões

A primeira entrega mede assinaturas verificáveis e informa o recorte. O histórico de exercício, as comissões, as relatorias, os votos, as faltas e os desfechos continuam no [plano ativo](../active/2026-12-01-ranking-legislativo.md). [Fontes e limitações](../../references/proposicoes.md).

## Verificação

O harness contém testes da alternância na janela principal nas duas Casas, filtro comum à contagem e ao detalhe, ausência em ano ainda indisponível, associação dos arquivos oficiais e distinção entre identificadores de processo e ficha no Senado.

`./scripts/verify.ps1` aprovado com 123 testes, formatação validada e build Release sem avisos.

A execução dos clientes de produção com dados oficiais confirmou 44.903 matérias e 57.375 vínculos de assinatura na Câmara, com 41 IDs ausentes do CSV de proposições. O PL 965/2026 mostrou Alfredinho na ordem 27. A consulta do Senado retornou 124 matérias para Marcos Pontes, com ordem 5 e dois temas na PEC 1/2026. A leitura de um SQLite temporário reproduziu as duas cargas.
