namespace CloudComBook.Shared.Models;

public class Apartment
{
    public int Id { get; set; }
    public int HouseId { get; set; }

    public string ApartmentNumber { get; set; } = string.Empty;

    public int? TotalRooms { get; set; }
    public decimal? TotalArea { get; set; }
    public decimal? LivingArea { get; set; }

    public string? HouseNumber { get; set; }
    public int? VillageStreetId { get; set; }
    public string? VillageName { get; set; }
    public string? StreetName { get; set; }

    public int ResidentsCount { get; set; }
}