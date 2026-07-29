using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SafexWeek3project.Data;
using SafexWeek3project.Models;

namespace SafexWeek3project.Controllers
{
    public class VideosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VideosController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? search, int? categoryId, string? audience, string? status, string? sort)
        {
            IQueryable<Video> query = _context.Videos
                .AsNoTracking()
                .Include(v => v.Category);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(v => v.Title.Contains(search) || (v.Description != null && v.Description.Contains(search)));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(v => v.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(audience) && audience != "All")
            {
                query = query.Where(v => v.Audience == audience);
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(v => v.Status == status);
            }

            query = sort switch
            {
                "views" => query.OrderByDescending(v => v.ViewCount),
                "duration" => query.OrderByDescending(v => v.DurationMinutes),
                "oldest" => query.OrderBy(v => v.CreatedAt),
                _ => query.OrderByDescending(v => v.CreatedAt),
            };

            var videos = await query.ToListAsync();

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Audience = audience ?? "All";
            ViewBag.StatusFilter = status ?? "All";
            ViewBag.Sort = sort ?? "newest";
            ViewBag.TotalVideos = videos.Count;

            var categories = await _context.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            ViewBag.CategoryList = new SelectList(categories, "Id", "Name", categoryId);

            return View(videos);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateCategorySelectListAsync(null);
            return View(new Video());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Video video)
        {
            if (ModelState.IsValid)
            {
                video.CreatedAt = DateTime.UtcNow;
                if (video.Status == "Published")
                {
                    video.PublishedAt = DateTime.UtcNow;
                }
                _context.Videos.Add(video);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Video \"{video.Title}\" has been created successfully.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateCategorySelectListAsync(video.CategoryId);
            return View(video);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var video = await _context.Videos.FindAsync(id);
            if (video is null)
            {
                return NotFound();
            }

            await PopulateCategorySelectListAsync(video.CategoryId);
            return View(video);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Video video)
        {
            if (id != video.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                await PopulateCategorySelectListAsync(video.CategoryId);
                return View(video);
            }

            var existing = await _context.Videos.FindAsync(id);
            if (existing is null)
            {
                return NotFound();
            }

            existing.Title = video.Title;
            existing.Description = video.Description;
            existing.ThumbnailUrl = video.ThumbnailUrl;
            existing.VideoUrl = video.VideoUrl;
            existing.CategoryId = video.CategoryId;
            existing.Audience = video.Audience;
            existing.DurationMinutes = video.DurationMinutes;
            existing.Status = video.Status;

            if (video.Status == "Published" && existing.PublishedAt is null)
            {
                existing.PublishedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Video \"{video.Title}\" has been updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var video = await _context.Videos.FindAsync(id);
            if (video is null)
            {
                return NotFound();
            }

            video.Status = video.Status == "Published" ? "Draft" : "Published";
            if (video.Status == "Published" && video.PublishedAt is null)
            {
                video.PublishedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Video \"{video.Title}\" is now {video.Status.ToLowerInvariant()}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var video = await _context.Videos.FindAsync(id);
            if (video is not null)
            {
                var title = video.Title;
                _context.Videos.Remove(video);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Video \"{title}\" has been deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateCategorySelectListAsync(int? selectedId)
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.CategoryId = new SelectList(categories, "Id", "Name", selectedId);
        }
    }
}
