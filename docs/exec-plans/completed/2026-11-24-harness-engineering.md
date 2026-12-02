# Harness engineering inicial

**Status:** concluído em 24 de novembro de 2026.

## Objetivo

Tornar o FPCGovInfo legível e operável por agentes, com contexto versionado, limites mecânicos e um ciclo de feedback reproduzível inspirado na abordagem de harness engineering da OpenAI.

## Critérios de aceitação

- Um comando local executa todas as verificações usadas pelo CI.
- Build não aceita avisos.
- Rede, domínio e cache possuem testes isolados.
- Arquitetura, produto, confiabilidade, segurança e dívida são encontráveis no repositório.
- Dependências de camadas e higiene documental têm verificações mecânicas.

## Entregue

- `AGENTS.md` curto como mapa e documentação temática em `docs/`.
- SDK e pacotes modernizados, dependências bloqueadas e CI para Windows.
- Cliente da Câmara injetável e testável; ciclo de vida HTTP na raiz de composição.
- Cache por usuário com gravação atômica e falhas de carga visíveis.
- Testes MSTest de cálculos, persistência e contrato HTTP.
- Scripts de execução, verificação e invariantes arquiteturais.
- Dependabot semanal como primeiro ciclo automatizado de manutenção.

## Decisões

- Manter o monólito WPF e reforçar fronteiras antes de uma migração MVVM.
- Usar PowerShell como harness por ser nativo ao ambiente Windows do produto.
- Não exigir rede nos testes; somente o restore de pacotes depende de rede/cache NuGet.

## Validação

O resultado é aceito somente quando `./scripts/verify.ps1` termina com build Release, formatação, testes e verificações estruturais aprovados.
