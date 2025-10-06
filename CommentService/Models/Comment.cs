namespace CommentService.Models
{
    public class Comment
    {
        public Guid Id { get; set; }
        public Guid ArticleId { get; set; }
        public string? Author { get; set; }
        public string Body { get; set; } = default!;
        public bool IsFlagged { get; set; }
        public string? ModerationReason { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
