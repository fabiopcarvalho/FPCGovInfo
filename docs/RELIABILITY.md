# Confiabilidade

## Dependências e falhas

| Dependência | Falha esperada | Comportamento atual |
|---|---|---|
| API da Câmara | timeout, HTTP não bem-sucedido, contrato inválido | preserva cache e mostra aviso; identificadores de documento aceitam texto e números legados |
| API da Câmara | HTTP 429 | respeita a pausa compartilhada entre consultas e preserva os dados do SQLite |
| API legislativa do Senado | HTTP 429 durante a carga geral | interrompe as consultas e retoma listas e detalhes pendentes no próximo acionamento, com progresso salvo no SQLite |
| Banco local | arquivo ausente | cria esquema SQLite e inicia sem cache |
| Banco local | bloqueado, corrompido ou sem permissão | preserva a falha como erro de armazenamento e mostra aviso |
| Migração legada | JSON inválido | ignora o cache no startup com aviso; arquivo original permanece intacto |
| Importação anual CEAP | falha no download, arquivo inválido ou cancelamento | conserva a última versão confirmada do ano |
| Paginação | link repetido ou origem externa | interrompe com erro de contrato, sem seguir URL não confiável |

## Controles

- Timeout HTTP de 30 segundos.
- Um `HttpClient` por aplicação.
- O importador baixa um ZIP da origem oficial por ano. A leitura do CSV e a escrita no SQLite rodam fora da thread da janela.
- A publicação de cada ano é atômica. O botão **Cancelar** interrompe a transferência ou a leitura ainda em andamento.
- Cancelamento de seleção anterior e da carga em massa.
- Paginação com 100 itens, detecção de ciclo, limite defensivo e validação de origem.
- Transações SQLite, chaves estrangeiras, WAL e timeout de contenção de cinco segundos.
- Versão de esquema explícita e recusa de downgrade silencioso.
- Testes de contrato sem rede e comando único de verificação.

Em **Atuação legislativa**, o resultado anual só é publicado depois de ler toda a fonte. A carga por parlamentar salva cada resposta individual. **Completar cadastro** retoma os IDs de um indicador. **Carregar todos os indicadores** percorre a Casa e o ano-base, prepara as assinaturas necessárias e atualiza os desfechos quando a cobertura se amplia. O cancelamento ou HTTP 429 interrompe novas consultas e preserva o que já foi salvo. [Cobertura por indicador](references/atuacao-legislativa.md#carga-e-cache).

## Observabilidade

O aplicativo ainda não possui logging estruturado. Até sua introdução, falhas acionáveis aparecem na UI e exceções inesperadas não devem ser engolidas. Não registre conteúdo completo do cache, CPF/CNPJ ou e-mails sem uma política explícita.

## Recuperação manual

Se `scripts/run.ps1` falhar com `MSB3027` ou `MSB3021` e o build indicar que `FPCGovInfo.exe` está em uso, a instância aberta está bloqueando a cópia do executável Debug. Use a janela existente ou feche-a antes de rodar o script novamente. O console SQLite em modo somente leitura pode permanecer aberto.

Se o build Debug indicar que `obj/Debug/<framework>/App.baml` ou `ref/FPCGovInfo.dll` está ausente e listar várias classes da própria aplicação como desconhecidas no XAML, verifique primeiro os artefatos intermediários. Em 02/12/2026, o build Debug regenerou os dois arquivos e resolveu as referências com o código da aplicação intacto. Para reproduzir a recuperação, use **Recompilar Solução** no Visual Studio ou rode `dotnet build FPCGovInfo.sln -c Debug -t:Rebuild` na raiz. Use a saída do build para confirmar se ainda existe erro de compilação.

Ao ver “limite da Câmara” ao atualizar a lista ou ao consultar despesas individuais antes da primeira importação, aguarde antes de repetir a consulta da API. O botão **Carregar despesas** usa o arquivo anual da CEAP em um endereço separado.

Se o banco ficar inválido, feche o aplicativo e mova `%LocalAppData%/FPCGovInfo/fpcgovinfo.db` para outro diretório. A aplicação criará um banco novo e consultará a lista novamente. Arquivos `fpcgovinfo.db-wal` e `fpcgovinfo.db-shm`, se existirem, pertencem ao mesmo banco e devem ser movidos junto.

O antigo `deputados-cache.json` é somente backup após a marca `legacy_json_import`. Para forçar uma nova importação, mova primeiro o banco SQLite inteiro; não edite `cache_metadata` manualmente.

## Backup para conferência de fontes

Antes da primeira importação da CEAP, preserve a base da API com o comando `.backup` do `sqlite3`. Ele gera uma cópia consistente do banco em uso e inclui as transações já confirmadas no WAL. Guarde a cópia em `%LocalAppData%/FPCGovInfo/backups` e valide `PRAGMA integrity_check`, as chaves estrangeiras e as contagens por ano.

Para comparar com o CSV anual, alinhe o período e o identificador do parlamentar. A consulta legada da API usa uma janela móvel de seis meses por padrão, enquanto o CSV cobre o ano. Veja [contratos da Câmara](references/camara-api-contracts.md#despesas).
