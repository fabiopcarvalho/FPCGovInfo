# Gráficos de proposições

Os atalhos de Deputados e Senadores no modo Proposições abrem a mesma janela com os dados da Casa e do ano-base. As ilustrações da interface estão em um recurso de imagem único. Os nove grupos temáticos navegam pelas classificações publicadas. O centro alterna entre pizza, barras e tabela com o total de vínculos e os participantes do mesmo recorte.

Os dados capturados vêm do SQLite. Referências com vários temas e múltiplos autores contam uma vez para cada parlamentar e matéria no recorte. O rodapé mostra a cobertura da consulta, da classificação e dos arquivos. [Regras e cobertura](../../references/proposicoes.md#gráficos-de-participação).

Os testes validam as duas entradas sem iniciar consultas remotas, a mudança de grupo e tema oficial, a alternância dos formatos, a imagem incorporada e a deduplicação com coautorias e categorias sobrepostas. `./scripts/verify.ps1` aprovado com 125 testes, com build Release sem avisos.
