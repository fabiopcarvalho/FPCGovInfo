# Visualizador de comprovantes

**Entregue em 26 de novembro de 2026.**

## Objetivo

Abrir comprovantes da CEAP dentro do FPCGovInfo, nas despesas da janela principal e no detalhamento dos gráficos. A janela mostra o documento, a URL selecionável e o botão **Copiar URL**.

## Decisões

- Reaproveitar o endereço já salvo no SQLite. A base consultada tem 120.137 URLs preenchidas, todas em HTTPS no host `www.camara.leg.br`. Delas, 68.253 apontam para documentos e 51.884 para a página de nota fiscal eletrônica.
- Usar WebView2 para a apresentação de PDFs, imagens e páginas fiscais oficiais. Preservar a URL durante carregamento ou falha e manter a navegação do comprovante na janela.
- Validar os endereços de comprovante na interface e no visualizador. Links ausentes ou fora da origem da Câmara deixam a ação indisponível.

## Verificação

- [x] Os testes WPF exercitam as duas tabelas, a abertura pelo endereço da linha e o botão desabilitado quando falta o link.
- [x] A janela preservou o campo selecionável e o comando de cópia quando a prévia ficou indisponível. O teste com nota fiscal eletrônica da Câmara encerrou a espera e manteve a URL disponível.
- [x] Os lockfiles foram atualizados para WebView2 1.0.4370.26. A execução separada do teste do visualizador recebeu HTTP 200 para a nota de combustível em PDF, capturou a prévia WebView2 e confirmou a cópia. O harness passou com 81 testes.
