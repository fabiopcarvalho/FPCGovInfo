namespace FPCGovInfo.ViewModels;

internal static class AjudaProcessoLegislativo
{
    private static readonly AjudaFonte Constituicao = new("Constituição Federal",
        new Uri("https://www.planalto.gov.br/ccivil_03/constituicao/constituicao.htm"));

    private static readonly AjudaFonte ProcessoFederal = new("Processo legislativo · Câmara dos Deputados",
        new Uri("https://www.camara.leg.br/entenda-o-processo-legislativo/"));

    private static readonly AjudaFonte LeiOrganicaSp = new("Lei Orgânica · Município de São Paulo",
        new Uri("https://www.saopaulo.sp.leg.br/atividade-legislativa/legislacao-2/lom/"));

    private static readonly AjudaFonte LeiOrganicaDf = new("Lei Orgânica · Distrito Federal",
        new Uri("https://www.cl.df.gov.br/pt/lei-organica"));

    private static readonly AjudaFonte ProcessoAlmg = new("Tramitação · Assembleia de Minas Gerais",
        new Uri("https://www.almg.gov.br/a-assembleia/entenda-a-assembleia/processo-legislativo/passo-a-passo-da-tramitacao/index.html"));

    public static AjudaTopico[] CriarTopicos() =>
    [
        new("Quem pode apresentar", "Quem pode apresentar um projeto de lei",
        [
            new("A matéria define a iniciativa", "Cada esfera legisla sobre as matérias da sua competência. Algumas propostas são reservadas a determinados autores. O projeto de lei orçamentária, por exemplo, é de iniciativa do Executivo."),
            new("Outras iniciativas", "Conforme o assunto e a esfera, comissões, Mesas Diretoras, órgãos como tribunais e cidadãos também podem propor leis nas hipóteses previstas. A iniciativa popular exige os requisitos da Constituição ou da legislação aplicável.")
        ],
        [Constituicao, LeiOrganicaSp, ProcessoAlmg, LeiOrganicaDf, ProcessoFederal])
        {
            Caminhos =
            [
                new("Municipal", new("Vereador ou prefeito", "Podem propor nas matérias em que têm iniciativa."),
                    [new("Câmara Municipal", "Recebe e delibera sobre o projeto.")],
                    new("Prefeito", "Recebe o texto aprovado para sanção ou veto.")),
                new("Estadual", new("Deputado estadual ou governador", "Podem propor nas matérias em que têm iniciativa."),
                    [new("Assembleia Legislativa", "Recebe e delibera sobre o projeto.")],
                    new("Governador", "Recebe o texto aprovado para sanção ou veto.")),
                new("Distrito Federal", new("Deputado distrital ou governador do DF", "O DF reúne competências estaduais e municipais."),
                    [new("Câmara Legislativa do DF", "Recebe e delibera sobre o projeto.")],
                    new("Governador do DF", "Recebe o texto aprovado para sanção ou veto.")),
                new("Federal", new("Deputado federal, senador ou presidente", "Entre os autores previstos na Constituição."),
                    [new("Câmara e Senado", "Em regra, uma Casa inicia e a outra revisa.")],
                    new("Presidente da República", "Recebe o texto aprovado para sanção ou veto."))
            ]
        },
        new("Redação no Legislativo", "Como o Legislativo prepara uma proposta",
        [
            new("Da ideia à minuta", "Um gabinete pode transformar uma demanda em texto com sua assessoria e também solicitar apoio técnico à Casa. A consultoria pode pesquisar leis e projetos em andamento, indicar obstáculos jurídicos e preparar uma minuta, uma versão de trabalho do texto."),
            new("Da minuta ao protocolo", "O parlamentar avalia a minuta e pode ajustar o texto, apresentá-lo como projeto ou deixar a ideia em estudo. A autoria formal aparece no registro da proposição. A análise pela Comissão de Constituição e Justiça ocorre na tramitação, quando prevista no rito."),
            new("Consultorias locais", "São Paulo, Minas Gerais e o Distrito Federal são exemplos de estruturas de apoio. Em outros municípios e estados, a equipe e o tipo de apoio disponível dependem da Câmara Municipal ou da Assembleia Legislativa.")
        ],
        [
            new("Consultoria Legislativa · Câmara dos Deputados", new Uri("https://www2.camara.leg.br/a-camara/estruturaadm/consultoria-geral/consultoria-legislativa")),
            new("Como o gabinete solicita apoio · Câmara", new Uri("https://www.camara.leg.br/internet/servicos-tic/atv-parlamentar-ficha-sisconle.htm")),
            new("Guia do parlamentar · Senado, seção 10.1", new Uri("https://www2.senado.leg.br/bdsf/bitstream/handle/id/600820/Guia_parlamentar_2023-2027.pdf?isAllowed=y&sequence=1")),
            new("Consultoria · Câmara Municipal de São Paulo", new Uri("https://www.saopaulo.sp.leg.br/institucional/consultoria-tecnico-legislativa/")),
            new("Consultoria · Assembleia de Minas Gerais", new Uri("https://www.almg.gov.br/legislacao-mineira/DLB/2831/2023/")),
            new("Consultoria Legislativa · Câmara Legislativa do DF", new Uri("https://www.cl.df.gov.br/conlegis")),
            new("Reportagem e infográfico de 2014 · Agência Pública", new Uri("https://apublica.org/2014/03/redatores-anonimos-de-leis/"))
        ])
        {
            Caminhos =
            [
                new("Câmara dos Deputados", new("Deputado federal", "Define a ideia e pode pedir apoio."),
                    [new("Assessores do gabinete", "Desenvolvem e ajustam a proposta com o deputado."),
                     new("Consultoria Legislativa da Câmara", "Pode pesquisar o tema, orientar e redigir uma minuta.")],
                    new("Decisão do deputado", "Revê a minuta e decide se apresenta o projeto.")),
                new("Senado Federal", new("Senador", "Desenvolve a ideia com o gabinete."),
                    [new("Apoio da Conleg", "A Consultoria Legislativa pode estudar o tema e elaborar uma minuta.")],
                    new("Decisão do senador", "Revê a minuta e decide se apresenta ao Senado.")),
                new("Câmara Municipal", new("Vereador", "Pode desenvolver a ideia com sua assessoria."),
                    [new("Apoio da Casa, quando disponível", "Na Câmara de São Paulo, consultoria e procuradoria ajudam a aperfeiçoar propostas.")],
                    new("Decisão do vereador", "Pode apresentar o projeto na Câmara Municipal.")),
                new("Assembleia Legislativa", new("Deputado estadual", "Pode desenvolver a ideia com seu gabinete."),
                    [new("Apoio da Assembleia", "Em Minas Gerais, a Consultoria Temática pode elaborar minutas de proposições.")],
                    new("Decisão do deputado", "Pode apresentar o projeto na Assembleia Legislativa.")),
                new("Câmara Legislativa do DF", new("Deputado distrital", "Desenvolve uma proposta sobre matéria do DF."),
                    [new("Apoio da Conlegis", "A Consultoria Legislativa pode orientar e elaborar uma minuta.")],
                    new("Decisão do deputado", "Pode apresentar o projeto na Câmara Legislativa do DF."))
            ]
        },
        new("Redação no Executivo", "Como o Executivo prepara uma proposta",
        [
            new("Da secretaria ao envio", "A equipe responsável pela política pública pode elaborar a minuta e a justificativa. A análise jurídica verifica a competência, a iniciativa e a redação. Conforme as regras locais e o impacto da proposta, também pode haver análise de orçamento e coordenação entre órgãos."),
            new("Quem encaminha à Casa", "A iniciativa formal é do chefe do Executivo nas propostas de sua autoria. O órgão que escreveu a minuta e o órgão que fez a revisão podem aparecer na documentação que acompanha o projeto. Os nomes das unidades e as etapas internas variam entre os governos.")
        ],
        [
            Constituicao,
            new("Preparação de propostas · Prefeitura de São Paulo", new Uri("https://legislacao.prefeitura.sp.gov.br/portaria-secretaria-do-governo-municipal-612-de-31-de-outubro-de-2001/consolidado")),
            new("Preparação de propostas · Governo de Minas Gerais", new Uri("https://www.almg.gov.br/legislacao-mineira/DEC/48936/2024/")),
            new("Preparação de propostas · Governo do DF", new Uri("https://www.sinj.df.gov.br/sinj/Norma/71524976fde14c33b7e057ad6fe8b612/Decreto_43130_23_03_2022.html")),
            new("Decreto 12.002/2024 · Executivo federal", new Uri("https://www.planalto.gov.br/ccivil_03/_ato2023-2026/2024/decreto/d12002.htm"))
        ])
        {
            Caminhos =
            [
                new("Prefeitura", new("Secretaria municipal", "Pode preparar o texto e justificar a proposta."),
                    [new("Revisão na prefeitura", "O jurídico e outros órgãos analisam conforme as regras locais.")],
                    new("Prefeito", "Encaminha o projeto à Câmara Municipal.")),
                new("Governo estadual", new("Secretaria estadual", "A área responsável pode preparar a minuta."),
                    [new("Revisão no governo", "Os órgãos técnicos e jurídicos previstos no rito avaliam o texto.")],
                    new("Governador", "Encaminha o projeto à Assembleia Legislativa.")),
                new("Governo do DF", new("Secretaria ou órgão distrital", "Prepara a proposta de sua área."),
                    [new("Revisão no GDF", "A Consultoria Jurídica do DF examina legalidade, constitucionalidade e redação.")],
                    new("Governador do DF", "Encaminha o projeto à Câmara Legislativa do DF.")),
                new("Governo federal", new("Ministério responsável", "A equipe prepara o texto e o ministro o encaminha à Presidência."),
                    [new("Análise na Casa Civil", "A proposta passa por análise de mérito e jurídica, conforme o Decreto 12.002/2024.")],
                    new("Presidente da República", "Encaminha o projeto à Câmara dos Deputados."))
            ]
        },
        new("Da proposta à lei", "O que acontece depois do protocolo",
        [
            new("Comissões e votação", "A comissão de Constituição e Justiça ou equivalente costuma examinar a constitucionalidade e a legalidade. Comissões temáticas avaliam o conteúdo. Em alguns ritos, comissões podem decidir em caráter conclusivo, com possibilidade de recurso ao plenário. Consulte o regimento da Casa para saber as etapas e os quóruns."),
            new("Câmara e Senado alternam papéis", "Um projeto de deputado federal começa na Câmara. Um de senador começa no Senado. Se a Casa revisora alterar o texto, ele volta à Casa de origem. A rejeição pela Casa revisora leva ao arquivamento."),
            new("Sanção, veto e publicação", "O Executivo pode sancionar ou vetar, total ou parcialmente. O Legislativo pode manter ou derrubar o veto conforme suas regras. Após a promulgação e publicação, a lei entra em vigor na data prevista. Propostas de emenda à Constituição seguem rito próprio.")
        ],
        [ProcessoFederal, Constituicao, LeiOrganicaSp, ProcessoAlmg, LeiOrganicaDf])
        {
            Caminhos =
            [
                new("Município, estado e DF", new("Projeto protocolado", "A Câmara Municipal, a Assembleia ou a Câmara Legislativa recebe o texto."),
                    [new("Análise e deliberação", "Comissões e votação conforme o regimento da própria Casa.")],
                    new("Se aprovado", "Segue ao prefeito ou governador para sanção ou veto.")),
                new("União", new("Casa de origem", "Câmara ou Senado analisa e delibera. Aprovado, envia à outra Casa."),
                    [new("Casa revisora", "Pode aprovar, rejeitar ou emendar. Se emendar, devolve à origem.")],
                    new("Se aprovado pelo Congresso", "Segue à Presidência para sanção ou veto.")),
                new("Se houver veto", new("Chefe do Executivo", "Comunica o veto e suas razões ao Legislativo."),
                    [new("Legislativo revê o veto", "Pode mantê-lo ou derrubá-lo. Na União, o Congresso decide em sessão conjunta.")],
                    new("Resultado", "Veto mantido exclui o trecho vetado. Se derrubado, o texto correspondente segue para promulgação."))
            ]
        }
    ];
}
