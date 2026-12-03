using System.Globalization;

using FPCGovInfo.Models;
using FPCGovInfo.Services;

namespace FPCGovInfo.ViewModels;

internal static class AjudaConteudo
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly AjudaFonte PortalDespesas = new("Gastos dos deputados federais",
        new Uri("https://www.camara.leg.br/transparencia/gastos-parlamentares/"));

    private static readonly AjudaFonte CamposCeap = new("Dicionário de dados da CEAP",
        new Uri("https://dadosabertos.camara.leg.br/howtouse/2023-12-26-dados-ceap.html"));

    private static readonly AjudaFonte Regulamento = new("Regulamento da CEAP · Ato da Mesa nº 43/2009",
        new Uri("https://www2.camara.leg.br/legin/int/atomes/2009/atodamesa-43-21-maio-2009-588364-normaatualizada-cd-mesa.html"));

    private static readonly AjudaFonte TabelaCotas = new("Tabela oficial da cota por UF",
        new Uri("https://www2.camara.leg.br/comunicacao/assessoria-de-imprensa/guia-para-jornalistas/cota-parlamentar"));

    public static AjudaTopico[] CriarTopicos(int anoCeap)
    {
        var arquivoCsv = CeapExpenseImporter.FonteCsv(anoCeap);
        var vigencia = CotaBaseCeap.Vigencia.ToString("dd/MM/yyyy", Brasil);
        var vigenciaSenado = CotaBaseCeaps.Vigencia.ToString("dd/MM/yyyy", Brasil);
        var limiteCombustiveis = CotaBaseCeap.LimiteMensalCombustiveis.ToString("C2", Brasil);
        return
        [
            new("Primeiros passos", "Consultar deputados e despesas",
            [
                new("Encontre um deputado", "Use a busca por nome, sigla do partido, UF, e-mail ou ID. Clique no cabeçalho de uma coluna para ordenar, como por média mensal, cota-base ou total negativo. A coluna Links reúne a página oficial, o partido e a foto."),
                new("Veja os lançamentos", "Ao selecionar um deputado, as despesas dele aparecem no painel inferior. O rodapé mostra a quantidade e a soma líquida das linhas exibidas. Arraste o separador entre as tabelas para ajustar o espaço de cada uma."),
                new("Use o menu lateral", "Clique no ícone à esquerda de FPCGovInfo para abrir o menu. Para recolher, clique de novo no ícone ou fora do painel. Selecione o Ano-base e escolha Gastos ou Proposições em Visualização. Em Gastos, use Abrir gráficos na seção da Casa. A opção Investigação está em preparação."),
                new("Escolha o ano-base", "O seletor do menu define o exercício das despesas, dos totais e dos gráficos. A lista continua usando o cadastro atual de deputados. Um ano sem importação pode aparecer sem despesas. Use Carregar despesas para importar o exercício escolhido."),
                new("Senadores", "O cadastro acompanha o ano-base. Se o Senado ainda não publicou a lista em exercício daquele ano, a tabela indica Lista indisponível. Filtre por UF ou use a busca. Carregar gastos importa a CEAPS do exercício. Na coluna Comprovante, Abrir consulta a nota. Se houver falha, o diálogo mostra o motivo e o endereço da consulta oficial para copiar.")
            ],
            [PortalDespesas]),
            new("Fontes e atualização", "De onde vêm os dados",
            [
                new("Lista de deputados", "A lista vem da API de Dados Abertos da Câmara. O aplicativo percorre as páginas do cadastro corrente. Os 513 correspondem ao retrato atual exibido na tela. Consultas que incluem outras legislaturas podem devolver mais nomes."),
                new("Arquivo oficial de despesas", $"A Câmara consolida no CSV anual os registros da Cota para o Exercício da Atividade Parlamentar (CEAP). Os gabinetes registram despesas e comprovantes no CotasNet. O arquivo de {anoCeap} está em {arquivoCsv.AbsoluteUri}."),
                new("Como funciona a carga", "Carregar despesas baixa o ZIP do ano-base e importa o CSV no SQLite. Uma nova importação substitui os registros somente daquele exercício. Se a carga falhar ou for cancelada antes de concluir, o aplicativo conserva a versão anterior. O rodapé mostra o ano, a data da importação e a contagem do arquivo importado."),
                new("Cobertura dos registros", "A contagem da importação inclui registros atribuídos por ID. O gráfico e a lista se concentram nos deputados do cadastro atual. Linhas sem identificador de deputado são contabilizadas na importação, e o rodapé também mostra quantos deputados do cadastro têm despesas carregadas."),
                new("Total líquido da CEAP importada", "O valor no cabeçalho soma os lançamentos importados para deputados no exercício exibido, inclusive quem saiu do mandato e os ajustes negativos. Ele acompanha a data da importação mostrada no rodapé e é independente dos filtros da lista. A Câmara publica seu próprio consolidado no Portal da Transparência."),
                new("API e cache local", "O banco fica em %LocalAppData%/FPCGovInfo/fpcgovinfo.db. Antes da primeira importação anual, o aplicativo pode consultar a despesa individual pela API. A consulta individual usa os seis meses anteriores quando o período é omitido. CSV e API podem divergir em cobertura, data de atualização e sinal dos valores. Se a Câmara limitar as requisições, o aplicativo mantém os dados já carregados.")
            ],
            [
                new($"CSV oficial de {anoCeap} (ZIP)", arquivoCsv),
                new("Dados Abertos da Câmara", new Uri("https://dadosabertos.camara.leg.br/")),
                CamposCeap,
                new("Sistema CotasNet", new Uri("https://www.camara.leg.br/internet/servicos-tic/cotas-ficha-cotasnet.htm"))
            ]),
            new("Cota parlamentar", "Cota mensal, saldo e limites",
            [
                new("Cota-base mensal", $"A CEAP cobre despesas do mandato por reembolso ou por débito direto. O valor de referência depende da UF pela qual o deputado foi eleito. A tabela entrou em vigor em {vigencia}. Adicionais por cargo, tempo de exercício e saldo acumulado podem alterar o valor disponível para cada pessoa."),
                new("Cota-base dos senadores", $"A coluna na aba Senadores usa a tabela de referência da CEAPS por UF, vigente desde {vigenciaSenado}. Esse valor representa a cota mensal de referência. O saldo individual depende do período, da utilização e dos ajustes previstos pelo Senado."),
                new("O saldo geral acumula dentro do ano", "O valor-base mensal continua igual enquanto a tabela está vigente. Se sobram R$ 5.000 em um mês, esse saldo pode se somar à cota do mês seguinte, no mesmo exercício financeiro. Ao mudar de exercício, a sobra anterior deixa de ficar disponível."),
                new("Combustível tem limite próprio", $"Combustíveis e lubrificantes têm um limite de {limiteCombustiveis} por mês de competência. A sobra desse limite específico expira no fim de cada mês. Use a competência para analisar o teto e a data de emissão para investigar notas concentradas em poucos dias."),
                new("Prazo e comparações", "O prazo geral de apresentação de comprovantes é de 90 dias após o fornecimento. Meses recentes podem ganhar lançamentos depois da consulta. Para comparar exercícios ou estimar saldo, considere a tabela vigente em cada período e os ajustes individuais.")
            ],
            [TabelaCotas, Regulamento, new("Reajuste de 2026 · Ato da Mesa nº 244/2026",
                new Uri("https://www2.camara.leg.br/legin/int/atomes/2026/atodamesa-244-20-fevereiro-2026-798720-publicacaooriginal-178157-cd-mesa.html")),
                new("Tabela da CEAPS · Senado", new Uri("https://www.senado.leg.br/transparencia/SECRH/BASF/Anexo/A_01_2025_1761064.PDF"))],
            ExibeTabelaCotas: true),
            new("Leitura das despesas", "Como ler a lista e os valores",
            [
                new("Competência e emissão", "Ano e mês identificam a competência financeira em que a despesa afeta a cota. Data do documento identifica quando o comprovante foi emitido. As duas datas podem cair em meses diferentes."),
                new("Valor do documento, glosa e líquido", "Valor documento é o valor de face informado. Glosa é a parte retida, fora da cobertura da cota. Valor líquido é o efeito financeiro publicado na CEAP e é o valor somado no aplicativo. A parcela identifica registros de um reembolso parcelado."),
                new("Média mensal e meses declarados", "A média divide o total líquido pelos meses de competência distintos que têm registros. Meses sem registros ficam fora da média. Em Meses declarados, 5/11 significa cinco competências com registros entre os onze meses decorridos do ano. Para anos encerrados, o denominador é 12."),
                new("Situação das despesas", "Com dados indica registros carregados. Sem registros indica resultado vazio da fonte consultada. Pendente indica consulta ainda por fazer e Falha na consulta indica uma tentativa que falhou. Use Só falhas de despesas para localizar esse último grupo."),
                new("Categoria e fornecedor", "O filtro usa as rubricas da Câmara que aparecem nos dados carregados. Telefonia tem categoria própria. Contas de energia ou condomínio podem estar em Manutenção de escritório. Nesse caso, abra o detalhamento e busque pelo fornecedor.")
            ],
            [CamposCeap]),
            new("Valores negativos", "O que significa um valor negativo",
            [
                new("Como entra na soma", "O aplicativo mantém o sinal do valor líquido publicado. Um lançamento de −R$ 200,00 reduz em R$ 200,00 o total líquido do recorte. A Câmara cita compensações de passagens aéreas como exemplo. Para identificar o motivo de um lançamento específico, confira a rubrica e o comprovante."),
                new("Localize o lançamento", "Em Deputados e Senadores, Só despesas negativas filtra a lista superior para quem tem pelo menos um lançamento negativo. Total negativo soma somente esses lançamentos por parlamentar. Só lançamentos negativos filtra a tabela inferior da pessoa selecionada e atualiza a contagem e a soma no rodapé."),
                new("Nos gráficos", "As somas líquidas mantêm os sinais. A pizza usa os totais positivos para formar fatias, enquanto a tabela pode mostrar também os totais zerados e negativos do recorte.")
            ],
            [CamposCeap, PortalDespesas]),
            new("Gráficos e filtros", "Comparar gastos por partido ou parlamentar",
            [
                new("Recorte e corte sugerido", "Abra os gráficos de Deputados ou Senadores pelo menu lateral. Escolha ano, mês, partido e categoria. Agrupar por alterna entre Partido e o parlamentar da Casa. A sugestão seleciona até dez grupos conforme o recorte. Digite um valor para usar corte manual e 0 para incluir todos os grupos com registros. Usar sugestão volta ao corte automático."),
                new("Categorias de cada Casa", "O atalho Viagens reúne passagens e hospedagem nos gráficos da Câmara. No Senado, Passagens aéreas, aquáticas e terrestres nacionais tem rubrica própria. Locomoção, hospedagem, alimentação, combustíveis e lubrificantes é uma rubrica única da CEAPS. Use o detalhamento e os comprovantes para localizar lançamentos de combustível dentro dela."),
                new("Ranking", "Cada barra representa um partido ou parlamentar. A média por deputado usa a bancada do cadastro atual da Câmara, e a média por senador usa a bancada no cadastro oficial do ano-base. Ambas incluem integrantes sem registros na categoria. Desmarque a opção para ver o total do partido. Use Menores valores primeiro para inverter a ordem."),
                new("Composição em pizza", "O gráfico mostra a participação nos totais positivos. Fatias por categoria detalha as rubricas dentro dos grupos selecionados. Quando há muitas fatias, os menores totais positivos são reunidos em Demais."),
                new("Evolução mensal", "Os grupos são selecionados pelo total no período. As barras mostram quanto cada um gastou em cada competência. Use Anterior e Próxima para percorrer os grupos quando o gráfico tem mais de uma página."),
                new("Limite mensal", "O gráfico conta quantos grupos passaram no corte em cada mês. Com um corte manual positivo, entram os totais estritamente acima do valor digitado. A tabela identifica os partidos ou parlamentares e os respectivos totais líquidos."),
                new("Mapa do Brasil", "Compare o total ou a média mensal por estado ou grande região. A média usa os meses de competência com registros na área. Em Top gastos, cada marcador indica quantos dos parlamentares selecionados pertencem àquela UF. O padrão é 10. Digite 0 para incluir todos com UF válida. Clique em uma área para filtrar a tabela. A UF vem do cadastro do parlamentar."),
                new("Cobertura do Senado", "Os gráficos usam os lançamentos vinculados ao cadastro oficial do ano-base. O cabeçalho informa o subtotal vinculado e os lançamentos e valores fora do cadastro. O total anual da tela principal inclui todos os registros importados.")
            ],
            [PortalDespesas, new("Dados abertos da CEAPS · Senado",
                new Uri("https://www12.senado.leg.br/dados-abertos/conjuntos?grupo=senadores&portal=Administrativo"))]),
            new("Detalhes e comprovantes", "Conferir os lançamentos de um resultado",
            [
                new("Abra a linha do gráfico", "Dê duplo clique em um deputado, senador ou partido na tabela Resultados ou selecione a linha e clique em Ver despesas. O detalhamento herda ano, categoria e mês da linha, quando ela é mensal. Na visão de partido, cada lançamento indica o parlamentar."),
                new("Refine a tabela de detalhes", "Busque por parlamentar, fornecedor ou documento. Você também pode filtrar por mês, categoria ou Só negativos. Clique nos cabeçalhos para ordenar. A ordem se mantém quando os filtros locais mudam, e o rodapé mostra a soma dos registros visíveis."),
                new("Veja o documento oficial", "Clique em Abrir na coluna Comprovante. Para deputados, o endereço vem do campo urlDocumento do CSV, e o botão fica desabilitado quando falta um link válido. Para senadores, o sistema consulta a nota no portal do Senado. Use Copiar URL sob a área da prévia para guardar o endereço oficial, inclusive quando a prévia ou a consulta falhar."),
                new("Confira o que foi comprado", "O CSV informa valores agregados do lançamento e o fornecedor. Use o comprovante para verificar detalhes como item, quantidade ou preço unitário, quando constarem no documento. Uma sequência de notas próximas no tempo é um ponto de partida para conferência.")
            ],
            [CamposCeap, PortalDespesas]),
            new("Proposições", "Consultar proposições com assinatura",
            [
                new("Compare dentro da mesma Casa", "Em Visualização, selecione Proposições e use as abas Deputados e Senadores. Clique em um cabeçalho para ordenar ou em uma contagem para mostrar as matérias correspondentes na tabela inferior. Use Assinadas para voltar à lista geral. Só projetos de lei (PL) restringe essa lista. Cada matéria inclui ementa, papel registrado e ficha oficial."),
                new("Câmara", "A primeira abertura baixa os arquivos oficiais de proposições, assinaturas e temas do ano-base. O aplicativo agrupa pelo ID oficial e conta uma matéria por deputado no cadastro exibido. A data é a de apresentação. O rodapé indica cobertura parcial quando os arquivos têm vínculos sem a respectiva matéria."),
                new("Senado", "Selecione um senador para consultar as matérias, os temas e a ordem de assinatura publicados pela API. Sem classificação publicada indica que o Senado forneceu o detalhe sem temas. Use Carregar temas para retomar uma consulta interrompida."),
                new("Carga geral do Senado", "Carregar todos os senadores completa as proposições e os detalhes do cadastro oficial do ano-base, inclusive os itens fora dos filtros visuais. A carga salva o progresso no SQLite. O mesmo botão retoma o que ficou pendente. Atualizar selecionado reconsulta um parlamentar."),
                new("Gráficos de proposições", "Com Proposições selecionado, abra os gráficos de Deputados ou Senadores pelo menu lateral. Clique em um grupo ilustrado ou escolha um tema oficial na lista central. Clique no nome de um parlamentar na pizza, nas barras ou na tabela para abrir as matérias do recorte. Use Abrir para consultar a ficha oficial e Voltar para restaurar o gráfico."),
                new("Como ler a contagem", "Assinadas conta uma matéria por parlamentar. PLs em primeira assinatura conta apenas projetos de lei com ordem 1 na fonte oficial. Em um projeto coletivo, isso identifica quem assina primeiro. PLs em outras assinaturas conta as ordens a partir de 2. Um traço nas colunas de ordem indica dado indisponível. Um asterisco indica que a contagem é parcial porque há PLs sem ordem disponível."),
                new("Atuação legislativa", "Escolha a aba Câmara ou Senado, abra Atuação legislativa e selecione um indicador. Clique no cabeçalho Registros para ordenar. Clique no número para ver os atos ou vínculos e abrir a fonte oficial. Nas comissões, o total considera colegiados distintos e a lista mostra cada período como titular ou suplente."),
                new("Carregar todos os indicadores", "Use o botão em Atuação legislativa para consultar todo o cadastro da Casa e do ano-base. A carga completa as assinaturas exigidas pelos indicadores e grava o progresso no SQLite. É possível trocar de indicador durante a carga. Use Cancelar para interromper e o mesmo botão para retomar."),
                new("Votos, frequência e desfechos", "Na Câmara, Faltas conta dias com ausência, incluindo as justificadas. No Senado, Comparecimento em votações separa Não compareceu e Presente sem voto. Os votos efetivamente registrados aparecem em Votos nominais. Para frequência por sessão e justificativas do Senado, use o guia de assiduidade. Os desfechos usam os PLs assinados do ano-base e mostram a decisão registrada na Casa ou a lei identificada.")
            ],
            [
                new("Arquivos oficiais da Câmara", new Uri("https://dadosabertos.camara.leg.br/swagger/api.html#staticfile")),
                new("API legislativa do Senado", new Uri("https://legis.senado.leg.br/dadosabertos/v3/api-docs"))
            ]),
            .. AjudaProcessoLegislativo.CriarTopicos()
        ];
    }
}
