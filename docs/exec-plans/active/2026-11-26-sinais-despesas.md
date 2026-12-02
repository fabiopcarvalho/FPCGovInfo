# Sinais de despesas para conferência

**Proposta de implementação de 26 de novembro de 2026.**

## Objetivo

Encontrar padrões incomuns nas despesas parlamentares, mostrar os lançamentos que motivaram cada sinal e responder a perguntas com números e documentos rastreáveis.

## Evidência disponível

- O cache já armazena rubrica, valor líquido e valor do documento, fornecedor, identificador do documento, parcela, data de emissão e URL. A competência determina o período da CEAP. A data de emissão serve à análise de concentração diária de documentos. Um documento pode aparecer em vários registros da mesma despesa. [Dicionário de dados da Câmara](https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html)
- No SQLite consultado em 26/11/2026, os 58.192 lançamentos de **Combustíveis e Lubrificantes** do recorte de deputados do cadastro atual tinham data reconhecida pelo SQLite. 58.179 tinham URL preenchida. Oito combinações de deputado e código de documento não vazio e diferente de zero apareceram em mais de um lançamento. Datas reconhecidas e URLs preenchidas indicam disponibilidade de campo.
- Uma consulta exploratória somou os líquidos por deputado e data de emissão ao longo do exercício de 2026. O critério de três datas consecutivas com lançamentos e total de pelo menos R$ 1.000 retornou 5.568 janelas sobrepostas em 335 deputados. Esse resultado mede frequência do padrão bruto. O detector deve calibrar o limiar, contar documentos e consolidar janelas sobrepostas antes de apresentar sinais.
- Conforme a conferência do CSV oficial de 2026 em 26/11/2026, o arquivo usa `numEspecificacaoSubCota` e `txtDescricaoEspecificacao` para subcategoria, além de `txtTrecho` para passagens. O importador atual guarda a rubrica principal e o link da nota. Na amostra do arquivo, o trecho estava preenchido em 33 registros aéreos RPA e vazio em 218 registros aéreos de reembolso. A descrição da subcategoria dos exemplos de energia e condomínio estava vazia. A cobertura desses campos deve ser medida por categoria e exercício. [CSV anual da Câmara](https://www.camara.leg.br/cotas/Ano-2026.csv.zip)

## Entrega em etapas

### 1. Consultas configuráveis no aplicativo

- A seção **Deputados** do menu lateral reserva **Investigação** para a futura tela de consultas. A entrada fica desabilitada enquanto a tela estiver em preparação. O menu também reserva a mesma função em **Senadores** para quando houver dados integrados.
- A primeira entrega deve permitir combinar filtros sobre os dados locais do ano-base e mostrar os deputados que atendem aos critérios numa tabela ordenável. Apresentar os valores que explicam a inclusão de cada resultado e permitir chegar aos lançamentos de origem. A consulta tem parâmetros explícitos e execução local, sem uso de IA nesta etapa.

### 2. Detector local de combustíveis

- Calcular janelas móveis de 3 e 7 dias por deputado, pela data de emissão. Apresentar soma líquida em centavos, dias com lançamentos, quantidade de documentos e de registros e fornecedores. Consolidar janelas sobrepostas que representam o mesmo episódio e mostrar a janela mais intensa segundo a regra.
- Comparar o total com o histórico do próprio deputado e, quando houver amostra suficiente, com uma distribuição de janelas equivalentes de outros deputados no mesmo período. Exibir o tamanho e o recorte da amostra. Calibrar as regras por frequência de sinais e por revisão de exemplos, com os parâmetros consultáveis no resultado.
- Usar o [limite de combustíveis na CEAP](../../references/camara-api-contracts.md#limites-da-cota-e-competência) como contexto do total por competência. Atingir o limite mensal é uma observação distinta de concentrar documentos em uma janela de poucos dias.
- Usar a identidade do documento para contar comprovantes e preservar linhas para reproduzir o total publicado. Tratar códigos vazios ou não confiáveis como identidade desconhecida. Aplicar regras explícitas para lançamentos com data ausente, valores negativos e competência diferente da emissão.
- Integrar **Sinais para conferir** à área de investigação. Cada resultado deve trazer deputado, período, valor, comparação, motivo do sinal e acesso aos lançamentos específicos no detalhamento existente. Registrar a versão da regra e do conjunto importado para reproduzir o resultado.

### Possível evolução futura com linguagem natural

Começar com um assistente que chama consultas tipadas e somente leitura para listar sinais, comparar janelas e detalhar lançamentos. As funções calculam os valores, e o modelo transforma os resultados em uma explicação com fontes. A etapa agente coordena essas ferramentas em perguntas com várias etapas e pode ser adicionada quando a consulta local estiver validada.

### 3. Documentos e referências de preço

| Caso | Evidência necessária | Comparação |
|---|---|---|
| Combustível caro por litro | Tipo de combustível, quantidade, preço unitário, data e local da compra no comprovante | Preços observados na mesma semana, para o mesmo produto e município, com indicação da cobertura. [Série histórica da ANP](https://www.gov.br/anp/pt-br/centrais-de-conteudo/dados-abertos/serie-historica-de-precos-de-combustiveis) |
| Voo acima da faixa | Trecho, datas de emissão e embarque, classe, ida e volta, taxas e remarcações quando disponíveis | Bilhetes com condições e datas comparáveis. Usar o prazo até o embarque apenas quando as datas estiverem comprovadas. |
| Equipamento acima da faixa | Item, modelo, configuração, quantidade, preço unitário e serviços incluídos | Referências datadas com características equivalentes. Mostrar a faixa e as fontes utilizadas. |

Importar as subcategorias e os trechos antes de inferir a classificação a partir de PDFs. Quando faltarem campos, usar extração de texto e OCR nos comprovantes selecionados, preservando o vínculo com o documento. Usar RAG para recuperar trechos de notas fiscais, contratos e referências de preço quando forem necessários. A saída deve distinguir dado extraído, cálculo reproduzível e evidência insuficiente.

## Critérios de verificação

- Reproduzir manualmente exemplos de janelas com vários dias, mesmo documento em mais de uma linha, virada de mês, datas ausentes, restituições e janelas sobrepostas.
- Medir volume de sinais e revisar uma amostra incluindo despesas altas comuns e despesas com evidência insuficiente antes de definir padrões.
- Abrir cada resultado e conferir a soma com os lançamentos, preservando o recorte e os filtros da análise.
- Validar que perguntas com dados faltantes mostram a lacuna e que referências externas têm data, fonte e detalhamento suficiente para comparação.
