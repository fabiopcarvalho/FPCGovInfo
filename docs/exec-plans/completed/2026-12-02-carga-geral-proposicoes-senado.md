# Carga geral de proposições do Senado

**Carregar todos os senadores** completa as proposições, temas e assinaturas para todo o cadastro oficial do ano-base. Preenche as contagens antes de enriquecer os detalhes. O cache SQLite guarda o progresso incremental. Cada execução faz uma consulta por processo pendente e reutiliza o resultado entre autores.

Falhas individuais de dados preservam as pendências. Falhas de rede, cancelamento e limitação pela API permitem retomar a partir dos registros salvos. A busca e o filtro PL afetam a exibição, enquanto o botão usa o cadastro e as matérias completos.

O teste da janela principal verifica a presença do botão sem seleção. O cenário de carga simulada cobre os filtros ativos, as listas salvas antes dos detalhes, a interrupção por HTTP 429 e a retomada com o mesmo detalhe usado por dois autores e ordem específica para cada um. [Regras de cobertura](../../references/proposicoes.md#senado).

`./scripts/verify.ps1` aprovado com 124 testes e build Release sem avisos.
