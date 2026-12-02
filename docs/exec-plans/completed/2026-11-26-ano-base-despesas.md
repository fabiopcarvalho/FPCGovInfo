# Seleção de ano-base das despesas

## Objetivo e diagnóstico

Exibir na janela principal as despesas do exercício escolhido, com 2026 e 2027 disponíveis neste momento. O SQLite já tem a coluna `despesas.ano` e metadados por exercício em `ceap_importacoes`. A consulta anterior escolhia a importação de ano mais alto e o botão importava o ano civil corrente. A conferência somente leitura encontrou 127.479 linhas em 2026 e nenhuma em 2027.

## Decisões

- Reutilizar o esquema existente. Carregar despesas, situação e metadados da CEAP em um recorte SQLite por ano. Preservar o cadastro atual da Câmara nas duas escolhas.
- Exibir o ano corrente, o próximo e os anos importados. A janela começa pelo ano corrente. Mudar a seleção consulta apenas o cache. Anos sem arquivo carregado informam esse estado e mantêm a lista de parlamentares.
- Usar o ano selecionado para importar o ZIP, calcular médias, contagens e meses declarados, abrir gráficos e mostrar o link na ajuda. A cota-base segue a tabela de referência publicada pela Câmara.
- Pré-carregar as linhas do novo recorte fora da interface, mantendo o ID selecionado quando ele continuar visível. Disponibilizar a troca quando a atualização da lista e a importação estiverem ociosas.

## Validação

- [x] Importar ZIPs de teste de 2026 e 2027 em um mesmo SQLite e verificar o isolamento dos exercícios.
- [x] Exercitar a troca para um ano vazio, o retorno ao exercício anterior e a tentativa de importar um ZIP indisponível, seguida de uma importação bem-sucedida.
- [x] Conferir a seleção WPF e o ano aberto nos gráficos e na ajuda. Atualizar o harness e executar `./scripts/verify.ps1` com 90 testes aprovados e build Release sem avisos.
