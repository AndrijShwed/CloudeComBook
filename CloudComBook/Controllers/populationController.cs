using CloudComBook.API.Repositories.Interfaces;
using CloudComBook.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloudComBook.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "reader,user,admin")]
public class PopulationController : ControllerBase
{
    private readonly IPopulationRepository _repo;
    private readonly ICurrentUser _current;

    public PopulationController(IPopulationRepository repo, ICurrentUser current)
    {
        _repo = repo;
        _current = current;
    }

    [HttpGet("snapshots")]
    public async Task<IActionResult> GetSnapshots()
    {
        // однойменні села різних громад зливалися б в одному рядку, тож супер-адмін має обрати громаду
        if (_current.CommunityId is null)
            return BadRequest(new { message = "Оберіть громаду у верхній панелі." });

        return Ok(await _repo.GetSnapshotsAsync());
    }
}
