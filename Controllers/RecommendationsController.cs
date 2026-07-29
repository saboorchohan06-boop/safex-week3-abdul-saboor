using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SafexWeek3project.Data;
using SafexWeek3project.Models;

namespace SafexWeek3project.Controllers
{
    public class RecommendationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RecommendationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? search, int? categoryId, string? status, string? sort)
        {
            IQueryable<Recommendation> query = _context.Recommendations
                .AsNoTracking()
                .Include(r => r.Category);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(r => r.Title.Contains(search) || (r.SuggestedBy != null && r.SuggestedBy.Contains(search)));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(r => r.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(r => r.Status == status);
            }

            query = sort switch
            {
                "oldest" => query.OrderBy(r => r.CreatedAt),
                "status" => query.OrderBy(r => r.Status).ThenByDescending(r => r.CreatedAt),
                _ => query.OrderByDescending(r => r.CreatedAt),
            };

            var recommendations = await query.ToListAsync();

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.StatusFilter = status ?? "All";
            ViewBag.Sort = sort ?? "newest";
            ViewBag.TotalRecommendations = recommendations.Count;
            ViewBag.PendingCount = recommendations.Count(r => r.Status == "Pending");

            var categories = await _context.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            ViewBag.CategoryList = new SelectList(categories, "Id", "Name", categoryId);

            return View(recommendations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var recommendation = await _context.Recommendations.FindAsync(id);
            if (recommendation is null)
            {
                return NotFound();
            }

            recommendation.Status = "Approved";
            recommendation.ReviewedAt = DateTime.UtcNow;
            recommendation.ReviewedBy = User.Identity?.Name ?? "System";
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Recommendation \"{recommendation.Title}\" has been approved.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var recommendation = await _context.Recommendations.FindAsync(id);
            if (recommendation is null)
            {
                return NotFound();
            }

            recommendation.Status = "Rejected";
            recommendation.ReviewedAt = DateTime.UtcNow;
            recommendation.ReviewedBy = User.Identity?.Name ?? "System";
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Recommendation \"{recommendation.Title}\" has been rejected.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var recommendation = await _context.Recommendations.FindAsync(id);
            if (recommendation is not null)
            {
                var title = recommendation.Title;
                _context.Recommendations.Remove(recommendation);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Recommendation \"{title}\" has been deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        private static bool IsDatabaseUnavailableException(Exception ex)
        {
            return ex is SqlException or TimeoutException or InvalidOperationException;
        }
    }
}
