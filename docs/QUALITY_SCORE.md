# Placar de qualidade

Avaliação em 2 de dezembro de 2026. Escala de 0 (ausente) a 5 (forte e mecanicamente verificado).

| Área | Nota | Evidência | Próximo passo |
|---|---:|---|---|
| Build reproduzível | 4 | SDK principal, lockfiles, CI e warnings como erros | validar CI em repositório Git remoto |
| Testes | 4 | 125 testes cobrem despesas, gráficos de participação, comprovantes, fontes legislativas, retomada da carga do Senado, migrações SQLite e navegação WPF em STA | ampliar a cobertura do histórico legislativo |
| Arquitetura | 4 | MVVM, composição e limites verificados por script | separar DTOs externos do domínio |
| Confiabilidade | 4 | timeout, paginação defensiva, cancelamento e transações SQLite | logging estruturado local |
| Segurança | 3 | HTTPS, modelos tipados e audit de pacotes | validar URLs e política de dados |
| Documentação | 4 | índice, fontes temáticas e planos versionados | revisão recorrente de atualidade |
| Observabilidade | 1 | avisos na UI apenas | logging estruturado local |

**Total: 24/35.** Atualize este documento quando uma capacidade for adicionada ou degradada; não aumente notas sem evidência executável ou um artefato verificável.
