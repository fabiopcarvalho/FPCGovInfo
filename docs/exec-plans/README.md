# Planos de execução

Use um plano versionado para mudanças com múltiplas etapas, migrações, riscos de dados ou decisões arquiteturais. Correções locais podem ser conduzidas por uma lista efêmera.

## Estrutura

- [Planos ativos](active/README.md) reúnem propostas e trabalhos em andamento, com progresso e decisões atualizados durante a execução.
- `completed/`: histórico conciso do que foi entregue e como foi validado.
- [tech-debt-tracker.md](tech-debt-tracker.md): lacunas reais que não cabem na mudança corrente.

Um plano deve conter objetivo, contexto, critérios de aceitação, etapas, decisões, riscos e validação. Ao concluir, registre o resultado observado e mova o arquivo para `completed/`.
