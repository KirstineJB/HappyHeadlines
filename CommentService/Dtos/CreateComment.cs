namespace CommentService.Dtos;

public class CreateComment
{
    public Guid ArticleId { get; set; }
    public string? Author { get; set; }
    public string Body { get; set; } = string.Empty;
}