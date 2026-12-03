# Carga geral da atuação legislativa

**Carregar todos os indicadores** usa a Casa, o ano-base e o cadastro da aba aberta. A carga consulta primeiro os indicadores anuais independentes, prepara as assinaturas para os indicadores que dependem delas e percorre as consultas individuais pendentes. Cada resultado é salvo no SQLite pelo mesmo caminho dos comandos individuais.

O rodapé acompanha a etapa atual e mostra pendências. Trocar o indicador mantém a carga ativa. O cancelamento e HTTP 429 preservam os resultados concluídos, e o botão retoma as pendências. Quando novas listas de assinaturas ampliam a cobertura de senadores, a carga recalcula os desfechos associados.

Os testes verificam o comando da tela, a carga de pessoas ocultadas pela busca, a troca do indicador durante a execução, o cancelamento e a retomada após HTTP 429. [Regras de carga e cache](../../references/atuacao-legislativa.md#carga-e-cache).
