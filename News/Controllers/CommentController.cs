using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using News.Data;
using Microsoft.EntityFrameworkCore;
using News.Models;
using System.Security.Claims;

namespace News.Controllers
{
    [Authorize]
    public class CommentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommentController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int newsId, string? commentText)
        {
            // The textarea is "required" in the browser, but anyone can post
            // by hand, so the length limit from the Comment model is checked
            // here as well. Without it SQL Server throws on a long comment.
            commentText = commentText?.Trim();
            if (string.IsNullOrWhiteSpace(commentText) || commentText.Length > 1000)
            {
                TempData["Error"] = "A comment must be between 1 and 1000 characters";
                return RedirectToAction("Details", "News", new { id = newsId });
            }

            if (!await _context.NewsArticles.AnyAsync(n => n.NewsId == newsId))
            {
                return NotFound();
            }

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return Challenge();
            }

            var comment = new Comment
            {
                NewsId = newsId,
                UserId = userId,
                CommentText = commentText,
                CreatedDate = DateTime.Now
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Comment added successfully!";
            return RedirectToAction("Details", "News", new { id = newsId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var comment = await _context.Comments.FindAsync(id);
            if (comment == null)
            {
                return NotFound();
            }

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return Challenge();
            }
            var isAdmin = User.IsInRole("Admin");

            // Only the person who wrote the comment, or an admin, can delete it.
            if (comment.UserId == userId || isAdmin)
            {
                _context.Comments.Remove(comment);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Comment deleted successfully!";
            }
            else
            {
                TempData["Error"] = "You don't have permission to delete this comment";
            }

            // The article id comes from the database, not from the form.
            return RedirectToAction("Details", "News", new { id = comment.NewsId });
        }
    }
}