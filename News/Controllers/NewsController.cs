using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using News.Data;

namespace News.Controllers
{
    public class NewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: News
        public IActionResult Index(string? category = null, string? search = null)
        {
            var newsQuery = _context.NewsArticles
                .Include(n => n.Author)
                .OrderByDescending(n => n.CreatedDate)
                .AsQueryable();

            // Filter by category
            if (!string.IsNullOrEmpty(category))
            {
                newsQuery = newsQuery.Where(n => n.Category == category);
                ViewBag.SelectedCategory = category;
            }

            // Search functionality
            if (!string.IsNullOrEmpty(search))
            {
                newsQuery = newsQuery.Where(n =>
                    n.Title.Contains(search) ||
                    n.Content.Contains(search));
                ViewBag.SearchTerm = search;
            }

            var newsList = newsQuery.ToList();

            // Get all categories for filter
            ViewBag.Categories = _context.NewsArticles
                .Where(n => !string.IsNullOrEmpty(n.Category))
                .Select(n => n.Category)
                .Distinct()
                .ToList();

            return View(newsList);
        }

        // GET: News/Details/5
        public IActionResult Details(int id)
        {
            var newsArticle = _context.NewsArticles
                .Include(n => n.Author)
                .Include(n => n.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefault(n => n.NewsId == id);

            if (newsArticle == null)
            {
                return NotFound();
            }

            // Increment view count
            newsArticle.ViewCount++;
            _context.SaveChanges();

            // Related articles: the newest other articles in the same
            // category. An article without a category has no related ones,
            // and the view hides the whole section in that case.
            var relatedArticles = new List<News.Models.NewsArticle>();
            if (!string.IsNullOrEmpty(newsArticle.Category))
            {
                relatedArticles = _context.NewsArticles
                    .Include(n => n.Author)
                    .Where(n => n.Category == newsArticle.Category
                                && n.NewsId != newsArticle.NewsId)
                    .OrderByDescending(n => n.CreatedDate)
                    .Take(3)
                    .ToList();
            }
            ViewBag.RelatedArticles = relatedArticles;

            return View(newsArticle);
        }
    }
}