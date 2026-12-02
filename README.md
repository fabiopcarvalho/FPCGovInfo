# FPCGovInfo

Aplicativo desktop WPF para consultar deputados federais, senadores, despesas e proposições com assinatura. A aplicação permite pesquisar parlamentares, importar gastos por ano-base, abrir comprovantes, visualizar gráficos e guardar consultas locais.

## Requisitos

- Windows 10 ou superior.
- SDK .NET 10; a versão principal é fixada em [global.json](global.json).
- PowerShell 7 ou Windows PowerShell 5.1.
- Microsoft Edge WebView2 Runtime para a prévia de comprovantes.

## Executar

```powershell
./scripts/run.ps1
```

Na primeira abertura, a lista é obtida da API oficial. O cache local usa SQLite em `%LocalAppData%/FPCGovInfo/fpcgovinfo.db`. Se existir um `deputados-cache.json` da versão anterior, ele é importado automaticamente uma única vez e mantido intacto como backup legado.

O botão **Ajuda** à direita das abas e a tecla **F1** abrem o guia de dados, cota parlamentar, despesas, gráficos e comprovantes.
O ícone à esquerda de **FPCGovInfo** abre o menu lateral com o ano-base e o seletor **Visualização**. Em **Gastos**, acesse os gráficos das duas Casas. Em **Proposições**, selecione um parlamentar para ver as matérias que assinou, filtre por PL e abra a ficha oficial.
Na aba **Senadores**, use a busca ou o filtro de UF para selecionar um senador. **Carregar gastos** importa os lançamentos da CEAPS do ano-base e **Abrir** consulta o comprovante no Senado.

## Validar uma mudança

```powershell
./scripts/verify.ps1
```

Esse comando valida documentação e limites arquiteturais, restaura dependências em modo bloqueado, verifica formatação, compila Release sem avisos e executa os testes.

Quando um pacote for alterado:

```powershell
./scripts/verify.ps1 -UpdateLocks
```

Revise os `packages.lock.json` gerados e depois execute novamente sem `-UpdateLocks`.

## Mapa do repositório

- `API/`: contratos e clientes tipados da Câmara e do Senado.
- `Models/`: modelos de dados e cálculos puros.
- `Services/`: persistência, busca, mesclagem e casos de uso reutilizáveis.
- `ViewModels/`: estado observável e comandos da interface.
- `Presentation/`: diálogos e janelas específicos do WPF.
- `*.xaml` e `*.xaml.cs`: Views WPF; code-behind não contém regras de negócio.
- `tests/`: testes automatizados sem acesso real à rede.
- `scripts/`: entrada reproduzível para execução e validação.
- `docs/`: sistema de registro de arquitetura, produto, qualidade e planos.

Leia [AGENTS.md](AGENTS.md) para as regras operacionais e [docs/index.md](docs/index.md) para o conhecimento aprofundado.
