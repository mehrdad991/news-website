using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using News.Data;
using News.Models;
using System.Security.Claims;

namespace News.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var stats = new
            {
                TotalNews = _context.NewsArticles.Count(),
                TotalUsers = _context.Users.Count(),
                TotalComments = _context.Comments.Count(),
                TodayNews = _context.NewsArticles.Count(n => n.CreatedDate.Date == DateTime.Today)
            };

            ViewBag.Stats = stats;

            var recentNews = _context.NewsArticles
                .Include(n => n.Author)
                .OrderByDescending(n => n.CreatedDate)
                .Take(5)
                .ToList();

            return View(recentNews);
        }

        public IActionResult ManageNews()
        {
            var newsList = _context.NewsArticles
                .Include(n => n.Author)
                .OrderByDescending(n => n.CreatedDate)
                .ToList();

            return View(newsList);
        }

        public IActionResult CreateNews()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateNews([Bind("Title,Content,ImageUrl,Category")] NewsArticle model)
        {
            if (ModelState.IsValid)
            {
                if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                {
                    return Challenge();
                }

                model.AuthorId = userId;
                model.CreatedDate = DateTime.Now;
                model.ViewCount = 0;

                _context.NewsArticles.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "News article created successfully!";
                return RedirectToAction("ManageNews");
            }

            return View(model);
        }

        public IActionResult EditNews(int id)
        {
            var newsArticle = _context.NewsArticles.Find(id);
            if (newsArticle == null)
            {
                return NotFound();
            }

            return View(newsArticle);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditNews(int id, [Bind("NewsId,Title,Content,ImageUrl,Category")] NewsArticle model)
        {
            if (id != model.NewsId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var newsArticle = _context.NewsArticles.Find(id);
                    if (newsArticle == null)
                    {
                        return NotFound();
                    }

                    newsArticle.Title = model.Title;
                    newsArticle.Content = model.Content;
                    newsArticle.ImageUrl = model.ImageUrl;
                    newsArticle.Category = model.Category;
                    newsArticle.UpdatedDate = DateTime.Now;

                    _context.Update(newsArticle);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "News article updated successfully!";
                    return RedirectToAction("ManageNews");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NewsArticleExists(model.NewsId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNews(int id)
        {
            var newsArticle = await _context.NewsArticles.FindAsync(id);
            if (newsArticle == null)
            {
                return NotFound();
            }

            _context.NewsArticles.Remove(newsArticle);
            await _context.SaveChangesAsync();

            TempData["Success"] = "News article deleted successfully!";
            return RedirectToAction("ManageNews");
        }

        private bool NewsArticleExists(int id)
        {
            return _context.NewsArticles.Any(e => e.NewsId == id);
        }
    }
}