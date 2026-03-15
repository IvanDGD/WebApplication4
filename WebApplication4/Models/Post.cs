using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WebApplication4.Models
{
    public class Post
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Название поста обязательно")]
        [StringLength(200, ErrorMessage = "Название не может быть более 200 символов")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Содержание поста обязательно")]
        [StringLength(5000, ErrorMessage = "Содержание не может быть более 5000 символов")]
        public string Content { get; set; }

        [Url(ErrorMessage = "Некорректный URL изображения")]
        public string? ImageURL { get; set; }

        [ValidateNever]
        public string UserId { get; set; }

        [ValidateNever]
        public User? User { get; set; }

        public PostVisibility Visibility { get; set; } = PostVisibility.Public;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsHidden { get; set; } = false;
    }

    public enum PostVisibility
    {
        Public,
        Private,
        FriendsOnly
    }
}