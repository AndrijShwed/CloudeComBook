using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using CloudComBook.Shared.DTOs;
using CloudComBook.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace CloudComBook.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StarostynDistrictsController : ControllerBase
{
    private readonly IStarostynDistrictRepository _repo;
    private readonly ICurrentUser _current;
    private readonly IAuditService _audit;
    private readonly ICommunityRepository _communities;

    public StarostynDistrictsController(
        IStarostynDistrictRepository repo,
        ICurrentUser current,
        IAuditService audit,
        ICommunityRepository communities)
    {
        _repo = repo;
        _current = current;
        _audit = audit;
        _communities = communities;
    }

    [Authorize(Roles = "reader,user,admin,superadmin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? communityId)
    {
        var requestedCommunityId = _current.IsSuperAdmin
            ? communityId ?? _current.CommunityId
            : _current.CommunityId;
        var selectedCommunityId = requestedCommunityId.GetValueOrDefault();
        if (selectedCommunityId <= 0)
            return BadRequest(new { message = "Оберіть громаду." });
        if (!_current.IsSuperAdmin && communityId is int requestedId && requestedId != selectedCommunityId)
            return Forbid();
        if (await _communities.GetByIdAsync(selectedCommunityId) is null)
            return BadRequest(new { message = "Громаду не знайдено." });

        return Ok(await _repo.GetAllAsync(selectedCommunityId));
    }

    [Authorize(Roles = "reader,user,admin,superadmin")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!TryGetCommunityId(out var communityId))
            return BadRequest(new { message = "Оберіть громаду." });

        var district = await _repo.GetByIdAsync(id, communityId);
        return district is null ? NotFound() : Ok(district);
    }

    [Authorize(Roles = "admin,superadmin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] StarostynDistrictRequest request)
    {
        if (!TryGetCommunityId(out var communityId))
            return BadRequest(new { message = "Оберіть громаду." });

        var name = (request.Name ?? "").Trim();
        if (name.Length == 0)
            return BadRequest(new { message = "Вкажіть назву старостинського округу." });
        if (name.Length > 200)
            return BadRequest(new { message = "Назва старостинського округу не може перевищувати 200 символів." });

        var district = new StarostynDistrict { Name = name, CommunityId = communityId };
        try
        {
            district.Id = await _repo.CreateAsync(name, communityId);
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return Conflict(new { message = "Такий старостинський округ у цій громаді вже існує." });
        }

        await _audit.LogAsync("starostyn_districts", district.Id, "CREATE", null, district);
        return CreatedAtAction(nameof(GetById), new { id = district.Id }, district);
    }

    [Authorize(Roles = "user,admin,superadmin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] StarostynDistrictRequest request)
    {
        if (!TryGetCommunityId(out var communityId))
            return BadRequest(new { message = "Оберіть громаду." });

        var old = await _repo.GetByIdAsync(id, communityId);
        if (old is null) return NotFound();

        var name = (request.Name ?? "").Trim();
        if (name.Length == 0)
            return BadRequest(new { message = "Вкажіть назву старостинського округу." });
        if (name.Length > 200)
            return BadRequest(new { message = "Назва старостинського округу не може перевищувати 200 символів." });

        try
        {
            if (!await _repo.UpdateAsync(id, name, communityId)) return NotFound();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return Conflict(new { message = "Такий старостинський округ у цій громаді вже існує." });
        }

        await _audit.LogAsync("starostyn_districts", id, "UPDATE", old,
            new StarostynDistrict { Id = id, Name = name, CommunityId = communityId });
        return NoContent();
    }

    [Authorize(Roles = "admin,superadmin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetCommunityId(out var communityId))
            return BadRequest(new { message = "Оберіть громаду." });

        var old = await _repo.GetByIdAsync(id, communityId);
        if (old is null) return NotFound();

        try
        {
            if (!await _repo.DeleteAsync(id, communityId)) return NotFound();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.RowIsReferenced)
        {
            return Conflict(new { message = "Неможливо видалити округ: до нього прив'язані населені пункти або облікові записи." });
        }

        await _audit.LogAsync("starostyn_districts", id, "DELETE", old, null);
        return NoContent();
    }

    private bool TryGetCommunityId(out int communityId)
    {
        communityId = _current.CommunityId ?? 0;
        return communityId > 0;
    }
}
