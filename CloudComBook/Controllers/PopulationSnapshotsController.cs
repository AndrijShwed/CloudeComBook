using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.Shared.Models;
using CloudComBook.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloudComBook.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "reader,user,admin")]
public class PopulationSnapshotsController : ControllerBase
{
    private readonly IPopulationSnapshotRepository _repo;
    private readonly ICurrentUser _current;

    public PopulationSnapshotsController(IPopulationSnapshotRepository repo, ICurrentUser current)
    {
        _repo = repo;
        _current = current;
    }

    private int? CommunityId => _current.CommunityId is > 0 ? _current.CommunityId : null;

    private IActionResult? RequireSelectedCommunity() => CommunityId.HasValue
        ? null
        : BadRequest(new { message = "Оберіть громаду перед переглядом або зміною знімків населення." });

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var error = RequireSelectedCommunity();
        return error ?? Ok(await _repo.GetAllAsync(CommunityId!.Value));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var error = RequireSelectedCommunity();
        if (error != null) return error;
        var item = await _repo.GetByIdAsync(id, CommunityId!.Value);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        var error = RequireSelectedCommunity();
        return error ?? Ok(await _repo.SearchAsync(q, CommunityId!.Value));
    }

    [Authorize(Roles = "admin")]
    [HttpPost("upsert")]
    public async Task<IActionResult> Upsert([FromBody] PopulationSnapshot snapshot)
    {
        var error = RequireSelectedCommunity();
        if (error != null) return error;
        snapshot.CommunityId = CommunityId;
        var exists = await _repo.ExistsForYearAndVillageAsync(
            snapshot.Year ?? 0, snapshot.SettlementName ?? "", CommunityId!.Value);

        if (exists)
            await _repo.UpdateByYearAndVillageAsync(
                snapshot.Year ?? 0, snapshot.SettlementName ?? "", snapshot.Population ?? 0, CommunityId!.Value);
        else
            await _repo.CreateAsync(snapshot);

        return Ok();
    }

    [Authorize(Roles = "user,admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] PopulationSnapshot populationSnapshot)
    {
        var error = RequireSelectedCommunity();
        if (error != null) return error;
        populationSnapshot.CommunityId = CommunityId;
        populationSnapshot.Id = await _repo.CreateAsync(populationSnapshot);
        return CreatedAtAction(nameof(GetById), new { id = populationSnapshot.Id }, populationSnapshot);
    }

    [Authorize(Roles = "user,admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] PopulationSnapshot populationSnapshot)
    {
        var error = RequireSelectedCommunity();
        if (error != null) return error;
        populationSnapshot.Id = id;
        populationSnapshot.CommunityId = CommunityId;
        var ok = await _repo.UpdateAsync(populationSnapshot, CommunityId!.Value);
        return ok ? NoContent() : NotFound();
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var error = RequireSelectedCommunity();
        if (error != null) return error;
        var ok = await _repo.DeleteAsync(id, CommunityId!.Value);
        return ok ? NoContent() : NotFound();
    }

    
}
