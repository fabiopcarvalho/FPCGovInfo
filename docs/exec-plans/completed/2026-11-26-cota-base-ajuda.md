# Cota-base mensal e ajuda do aplicativo

**Entregue em 26 de novembro de 2026.**

## Objetivo

Mostrar a cota-base mensal divulgada pela Câmara para a UF de cada deputado e reunir instruções de uso e interpretação dos dados em um guia dentro do aplicativo.

## Decisões

- Usar a tabela da Câmara vigente após o reajuste de 20/02/2026, com os valores em decimal e a data de vigência registrada. A mesma tabela alimenta a coluna e o guia.
- Explicar a diferença entre cota-base, saldo acumulado, limites por categoria e gasto líquido publicado. O valor de referência por UF independe da data de emissão das notas mostradas na tela.
- Disponibilizar Ajuda à direita das abas e organizar o conteúdo por assunto. Incluir fontes oficiais, link direto ao CSV anual, regras da cota, leitura dos negativos, atualização do cache, gráficos e comprovantes.

## Verificação

- [x] A comparação direta com a página da Câmara confirmou os 27 valores da tabela. Os testes verificam vigência, ordenação numérica e UF desconhecida.
- [x] O teste WPF confirma o alinhamento de Ajuda nas duas abas, o atalho F1, a tabela da cota no guia e a abertura do link do CSV para o ano informado.
- [x] Documentar o comportamento no harness e executar `./scripts/verify.ps1`.
