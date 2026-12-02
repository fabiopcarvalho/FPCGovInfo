# Rastreador de dívida técnica

| ID | Prioridade | Lacuna | Impacto | Condição de encerramento |
|---|---|---|---|---|
| TD-002 | Alta | Cache inválido ou sem permissão não tem recuperação amigável no startup | aplicativo pode falhar ao abrir | quarentena/aviso testado e continuidade sem cache |
| TD-005 | Média | Não há logging estruturado local | diagnóstico depende de mensagem visual | eventos mínimos, rotação e política de dados documentados |
| TD-006 | Média | URLs externas são abertas sem validação explícita de esquema/host | link remoto malformado pode acionar outro handler | aceitar apenas HTTPS e testar rejeições |
| TD-009 | Alta | DTOs da Câmara ainda são os mesmos modelos usados pelo domínio | mudanças externas vazam para cálculos e UI | criar DTOs de fronteira e mapeamento validado |
| TD-011 | Média | Fotos são baixadas diretamente pelo binding WPF, sem cache ou thumbnail | scroll apresenta imagens em branco e latência repetida | carregador assíncrono com placeholder, cancelamento, cache e decode em 35 px |
| TD-012 | Alta | A tela não explicita se mostra exercício atual, legislatura ou histórico | contagens de 513, 877 ou 1.071 podem ser interpretadas incorretamente | seletor/label de escopo e modelo temporal sem deduplicação destrutiva |

## Concluídas

| ID | Data | Evidência |
|---|---|---|
| TD-001 | 25/11/2026 | paginação por `next`, validação de origem e testes de múltiplas páginas |
| TD-003 | 25/11/2026 | `MainWindowViewModel`, comandos e code-behind mínimo |
| TD-004 | 25/11/2026 | cancelamento da carga em massa e da seleção anterior |
| TD-007 | 27/11/2026 | [Aba de senadores](completed/2026-11-27-aba-senadores.md) com cadastro, filtro de UF, CEAPS anual e comprovantes |
| TD-008 | 25/11/2026 | smoke test STA ativa `MainWindow` e valida bindings WPF em runtime |
| TD-010 | 25/11/2026 | SQLite normalizado, índices, centavos inteiros, transações, versão de esquema e importação única do JSON; 5 testes de persistência |
| TD-013 | 25/11/2026 | [Importação anual da CEAP](completed/2026-11-25-ceap-annual-import.md) com fonte, cobertura e substituição transacional do ano |
