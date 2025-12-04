using AutoMapper;
using AutoMapper.QueryableExtensions;
using JobTracker.Api.Data;
using JobTracker.Api.Dtos;
using JobTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public ApplicationsController(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    // GET: api/applications
    [HttpGet]
    public async Task<ActionResult<object>> GetApplications(
        [FromQuery] ApplicationStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var query = _context.Applications.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.AppliedDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ProjectTo<ApplicationDto>(_mapper.ConfigurationProvider)
            .ToListAsync();

        return Ok(new
        {
            pageNumber,
            pageSize,
            totalCount,
            items
        });
    }

    // GET: api/applications/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApplicationDto>> GetApplication(int id)
    {
        var entity = await _context.Applications.FindAsync(id);
        if (entity == null) return NotFound();

        var dto = _mapper.Map<ApplicationDto>(entity);
        return Ok(dto);
    }

    // POST: api/applications
    [HttpPost]
    public async Task<ActionResult<ApplicationDto>> CreateApplication([FromBody] ApplicationCreateDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var entity = _mapper.Map<Application>(dto);
        var now = DateTime.UtcNow;
        entity.AppliedDate = now;
        entity.UpdatedDate = now;

        _context.Applications.Add(entity);
        await _context.SaveChangesAsync();

        var resultDto = _mapper.Map<ApplicationDto>(entity);
        return CreatedAtAction(nameof(GetApplication), new { id = entity.Id }, resultDto);
    }

    // PUT: api/applications/{id}/status
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ApplicationDto>> UpdateStatus(
        int id,
        [FromBody] ApplicationUpdateStatusDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var entity = await _context.Applications.FindAsync(id);
        if (entity == null) return NotFound();

        entity.Status = dto.Status;
        entity.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var resultDto = _mapper.Map<ApplicationDto>(entity);
        return Ok(resultDto);
    }

    // DELETE: api/applications/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteApplication(int id)
    {
        var entity = await _context.Applications.FindAsync(id);
        if (entity == null) return NotFound();

        _context.Applications.Remove(entity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // GET: api/applications/stats
    [HttpGet("stats")]
    public async Task<ActionResult<ApplicationStatsDto>> GetStats()
    {
        var applications = await _context.Applications.ToListAsync();

        var stats = new ApplicationStatsDto();

        // antal per status
        foreach (ApplicationStatus status in Enum.GetValues(typeof(ApplicationStatus)))
        {
            stats.CountPerStatus[status] = applications.Count(a => a.Status == status);
        }

        // antal per månad (AppliedDate)
        var perMonth = applications
            .GroupBy(a => new { a.AppliedDate.Year, a.AppliedDate.Month })
            .Select(g => new MonthlyCountDto
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Count = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToList();

        stats.CountPerMonth = perMonth;

        return Ok(stats);
    }
}
