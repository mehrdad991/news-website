using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace News.Models
{
    public class Comment
    {
        [Key]
        public int CommentId { get; set; }

        [ForeignKey("NewsArticle")]  
        public int NewsId { get; set; }

        [ForeignKey("User")]
        public int UserId { get; set; }

        [Required]
        [StringLength(1000)]
        public string CommentText { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.Now;


        public NewsArticle? NewsArticle { get; set; }
        public User? User { get; set; }
    }
}