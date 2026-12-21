using News.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace News.Models
{
    public class NewsArticle  
    {
        [Key]
        public int NewsId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        [StringLength(500)]
        [ImageUrl(ErrorMessage = "Image URL must be a valid URL or a local path such as /images/example.jpg")]
        public string? ImageUrl { get; set; }

        [StringLength(50)]
        public string? Category { get; set; }

        [ForeignKey("Author")]
        public int AuthorId { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? UpdatedDate { get; set; }
        public int ViewCount { get; set; } = 0;

        
        public User? Author { get; set; }
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}