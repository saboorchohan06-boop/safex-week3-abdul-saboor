using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SafexWeek3project.Data;
using SafexWeek3project.Models;

namespace SafexWeek3project.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? search, string? type, string? status, string? sort)
        {
            List<Category> categories = new();
            try
            {
                await SeedCategoriesIfNeededAsync();

                IQueryable<Category> categoriesQuery = _context.Categories
                    .AsNoTracking()
                    .Include(c => c.ParentCategory);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    categoriesQuery = categoriesQuery.Where(c => c.Name.Contains(search) || c.IconClass!.Contains(search));
                }

                if (!string.IsNullOrWhiteSpace(type) && type != "All")
                {
                    categoriesQuery = categoriesQuery.Where(c => c.Type == type);
                }

                if (!string.IsNullOrWhiteSpace(status) && status != "All")
                {
                    var activeStatus = status == "Active";
                    categoriesQuery = categoriesQuery.Where(c => c.IsActive == activeStatus);
                }

                categories = sort switch
                {
                    "type" => await categoriesQuery.OrderBy(c => c.Type).ThenBy(c => c.Name).ToListAsync(),
                    "status" => await categoriesQuery.OrderByDescending(c => c.IsActive).ThenBy(c => c.Type).ThenBy(c => c.Name).ToListAsync(),
                    "created" => await categoriesQuery.OrderByDescending(c => c.CreatedAt).ToListAsync(),
                    _ => await categoriesQuery.OrderBy(c => c.Name).ToListAsync(),
                };

                ViewBag.TotalCategories = await _context.Categories.CountAsync();
                ViewBag.KidsCount = await _context.Categories.CountAsync(c => c.Type == "Kids");
                ViewBag.GeneralCount = await _context.Categories.CountAsync(c => c.Type == "General");
                ViewBag.ActiveCount = await _context.Categories.CountAsync(c => c.IsActive);
            }
            catch (Exception ex) when (IsDatabaseUnavailableException(ex))
            {
                categories = new List<Category>();
                ViewBag.TotalCategories = 0;
                ViewBag.KidsCount = 0;
                ViewBag.GeneralCount = 0;
                ViewBag.ActiveCount = 0;
            }

            ViewBag.Search = search;
            ViewBag.Type = type ?? "All";
            ViewBag.StatusFilter = status ?? "All";
            ViewBag.Sort = sort ?? "name";

            return View(categories);
        }

        private static bool IsDatabaseUnavailableException(Exception ex)
        {
            return ex is SqlException or TimeoutException or InvalidOperationException;
        }

        public async Task<IActionResult> Browse(string? type = null)
        {
            await SeedCategoriesIfNeededAsync();

            var categoriesQuery = _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(type))
            {
                categoriesQuery = categoriesQuery.Where(c => c.Type == type);
            }

            var categories = await categoriesQuery
                .OrderBy(c => c.Type)
                .ThenBy(c => c.Name)
                .ToListAsync();

            ViewData["SelectedType"] = type;
            return View(categories);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateParentCategorySelectListAsync(null);
            return View(new Category());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (category.ParentCategoryId == category.Id)
            {
                ModelState.AddModelError(nameof(category.ParentCategoryId), "A category cannot be its own parent.");
            }

            if (ModelState.IsValid)
            {
                if (category.ParentCategoryId.HasValue)
                {
                    var parentCategory = await _context.Categories.FindAsync(category.ParentCategoryId.Value);
                    if (parentCategory is null)
                    {
                        ModelState.AddModelError(nameof(category.ParentCategoryId), "The selected parent category was not found.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateParentCategorySelectListAsync(category.ParentCategoryId);
                return View(category);
            }

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category \"{category.Name}\" has been created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category is null)
            {
                return NotFound();
            }

            await PopulateParentCategorySelectListAsync(category.ParentCategoryId);
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (id != category.Id)
            {
                return BadRequest();
            }

            if (category.ParentCategoryId == category.Id)
            {
                ModelState.AddModelError(nameof(category.ParentCategoryId), "A category cannot be its own parent.");
            }

            if (ModelState.IsValid)
            {
                if (category.ParentCategoryId.HasValue)
                {
                    var parentCategory = await _context.Categories.FindAsync(category.ParentCategoryId.Value);
                    if (parentCategory is null)
                    {
                        ModelState.AddModelError(nameof(category.ParentCategoryId), "The selected parent category was not found.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateParentCategorySelectListAsync(category.ParentCategoryId);
                return View(category);
            }

            var existingCategory = await _context.Categories.FindAsync(id);
            if (existingCategory is null)
            {
                return NotFound();
            }

            existingCategory.Name = category.Name;
            existingCategory.Type = category.Type;
            existingCategory.ParentCategoryId = category.ParentCategoryId;
            existingCategory.IconClass = category.IconClass;
            existingCategory.IsActive = category.IsActive;

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category \"{category.Name}\" has been updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category is not null)
            {
                var name = category.Name;
                category.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Category \"{name}\" has been deactivated.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateParentCategorySelectListAsync(int? selectedId)
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Type)
                .ThenBy(c => c.Name)
                .ToListAsync();

            ViewBag.ParentCategoryId = new SelectList(categories, "Id", "Name", selectedId);
        }

        private async Task SeedCategoriesIfNeededAsync()
        {
            if (await _context.Categories.AnyAsync())
            {
                return;
            }

            var categoriesToAdd = new List<Category>
            {
                new Category { Name = "Languages", Type = "Kids", IconClass = "bi-book", IsActive = true },
                new Category { Name = "Technology", Type = "Kids", IconClass = "bi-cpu", IsActive = true },
                new Category { Name = "Mathematics", Type = "Kids", IconClass = "bi-calculator", IsActive = true },
                new Category { Name = "Science", Type = "Kids", IconClass = "bi-flask", IsActive = true },
                new Category { Name = "Geography", Type = "Kids", IconClass = "bi-globe", IsActive = true },
                new Category { Name = "History", Type = "Kids", IconClass = "bi-clock-history", IsActive = true },
                new Category { Name = "Arts", Type = "Kids", IconClass = "bi-palette", IsActive = true },
                new Category { Name = "Music", Type = "Kids", IconClass = "bi-music-note-beamed", IsActive = true },
                new Category { Name = "Games", Type = "Kids", IconClass = "bi-controller", IsActive = true },
                new Category { Name = "Health", Type = "Kids", IconClass = "bi-heart-pulse", IsActive = true },
                new Category { Name = "Islamic Education", Type = "Kids", IconClass = "bi-moon-stars", IsActive = true },
                new Category { Name = "Nature", Type = "Kids", IconClass = "bi-tree", IsActive = true },
                new Category { Name = "General Knowledge", Type = "Kids", IconClass = "bi-lightbulb", IsActive = true },

                new Category { Name = "Programming", Type = "General", IconClass = "bi-code-slash", IsActive = true },
                new Category { Name = "Cybersecurity", Type = "General", IconClass = "bi-shield-lock", IsActive = true },
                new Category { Name = "AI", Type = "General", IconClass = "bi-cpu", IsActive = true },
                new Category { Name = "ML", Type = "General", IconClass = "bi-graph-up", IsActive = true },
                new Category { Name = "Business", Type = "General", IconClass = "bi-briefcase", IsActive = true },
                new Category { Name = "Finance", Type = "General", IconClass = "bi-cash-stack", IsActive = true },
                new Category { Name = "Marketing", Type = "General", IconClass = "bi-bullseye", IsActive = true },
                new Category { Name = "Design", Type = "General", IconClass = "bi-brush", IsActive = true },
                new Category { Name = "Video Editing", Type = "General", IconClass = "bi-film", IsActive = true },
                new Category { Name = "Communication", Type = "General", IconClass = "bi-chat-dots", IsActive = true },
                new Category { Name = "Leadership", Type = "General", IconClass = "bi-person-raised-hand", IsActive = true },
                new Category { Name = "Academic Courses", Type = "General", IconClass = "bi-journal-bookmark", IsActive = true },
                new Category { Name = "Science", Type = "General", IconClass = "bi-flask", IsActive = true },
                new Category { Name = "Engineering", Type = "General", IconClass = "bi-gear", IsActive = true },
                new Category { Name = "Fitness", Type = "General", IconClass = "bi-bicycle", IsActive = true },
                new Category { Name = "Documentaries", Type = "General", IconClass = "bi-camera-reels", IsActive = true }
            };

            _context.Categories.AddRange(categoriesToAdd);
            await _context.SaveChangesAsync();

            var technologyCategory = await _context.Categories
                .SingleOrDefaultAsync(c => c.Name == "Technology" && c.Type == "Kids");

            var programmingCategory = await _context.Categories
                .SingleOrDefaultAsync(c => c.Name == "Programming" && c.Type == "General");

            if (technologyCategory is not null && programmingCategory is not null && programmingCategory.ParentCategoryId is null)
            {
                programmingCategory.ParentCategoryId = technologyCategory.Id;
                await _context.SaveChangesAsync();
            }
        }
    }
}
