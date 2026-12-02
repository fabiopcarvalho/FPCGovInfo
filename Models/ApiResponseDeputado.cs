namespace FPCGovInfo.Models;

public sealed class ApiResponseDeputado : IPagedApiResponse<Deputado>
{
    public List<Deputado> Dados { get; set; } = [];

    public List<Link> Links { get; set; } = [];
}
