using News.Models;
using System.ComponentModel.DataAnnotations;

namespace News.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public bool IsAdmin { get; set; } = false;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        
        public ICollection<NewsArticle> NewsArticles { get; set; } = new List<NewsArticle>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}