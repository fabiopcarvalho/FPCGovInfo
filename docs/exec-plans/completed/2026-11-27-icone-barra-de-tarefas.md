# Ícone na barra de tarefas

**Entregue em 27 de novembro de 2026.**

## Objetivo e diagnóstico

A janela já usa o ícone correto. O Shell extrai o ícone de 16 px dos executáveis Debug e Release, mas a instância iniciada pelo Visual Studio como administrador continuou aparecendo com o ícone genérico na barra de tarefas. O ícone da barra precisa de verificação própria.

## Alteração e verificação

- Registrar uma identidade estável para o processo e declarar a origem do ícone na propriedade da janela usada pelo Shell. Usar o mesmo ICO da barra de título.
- Verificar o arquivo no diretório de saída, as propriedades Win32 da janela e o harness completo. A inicialização do WPF deve continuar se o registro no Shell falhar.

## Resultado observado

- Uma instância Release nova expôs ao Shell a identidade `FPCGovInfo.Desktop`, o nome `FPCGovInfo`, o comando para reabrir o executável e a referência ao ICO no diretório de saída.
- O smoke test WPF verifica o recurso de 16 e 32 px na janela e a cópia do ICO na saída. O harness aprovou 105 testes e o build Release sem avisos.
- A sessão de depuração já aberta continuava usando o processo iniciado antes da correção. A verificação nativa confirmou as propriedades da janela Release, com o desenho na barra do Visual Studio elevado pendente de reexecução.
