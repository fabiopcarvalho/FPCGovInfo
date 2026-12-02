# Aba de senadores

Listar senadores em exercício com busca e UF, mostrar os lançamentos do senador selecionado e importar a CEAPS pelo ano-base compartilhado. Usar as duas APIs públicas descritas nos [contratos do Senado](../../references/senado-dados-abertos.md).

- [x] Integrar cadastro e carga anual tipados. Guardar as fontes do Senado em tabelas próprias no SQLite, com substituição transacional por exercício.
- [x] Ligar a aba ao ano-base e à seleção, com tema, situação da carga e totais do recorte.
- [x] Consultar comprovantes sob demanda, validar a linha e o número da nota e abrir o PDF no visualizador. Quando falta vínculo inequívoco, o diálogo exibe a situação e deixa o endereço de consulta copiável.
- [x] Cobrir os contratos, a migração, o filtro, a troca de ano e os comandos no harness. A integração com a fonte real importou 81 senadores e 17.388 despesas de 2026 num banco temporário, somou R$ 28.671.222,51 e resolveu o PDF oficial da nota 15726.
