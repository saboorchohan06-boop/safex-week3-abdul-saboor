using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafexWeek3project.Models
{
    public class Video
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string? ThumbnailUrl { get; set; }

        [StringLength(500)]
        public string? VideoUrl { get; set; }

        [Required]
        public int CategoryId { get; set; }

        [ForeignKey(nameof(CategoryId))]
        public Category? Category { get; set; }

        [Required]
        [StringLength(50)]
        [RegularExpression("^(Kids|General)$", ErrorMessage = "Audience must be either 'Kids' or 'General'.")]
        public string Audience { get; set; } = "General";

        [Range(0, 600)]
        public int DurationMinutes { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Draft";

        public int ViewCount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? PublishedAt { get; set; }
    }
}
