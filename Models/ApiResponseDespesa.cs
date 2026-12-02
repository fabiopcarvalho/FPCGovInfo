namespace FPCGovInfo.Models;

public sealed class ApiResponseDespesas : IPagedApiResponse<Despesa>
{
    public List<Despesa> Dados { get; set; } = [];

    public List<Link> Links { get; set; } = [];
}
