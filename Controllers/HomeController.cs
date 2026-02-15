using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TestTask.Data;
using TestTask.Models;
using TestTask.Services;

namespace TestTask.Controllers;

public class HomeController : Controller
{
    private readonly UrlShortenerService _urlService;
    private readonly AppDbContext _context;
    private readonly IMemoryCache _cache;

    public HomeController(AppDbContext context, UrlShortenerService urlService, IMemoryCache cache)
    {
        _context = context;
        _urlService = urlService;
        _cache = cache;
    }

    public async Task<IActionResult> Index()
    {
        var urls = await _context.Urls.OrderByDescending(u => u.createDate).Select(u => new UrlViewModel
        {
            ID = u.ID,
            longUrl = u.longUrl,
            shortCode = u.shortCode,
            createDate = u.createDate,
            clickCount = u.clickCount
        }).ToListAsync();
        return View(urls);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [HttpPost]
    public async Task<IActionResult> Create(string longUrl)
    {
        if (string.IsNullOrEmpty(longUrl) || !Uri.TryCreate(longUrl, UriKind.Absolute, out _))
        {
            return RedirectToAction(nameof(Index));
        }

        var shortCode = _urlService.GenerateCode();

        var newMapping = new UrlViewModel
        {
            longUrl = longUrl,
            shortCode = shortCode,
            createDate = DateTime.Now,
            clickCount = 0
        };

        _context.Urls.Add(newMapping);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
    
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var urlMapping = await _context.Urls.FindAsync(id);
        if (urlMapping != null)
        {
            _context.Urls.Remove(urlMapping);
            await _context.SaveChangesAsync();
        
            // Удаляем из кэша, чтобы старая ссылка не работала после удаления
            _cache.Remove(urlMapping.shortCode);
        }
        return RedirectToAction(nameof(Index));
    }
    
    [HttpPost]
    public async Task<IActionResult> Edit(int id, string newLongUrl)
    {
        if (string.IsNullOrEmpty(newLongUrl) || !Uri.TryCreate(newLongUrl, UriKind.Absolute, out _))
        {
            return RedirectToAction(nameof(Index));
        }

        var urlMapping = await _context.Urls.FindAsync(id);
        if (urlMapping != null)
        {
            urlMapping.longUrl = newLongUrl;
            _context.Update(urlMapping);
            await _context.SaveChangesAsync();

            // Обновляем кэш, чтобы редирект сразу вел на новую ссылку
            _cache.Set(urlMapping.shortCode, newLongUrl, TimeSpan.FromSeconds(5));
            // _cache.Set(urlMapping.shortCode, newLongUrl, TimeSpan.FromMinutes(5));
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/{code}")]
    public async Task<IActionResult> RedirectToLongUrl(string code)
    {
        if (!_cache.TryGetValue(code, out string? longUrl))
        {
            var mappping = await _context.Urls.AsNoTracking().FirstOrDefaultAsync(u => u.shortCode == code);
            
            if (mappping == null)
                return NotFound();

            longUrl = mappping.longUrl;
            _cache.Set(code, longUrl, TimeSpan.FromSeconds(5));
            // _cache.Set(code, longUrl, TimeSpan.FromMinutes(5));
        }

        _ = Task.Run(async () =>
        {
            using var scope = HttpContext.RequestServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE urls SET ClickCount = ClickCount + 1 WHERE ShortCode = {code}");
        });

        return Redirect(longUrl);
    }
}