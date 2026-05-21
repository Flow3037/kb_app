using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KbApi.Data;
using KbApi.Models;

namespace KbApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly AppDbContext _db;
    public DocumentsController(AppDbContext db) => _db = db;

    // GET /api/documents
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _db.Documents.ToListAsync());

    // GET /api/documents/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOne(string id)
    {
        var doc = await _db.Documents.FindAsync(id);
        return doc is null ? NotFound() : Ok(doc);
    }

    // POST /api/documents
    [HttpPost]
    public async Task<IActionResult> Create(Document doc)
    {
        doc.Id = Guid.NewGuid().ToString();
        doc.CreatedAt = doc.UpdatedAt = DateTime.UtcNow;
        _db.Documents.Add(doc);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id = doc.Id }, doc);
    }

    // PUT /api/documents/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, Document updated)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc is null) return NotFound();
        doc.Title = updated.Title;
        doc.Content = updated.Content;
        doc.Path = updated.Path;
        doc.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(doc);
    }

    // DELETE /api/documents/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc is null) return NotFound();
        _db.Documents.Remove(doc);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
