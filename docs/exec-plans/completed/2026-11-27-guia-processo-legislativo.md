# Guia visual do processo legislativo

**Entregue em 27 de novembro de 2026.**

## Objetivo

Explicar na Ajuda do aplicativo quem pode apresentar um projeto, quem ajuda a escrevê-lo e o que acontece após o protocolo. O infográfico da Agência Pública de 2014 orienta a separação entre a preparação e a apresentação formal.

## Etapas e critérios de aceitação

- Conferir fontes oficiais sobre papéis e trâmites nos níveis municipal, estadual, distrital e federal.
- Adicionar um grupo de navegação para quatro fluxogramas na Ajuda atual. Mostrar a autoria formal, a assessoria possível em cada esfera e a tramitação nas Casas correspondentes.
- Identificar os exemplos locais e as hipóteses de iniciativa reservada. A exibição usa conteúdo local, com links para conferência.
- Testar seleção de tópicos, renderização dos caminhos na largura mínima e abertura de fonte. Executar `scripts/verify.ps1`.

## Decisão e risco

Usar cartões nativos da Ajuda para manter texto legível no tema escuro. A estrutura de assessoramento e os atos de tramitação variam por Casa e matéria. Cada exemplo deve indicar sua jurisdição e sua fonte.

## Resultado e verificação

- A Ajuda tem um grupo **Processo legislativo** com quatro tópicos, diagramas de leitura local e referências clicáveis. A redação no Legislativo mostra as duas formas de apoio ao deputado federal e a decisão de apresentar como etapa seguinte.
- O teste WPF cobre navegação entre os quatro tópicos, renderização na largura mínima, reinício da rolagem e abertura da referência editorial. O harness completo aprovou 105 testes e a compilação Release sem avisos.
- As fontes e os limites dos exemplos estão em [Processo legislativo na Ajuda](../../references/processo-legislativo.md).
