using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixItHub.Presentation.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _service;

    public CategoriesController(ICategoryService service) => _service = service;

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll([FromQuery] CategoryFilterRequest filter, CancellationToken ct)
        => Ok(await _service.GetCategoriesAsync(filter, ct));

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var cat = await _service.GetCategoryByIdAsync(id, ct);
        return cat is null ? NotFound() : Ok(cat);
    }

    [HttpPost]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        try
        {
            var cat = await _service.CreateCategoryAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = cat.Id }, cat);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _service.UpdateCategoryAsync(id, request, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _service.DeleteCategoryAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpPatch("{id:int}/activation")]
    [Authorize(Roles = "Coordinator")]
    public async Task<IActionResult> SetActivation(int id, [FromBody] SetActivationRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _service.SetActivationAsync(id, request.IsActive, ct));
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
