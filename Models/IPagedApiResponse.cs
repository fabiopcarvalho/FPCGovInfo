namespace FPCGovInfo.Models;

public interface IPagedApiResponse<T>
{
    List<T> Dados { get; set; }

    List<Link> Links { get; set; }
}
