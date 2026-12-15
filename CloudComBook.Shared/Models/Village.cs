// Village.cs
namespace CloudComBook.Shared.Models;

public class Village
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public int? CommunityId { get; set; }
    public int? StarostynDistrictId { get; set; }
}
