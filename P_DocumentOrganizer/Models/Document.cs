
using System.ComponentModel.DataAnnotations;

namespace P_DocumnetOrganizer.Models
{
    public class Document
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public string FileName { get; set; } = string.Empty;

        [Required]
        public string FilePath { get; set; } = string.Empty;

        public string? ContentType { get; set; }

        public long FileSize { get; set; }

        public int? CategoryId { get; set; }

        public Category? Category { get; set; }

        public string UserId { get; set; } = string.Empty;

        public DateTime UploadedAt { get; set; } = DateTime.Now;

        public bool IsFavorite { get; set; } = false;

        public DateTime? ExpiryDate { get; set; }

        public string? Notes { get; set; }
    }
}
