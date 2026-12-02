# FPCGovInfo — mapa para agentes

## Objetivo

Aplicativo WPF que consulta os Dados Abertos da Câmara dos Deputados, exibe deputados e despesas, mantém um cache local e gera gráficos comparativos.

## Comece aqui

- [Visão geral e uso](README.md)
- [Índice da documentação](docs/index.md)
- [Arquitetura e dependências permitidas](docs/ARCHITECTURE.md)
- [Comportamento do produto](docs/PRODUCT.md)
- [Confiabilidade](docs/RELIABILITY.md)
- [Segurança](docs/SECURITY.md)
- [Contratos observados da API da Câmara](docs/references/camara-api-contracts.md)
- [Qualidade atual](docs/QUALITY_SCORE.md)
- [Planos e dívida técnica](docs/exec-plans/README.md)

## Caminho pavimentado

Execute na raiz, em PowerShell:

```powershell
./scripts/verify.ps1
./scripts/run.ps1
```

Ao alterar dependências, atualize e revise os lockfiles:

```powershell
./scripts/verify.ps1 -UpdateLocks
```

## Fluxo de trabalho

1. Leia o documento de domínio relevante e o código adjacente.
2. Para trabalho amplo ou arriscado, crie um plano em `docs/exec-plans/active/`.
3. Faça a menor alteração coerente e inclua testes do comportamento modificado.
4. Atualize documentação ou o rastreador de dívida quando uma decisão mudar.
5. Execute `./scripts/verify.ps1` antes de concluir.
6. Mova planos terminados para `docs/exec-plans/completed/`.

Sempre que uma tarefa pedir estudo, diagnóstico ou planejamento, registre no harness os
achados duráveis que afetem trabalho futuro. Conversas não são fonte de verdade: atualize
o documento temático, plano, teste de contrato ou rastreador de dívida correspondente.

## Invariantes

- Dependências seguem `Views → ViewModels → API/Services → Models`; `Models` não depende de WPF, rede ou persistência.
- `App.xaml.cs` é a raiz de composição e controla recursos de longa duração.
- Acesso à Câmara passa por `ICamaraApiClient`; não crie clientes HTTP dentro de janelas.
- Code-behind de janelas contém somente inicialização e associação de `DataContext`.
- Falhas não podem ser engolidas em `catch` vazio.
- Dados externos são desserializados em modelos tipados e tratados como não confiáveis.
- Cache do usuário fica em `%LocalAppData%/FPCGovInfo`, nunca na pasta do executável.
- Arquivos de código acima de 400 linhas devem ser divididos antes de crescer.
- `AGENTS.md` é um índice curto; detalhes pertencem a `docs/`.

## Definição de pronto

- Build Release sem avisos.
- Testes e verificações estruturais aprovados.
- Formatação validada.
- Critérios de aceitação demonstráveis.
- Documentação, plano e dívida técnica coerentes com o código.
