using System.ComponentModel.DataAnnotations;
namespace MiniNetflix.Identity.DTOs
{
    /// <summary>
    /// DTO запроса на создание профиля пользователя.
    /// </summary>
    public class CreateUserProfileRequestDto
    {
        // Поля намеренно не добавлены.
        // Студенты самостоятельно добавят нужные свойства (AvatarId, ФИО, дата рождения и т.д.).
        public Guid? AvatarId { get; set; }

        [MaxLength(256)]
        public string? FullName { get; set; }

        public DateTimeOffset? BirthDate { get; set; }
    }
}

