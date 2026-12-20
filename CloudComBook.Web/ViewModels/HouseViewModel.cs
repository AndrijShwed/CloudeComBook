using CloudComBook.Shared.Filters;
using CloudComBook.Shared.Models;
using CloudComBook.Web.Services;

namespace CloudComBook.Web.ViewModels;

public class HouseViewModel : BaseViewModel
{
    private readonly ApiService _api;

    public HouseViewModel(ApiService api)
    {
        _api = api;
    }

    public HouseFilter Filter { get; } = new();

    public List<House> Houses { get; private set; } = new();

    public List<Village> Villages { get; private set; } = new();

    public List<VillageStreet> VillageStreets { get; private set; } = new();

    private bool _loading;

    public bool Loading
    {
        get => _loading;
        set => SetProperty(ref _loading, value);
    }

    public async Task InitializeAsync()
    {
        Villages = await _api.GetVillagesAsync();
        VillageStreets = await _api.GetVillageStreetsAsync();
    }

    public List<VillageStreet> GetStreetsForVillage(int? villageId) =>
        villageId == null
            ? new List<VillageStreet>()
            : VillageStreets.Where(vs => vs.VillageId == villageId && vs.IsActive).ToList();

    public async Task LoadHousesAsync()
    {
        Loading = true;

        Houses = await _api.GetHouseAsync(Filter);

        Loading = false;
    }

    public void OnVillageChanged(int? villageId)
    {
        Filter.VillageId = villageId;
        Filter.StreetId = null;
        Filter.HouseNumb = null;
        Houses = new List<House>();
    }

    public async Task OnStreetChangedAsync(int? streetId)
    {
        Filter.StreetId = streetId;
        Filter.HouseNumb = null;

        var villageStreet = VillageStreets.FirstOrDefault(
            vs => vs.VillageId == Filter.VillageId && vs.StreetId == streetId && vs.IsActive);

        Houses = villageStreet == null
            ? new List<House>()
            : (await _api.GetHousesByVillageStreetIdAsync(villageStreet.Id))
                .OrderBy(h => GetHouseNumberSortKey(h.NumbOfHouse))
                .ThenBy(h => h.NumbOfHouse, StringComparer.OrdinalIgnoreCase)
                .ToList();
    }

    private static int GetHouseNumberSortKey(string? numb)
    {
        if (string.IsNullOrWhiteSpace(numb))
            return int.MaxValue;

        var digits = new string(numb.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, out var n) ? n : int.MaxValue;
    }

    public void ClearFilter()
    {
        
        Filter.VillageId = null;
        Filter.StreetId = null;
        Filter.HouseNumb = string.Empty;
       
        Filter.StarostynDistrictId = null;

        Houses = new List<House>();
        
    }

    public void OnDistrictChanged(int? districtId)
    {
        Filter.StarostynDistrictId = districtId;

        Filter.VillageId = null;
        Filter.StreetId = null;
        Filter.HouseNumb = null;

        Houses = new List<House>();
    }
}