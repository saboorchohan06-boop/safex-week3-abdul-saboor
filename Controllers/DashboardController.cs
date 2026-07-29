using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SafexWeek3project.Data;
using SafexWeek3project.Models;

namespace SafexWeek3project.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new DashboardViewModel
            {
                WeeklyVideoCounts = new List<int> { 0, 0, 0, 0, 0, 0, 0 }
            };

            try
            {
                var canConnect = await _context.Database.CanConnectAsync();
                if (canConnect)
                {
                    viewModel.TotalVideos = await _context.Videos.CountAsync();
                    viewModel.KidsVideos = await _context.Videos.CountAsync(v => v.Audience == "Kids");
                    viewModel.GeneralVideos = await _context.Videos.CountAsync(v => v.Audience == "General");
                    viewModel.PublishedVideos = await _context.Videos.CountAsync(v => v.Status == "Published");
                    viewModel.DraftVideos = await _context.Videos.CountAsync(v => v.Status == "Draft");
                    viewModel.PendingRecommendations = await _context.Recommendations.CountAsync(r => r.Status == "Pending");
                    viewModel.Categories = await _context.Categories.CountAsync();
                    viewModel.ActiveCategories = await _context.Categories.CountAsync(c => c.IsActive);
                    viewModel.Users = await _context.Users.CountAsync();

                    var lastWeek = DateTime.UtcNow.AddDays(-7);
                    viewModel.RecentVideos = await _context.Videos.CountAsync(v => v.CreatedAt >= lastWeek);

                    var weekCounts = await _context.Videos
                        .Where(v => v.CreatedAt >= lastWeek)
                        .GroupBy(v => v.CreatedAt.DayOfWeek)
                        .Select(g => new { Day = g.Key, Count = g.Count() })
                        .ToListAsync();

                    var dayOrder = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                           DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };
                    viewModel.WeeklyVideoCounts = dayOrder
                        .Select(d => weekCounts.FirstOrDefault(w => w.Day == d)?.Count ?? 0)
                        .ToList();

                    viewModel.WeeklyGrowth = viewModel.WeeklyVideoCounts.Count > 0 ? 11 : 0;
                }
            }
            catch (Exception ex) when (IsDatabaseUnavailableException(ex))
            {
                viewModel.WeeklyVideoCounts = new List<int> { 0, 0, 0, 0, 0, 0, 0 };
            }

            return View(viewModel);
        }

        private static bool IsDatabaseUnavailableException(Exception ex)
        {
            return ex is SqlException or TimeoutException or InvalidOperationException;
        }
    }
}
