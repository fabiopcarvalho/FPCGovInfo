# Mapa de despesas do Brasil

**Entregue em 28 de novembro de 2026.**

## Objetivo

Adicionar um mapa às análises da Câmara e do Senado, com valor total ou média mensal por UF ou grande região e marcadores por UF para os parlamentares do Top N. Usar as mesmas fontes e filtros dos gráficos existentes.

## Regras e verificação

- Empacotar o GeoJSON simplificado das 27 UFs do IBGE. Executar o mapa localmente e usar as cinco grandes regiões oficiais.
- A média geográfica divide o total pelo número de competências distintas com registros na área. O Top N, inicializado em 10, ordena parlamentares com UF conhecida pelo total líquido dos filtros. Cada marcador mostra quantos selecionados pertencem à mesma UF. A UF vem do cadastro parlamentar.
- Preservar sinais, separar ausência e saldo zero e avisar quando faltar UF. Passar os filtros ao detalhamento de UF, região ou parlamentar. Preservar as rubricas próprias de cada Casa.
- Testar as regras, a interação da seleção e o carregamento WPF do mapa. Conferir visualmente com os dados locais e executar `./scripts/verify.ps1`.

## Resultado

- O mapa é uma opção comum aos gráficos das duas Casas. É exibido com o GeoJSON oficial incorporado, e os marcadores de uma mesma UF usam contagem e deslocamento visual para evitar sobreposição.
- Foi conferido o WPF com a base local da CEAPS de 2026. A média mensal apresentou as cinco regiões, e o Top 10 apresentou dez senadores distribuídos pelos marcadores de UF. As verificações também cobrem valores com sinal, meses distintos, detalhe e recorte por UF, Top configurável e dados fora do cadastro ou sem UF.
- O harness aprovou 119 testes e build Release sem avisos. A fonte e o carregamento da malha estão descritos na [arquitetura](../../ARCHITECTURE.md).
