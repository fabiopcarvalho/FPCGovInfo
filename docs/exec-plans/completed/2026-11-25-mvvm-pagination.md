# MVVM e paginação completa da Câmara

**Status:** concluído em 25 de novembro de 2026.

## Objetivo

Preservar a interface atual enquanto a orquestração de deputados e despesas sai do code-behind e a API passa a consumir todas as páginas retornadas pela Câmara.

## Contexto confirmado

- Listagens da Câmara retornam 15 itens por padrão e no máximo 100 por página.
- O campo `codDocumento` tem formas textuais e numéricas e precisa de normalização.
- Estado, rede, cache, filtragem e concorrência estavam concentrados em `MainWindow.xaml.cs`.

## Entregue

- Paginação completa guiada por `rel=next`, com limite, detecção de ciclo e mesma origem.
- `MainWindowViewModel` com busca, seleção cancelável, progresso e comandos.
- `AsyncRelayCommand`, `RelayCommand` e `ObservableObject` locais e inspecionáveis.
- Cache, carregador concorrente, notificações e janelas injetáveis.
- Cancelamento de carga em massa com preservação e cache de resultados parciais.
- Code-behind reduzido a inicialização e `DataContext`.
- Testes de paginação, contrato, cache, filtro, seleção e carga em massa.
- Harness ampliado para verificar `Presentation/` e `ViewModels/`.
- Smoke test STA que ativa a janela e detecta bindings WPF inválidos.
- Referência versionada dos contratos observados da API.

## Decisões

- Não adicionar framework MVVM enquanto as primitivas locais permanecerem pequenas.
- Manter JSON neste incremento e registrar SQLite como próxima migração de dados.
- Não criar pontuação parlamentar antes de estudar semântica contábil, proveniência e normalização.

## Validação

- `./scripts/verify.ps1` aprovado.
- Build Release sem avisos.
- 16 testes automatizados aprovados.
- Limites arquiteturais e links documentais aprovados.
