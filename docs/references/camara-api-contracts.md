# Contratos observados da API da Câmara

Registro atualizado em 25 de novembro de 2026. Use a documentação oficial e testes de contrato antes de assumir formatos.

## Paginação

- Listagens retornam 15 itens por padrão e aceitam no máximo 100 por requisição.
- O próximo endereço vem em `links[]` com `rel: "next"` e `href` absoluto.
- Consumidores devem seguir os links fornecidos, não calcular o número final de páginas.
- O cliente local rejeita mudança de esquema, host ou porta, link repetido e mais de 1.000 páginas.

## Limite de requisições

O aplicativo observou HTTP 429 ao atualizar a lista de deputados enquanto exibia a lista do SQLite. O cliente mantém uma pausa compartilhada entre a lista e as despesas na mesma instância do aplicativo.

- Usa `Retry-After` como duração ou data HTTP. Na ausência do cabeçalho, espera cinco segundos.
- Repete a página no máximo uma vez. A espera automática de até dez segundos pode ser cancelada. Para prazos maiores, encerra a consulta e respeita o prazo nas chamadas seguintes.
- O botão **Carregar despesas** usa o arquivo anual da CEAP. A estratégia de HTTP 429 deste cliente aplica-se à lista de deputados e à consulta individual legada.

Referências do protocolo [HTTP 429 (RFC 6585)](https://datatracker.ietf.org/doc/html/rfc6585#section-4) e [Retry-After (RFC 9110)](https://www.rfc-editor.org/rfc/rfc9110.html#section-10.2.3).

## Escopo de parlamentares

Observação de 25 de novembro de 2026:

- `/deputados` sem filtro retornou 513 registros e 513 IDs únicos em 6 páginas: é o retrato corrente usado pela tela.
- `idLegislatura=57` retornou 877 registros, mas 648 IDs únicos, em 9 páginas.
- `idLegislatura=56` retornou 1.071 registros, mas 613 IDs únicos, em 11 páginas.
- Uma pessoa pode aparecer várias vezes na consulta de legislatura por mudanças de nome parlamentar e partido. Contagem de linhas históricas não representa número de pessoas nem número de cadeiras.
- O conjunto estático “Todos os deputados” é a fonte indicada pela Câmara para parlamentares que já estiveram em exercício em algum momento; ele não deve ser misturado silenciosamente ao retrato atual.

Qualquer tela histórica precisa declarar o escopo (`em exercício`, `por legislatura` ou `histórico`) e escolher uma chave temporal; deduplicar apenas por `id` apagaria mudanças relevantes.

## Fotografias

- A grade atual associa `Image.Source` diretamente a `urlFoto`; não há cache controlado pela aplicação, placeholder ou redimensionamento antecipado.
- Uma fotografia consultada tinha 41.177 bytes e respondeu `Cache-Control: no-cache`, com `ETag` e `Last-Modified`.
- A virtualização evita carregar todas as fotos imediatamente, mas o primeiro scroll ainda dispara downloads e decodificação de imagens remotas.
- A correção planejada é um carregador assíncrono com cache em memória/disco, revalidação por `ETag`/`Last-Modified`, placeholder, cancelamento para linhas recicladas e `DecodePixelWidth` compatível com os 35 pixels exibidos.

## Despesas

- Segundo a [especificação OpenAPI](https://dadosabertos.camara.leg.br/api/v2/api-docs), `GET /deputados/{id}/despesas` usa os seis meses anteriores à consulta quando omitidos os filtros de tempo. O aplicativo atualmente omite esses filtros.
- `codDocumento` não é numericamente estável: foram observados GUIDs, números representados como texto e números JSON em caches antigos.
- O modelo normaliza `codDocumento` para `string` com conversor compatível com texto e número.
- O valor líquido usa o sinal publicado pela fonte. A seção abaixo registra casos em que o líquido diverge do valor do documento menos a glosa.

### Respostas vazias e arquivo anual

Em 25/11/2026, três IDs com indicação **Sem registros** na tela devolveram HTTP 200 com `dados: []` na consulta individual, inclusive com `ano=2026`. Essas respostas traziam `Retry-After: 30`. O cabeçalho foi observado, mas a causa do retorno vazio não está confirmada. O mesmo comportamento apareceu em uma consulta de controle para um ID com despesas locais.

O [CSV oficial de 2026](https://www.camara.leg.br/cotas/Ano-2026.csv.zip) continha registros para todos os 229 IDs pendentes no SQLite no momento do diagnóstico. A conferência usou `ideCadastro`, que a [Câmara documenta](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html) como o mesmo identificador da API. O resultado vazio do endpoint é evidência apenas daquela consulta. A divergência está registrada em [TD-013](../exec-plans/tech-debt-tracker.md).

### Conciliação entre API e CSV

Em 25/11/2026, a comparação em modo somente leitura usou o backup SQLite anterior à CEAP e o ano de 2026 importado do CSV. O recorte é a interseção por ano e mês de competência. A janela observada no backup vai de março a novembro.

| Mês de 2026 | Linhas da API | Linhas do CSV | API nos mesmos ID/mês | CSV nos mesmos ID/mês |
|---|---:|---:|---:|---:|
| Março | 11 | 16.505 | 11 | 249 |
| Abril | 54 | 15.265 | 54 | 1.092 |
| Maio | 2.771 | 16.342 | 2.771 | 7.915 |
| Junho | 9.716 | 14.530 | 9.704 | 7.117 |
| Julho | 9.310 | 14.166 | 9.298 | 7.001 |
| Agosto | 6.428 | 10.472 | 6.372 | 5.134 |
| Setembro | 3.553 | 6.790 | 3.514 | 3.179 |
| Outubro | 4.503 | 8.193 | 4.473 | 4.054 |
| Novembro | 1.195 | 2.219 | 1.195 | 1.135 |
| Total | 37.541 | 104.482 | 37.392 | 36.876 |

O pareamento conservador exigiu unicidade dos dois lados por ID de deputado, ano, mês, código do documento e parcela. Um segundo passe acrescentou quatro pares entre linhas ainda não pareadas, mantendo ID, ano, mês e parcela e usando o link do documento no lugar do código.

- Foram pareadas 28.846 linhas. Ainda ficaram 8.695 linhas da API sem par por esse método. A falta de par é inconclusiva, inclusive porque há códigos distintos entre as duas representações e documentos que aparecem em múltiplas linhas.
- Em 28.730 pares, o líquido tem a mesma magnitude e sinal oposto. Em 34 pares, o líquido é igual inclusive no sinal. Nos outros 82, a diferença de magnitude é de 1 a 5 centavos por par, somando R$ 2,50 em diferenças absolutas. Evite inverter indiscriminadamente todos os valores da API.
- O valor do documento difere em 87 pares, com diferença máxima de 5 centavos. A glosa difere em um par por 4 centavos.

Essas medidas descrevem cobertura e representação nas duas publicações da Câmara. O `ideDocumento` identifica o documento e pode corresponder a mais de um registro, conforme a [documentação dos campos da CEAP](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html).

### Revisão dos valores líquidos negativos do CSV

Em 26/11/2026, a auditoria do SQLite de 2026 encontrou 618 valores líquidos negativos em 127.479 registros. O cruzamento com o [CSV oficial](https://www.camara.leg.br/cotas/Ano-2026.csv.zip) confirmou os 618, preservando a multiplicidade e verificando ID, competência, rubrica, documento e valores em centavos. O CSV consultado era posterior à importação local e tinha dois registros negativos adicionais na rubrica de missão oficial.

- **Complementação do auxílio-moradia**: 602 registros com valor do documento positivo, glosa zero e líquido com sinal oposto ao documento.
- **Passagem aérea – RPA**: 10 registros com documento negativo e líquido igual ao documento menos a glosa.
- **Passagem aérea – missão oficial**: 6 registros locais, todos com documento positivo, glosa e restituição zero e líquido de sinal oposto. A soma é de −R$ 72.983,24. As médias por bancada foram reproduzidas diretamente do SQLite.

A [documentação da CEAP](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html) cita bilhetes de compensação como exemplo de lançamentos negativos em passagens. A causa contábil específica dos seis registros de missão oficial não foi confirmada. Para reproduzir o total líquido publicado, use `vlrLiquido` com o sinal original.

### Rubricas do seletor de despesas

O importador usa `txtDescricao` como tipo de despesa e `txtFornecedor` como nome do fornecedor. Em 26/11/2026, uma consulta somente leitura ao SQLite encontrou 21 rubricas entre 123.555 lançamentos de 2026 vinculados a deputados do cadastro atual. Desses lançamentos, 6.396 estavam em **Telefonia**. Os registros da companhia de energia e do condomínio observados para André Ferreira estavam em **Manutenção de Escritório de Apoio à Atividade Parlamentar**. Uma classificação mais específica exigiria informação adicional sobre o lançamento, pois a rubrica de manutenção também cobre outros gastos.

O CSV também fornece subcategoria em `txtDescricaoEspecificacao` para parte das despesas e trecho aéreo em `txtTrecho` quando informado. O importador atual ainda não guarda esses campos. Na amostra do CSV de 2026 conferida em 26/11/2026, os registros de energia e condomínio citados acima tinham a subcategoria vazia. [Dicionário de dados da Câmara](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html)

### Limites da cota e competência

A CEAP tem uma cota-base mensal por UF de representação, com adicionais em situações previstas na norma. O saldo geral pode ser usado nos meses seguintes do mesmo exercício. O direito à cota acompanha o exercício do mandato. Para reembolso, o prazo geral de apresentação dos comprovantes é de 90 dias após o fornecimento, por isso os totais de competências recentes podem mudar. [Ato da Mesa nº 43/2009, arts. 1º, 4º, 12 e 13](https://www2.camara.leg.br/legin/int/atomes/2009/atodamesa-43-21-maio-2009-588364-normaatualizada-cd-mesa.html)

O Ato da Mesa nº 244/2026 atualizou a cota-base em 20/02/2026. A tabela divulgada pela Câmara em novembro de 2026 vai de R$ 41.612,55 no DF a R$ 58.474,70 em RR. A análise histórica deve usar o limite vigente no período, com ajustes de exercício e adicionais quando aplicáveis. Para Rondônia, o valor de R$ 56.267,90 no guia da Câmara é consistente com a atualização aplicada às demais UFs. A página de posse 2027 apresenta R$ 52.267,09 para RO. [Ato do reajuste de 2026](https://www2.camara.leg.br/legin/int/atomes/2026/atodamesa-244-20-fevereiro-2026-798720-publicacaooriginal-178157-cd-mesa.html) [Tabela do guia da Câmara](https://www2.camara.leg.br/comunicacao/assessoria-de-imprensa/guia-para-jornalistas/cota-parlamentar)

**Combustíveis e Lubrificantes** tem limite próprio de R$ 9.392,00 por mês, sem acúmulo. Comparações com esse limite usam o mês de competência. Janelas de concentração em poucos dias usam a data de emissão e respondem a outra pergunta. [Ato da Mesa nº 43/2009, art. 2º, IX](https://www2.camara.leg.br/legin/int/atomes/2009/atodamesa-43-21-maio-2009-588364-normaatualizada-cd-mesa.html)

## Testes obrigatórios ao alterar o cliente

- Uma página sem `next`.
- Duas ou mais páginas preservando a ordem.
- Rejeição de link para outra origem.
- `codDocumento` textual e numérico.
- HTTP não bem-sucedido e cancelamento.
- HTTP 429 com recuperação, limite de repetição, pausa compartilhada, cancelamento da espera e carga parcial.

Fonte primária: [Swagger da API Dados Abertos da Câmara](https://dadosabertos.camara.leg.br/swagger/api.html).
