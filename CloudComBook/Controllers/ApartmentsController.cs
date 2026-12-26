using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using CloudComBook.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace CloudComBook.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Authorize(Roles = "reader,user,admin")]
public class ApartmentsController : ControllerBase
{
    private readonly IApartmentRepository _repo;
    private readonly IHouseRepository _houses;
    private readonly IAuditService _audit;

    public ApartmentsController(
        IApartmentRepository repo,
        IHouseRepository houses,
        IAuditService audit)
    {
        _repo = repo;
        _houses = houses;
        _audit = audit;
    }

    [HttpGet("by-house/{houseId}")]
    public async Task<IActionResult> GetByHouse(int houseId)
    {
        var house = await _houses.GetByIdAsync(houseId);
        if (house == null)
            return NotFound(new { message = "Будинок не знайдено." });

        if (!string.Equals(house.BuildingType, "apartment",
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "Цей будинок не позначений як багатоквартирний."
            });
        }

        return Ok(await _repo.GetByHouseIdAsync(houseId));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var apartment = await _repo.GetByIdAsync(id);

        return apartment == null
            ? NotFound()
            : Ok(apartment);
    }

    [Authorize(Roles = "user,admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Apartment apartment)
    {
        if (apartment.HouseId <= 0)
            return BadRequest(new { message = "Необхідно вибрати будинок." });

        if (string.IsNullOrWhiteSpace(apartment.ApartmentNumber))
            return BadRequest(new { message = "Вкажіть номер квартири." });

        var house = await _houses.GetByIdAsync(apartment.HouseId);

        if (house == null)
            return NotFound(new { message = "Будинок не знайдено." });

        if (!string.Equals(house.BuildingType, "apartment",
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "Квартири можна створювати лише в багатоквартирному будинку."
            });
        }

        apartment.ApartmentNumber = apartment.ApartmentNumber.Trim();

        if (await _repo.ExistsAsync(
                apartment.HouseId, apartment.ApartmentNumber))
        {
            return Conflict(new
            {
                message = "Квартира з таким номером уже існує в цьому будинку."
            });
        }

        try
        {
            apartment.Id = await _repo.CreateAsync(apartment);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            return Conflict(new
            {
                message = "Квартира з таким номером уже існує в цьому будинку."
            });
        }

        var created = await _repo.GetByIdAsync(apartment.Id);

        await _audit.LogAsync(
            "apartments", apartment.Id, "CREATE", null, created ?? apartment);

        return CreatedAtAction(
            nameof(GetById),
            new { id = apartment.Id },
            created ?? apartment);
    }

    [Authorize(Roles = "user,admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] Apartment apartment)
    {
        var old = await _repo.GetByIdAsync(id);

        if (old == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(apartment.ApartmentNumber))
            return BadRequest(new { message = "Вкажіть номер квартири." });

        apartment.ApartmentNumber = apartment.ApartmentNumber.Trim();

        if (await _repo.ExistsAsync(
                old.HouseId, apartment.ApartmentNumber, id))
        {
            return Conflict(new
            {
                message = "Квартира з таким номером уже існує в цьому будинку."
            });
        }

        apartment.Id = id;
        apartment.HouseId = old.HouseId;

        try
        {
            if (!await _repo.UpdateAsync(apartment))
                return NotFound();
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            return Conflict(new
            {
                message = "Квартира з таким номером уже існує в цьому будинку."
            });
        }

        var updated = await _repo.GetByIdAsync(id);

        await _audit.LogAsync(
            "apartments", id, "UPDATE", old, updated ?? apartment);

        return NoContent();
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var old = await _repo.GetByIdAsync(id);

        if (old == null)
            return NotFound();

        try
        {
            if (!await _repo.DeleteAsync(id))
                return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        await _audit.LogAsync("apartments", id, "DELETE", old, null);

        return NoContent();
    }
}
