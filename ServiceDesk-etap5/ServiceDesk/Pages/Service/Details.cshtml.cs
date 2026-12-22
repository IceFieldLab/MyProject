using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Services;

namespace ServiceDesk.Pages.Service;

public class DetailsModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly PhotoService _photos;

    public DetailsModel(AppDbContext db, PhotoService photos)
    {
        _db = db;
        _photos = photos;
    }

    public ServiceRecord Record { get; private set; } = null!;

    /// <summary>Повідомлення, яке переживає перенаправлення після POST.</summary>
    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var record = await _db.Records
            .AsNoTracking()
            .Include(r => r.CreatedBy)
            .Include(r => r.Assignee)
            .Include(r => r.Photos)
            .Include(r => r.ActPrints)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        Record = record;
        return Page();
    }

    public async Task<IActionResult> OnPostAddPhotosAsync(int id, List<IFormFile> newPhotos)
    {
        var record = await _db.Records
            .Include(r => r.Photos)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        var files = newPhotos.Where(f => f != null && f.Length > 0).ToList();

        if (files.Count == 0)
        {
            ErrorMessage = "Оберіть файл із фото.";
            return RedirectToPage(new { id });
        }

        if (record.Photos.Count + files.Count > PhotoService.MaxPhotosPerRecord)
        {
            ErrorMessage = $"До запису можна додати не більше {PhotoService.MaxPhotosPerRecord} фото (зараз: {record.Photos.Count}).";
            return RedirectToPage(new { id });
        }

        var saved = new List<string>();
        try
        {
            foreach (var file in files)
            {
                saved.Add(await _photos.SaveAsync(file));
            }
        }
        catch (PhotoException ex)
        {
            foreach (var name in saved)
            {
                _photos.Delete(name);
            }

            ErrorMessage = ex.Message;
            return RedirectToPage(new { id });
        }

        foreach (var name in saved)
        {
            record.Photos.Add(new RecordPhoto { FileName = name, UploadedAt = DateTime.Now });
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            foreach (var name in saved)
            {
                _photos.Delete(name);
            }
            throw;
        }

        Message = "Фото додано.";
        return RedirectToPage(new { id });
    }
}
