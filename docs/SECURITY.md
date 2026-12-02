# Segurança

## Fronteiras de confiança

- Respostas das APIs e páginas públicas da Câmara e do Senado são dados externos e podem estar ausentes, inválidos ou mudar de formato.
- O banco SQLite e o JSON legado são controlados pelo usuário local e não devem ser tratados como entrada confiável.
- URLs exibidas e abertas vêm da API externa.

## Controles existentes

- HTTPS fixo na raiz de composição.
- Desserialização em modelos tipados; não há desserialização polimórfica.
- Nenhum segredo, token ou credencial é necessário.
- Dependências são bloqueadas por lockfiles e auditadas pelo NuGet no restore.
- Links de paginação só são seguidos quando permanecem na mesma origem HTTPS configurada.
- O processo abre links pelo shell somente após ação explícita do usuário.
- O visualizador de comprovantes aceita navegação principal em HTTPS nos caminhos oficiais da cota da Casa do documento original. Para o Senado, limita a rota a `www6g.senado.leg.br/transparencia/sen/download/ceaps/documento/{id}` com ID numérico e sem parâmetros. O visualizador bloqueia novas janelas e protocolos externos e desabilita a ponte entre o conteúdo WebView2 e o aplicativo. O HTML das páginas mensais é lido como texto pelo cliente e o PDF só é oferecido depois da conferência do registro e do número fiscal.
- Comandos SQLite internos usam parâmetros; o caminho do banco é definido localmente, nunca por dados remotos.

## Regras para mudanças

- Não incluir segredos no código, cache, testes ou documentação.
- Validar novos formatos na fronteira antes de usá-los no domínio.
- Não construir caminhos de escrita ou SQL a partir de dados remotos.
- Tratar atualização de dependências como mudança revisável e executar o harness.
- Registrar qualquer nova coleta, telemetria ou dado pessoal antes de implementar.

## Lacunas conhecidas

A validação de URLs antes de `Process.Start` e uma política explícita para dados pessoais ainda estão registradas no [rastreador de dívida](exec-plans/tech-debt-tracker.md). O banco contém e-mails parlamentares e identificadores de fornecedores publicados pela Câmara; não deve ser enviado como log ou telemetria.
