namespace MiniNetflix.Identity.DTOs
{
    /// <summary>
    /// DTO профиля пользователя для ответов API.
    /// </summary>
    public class UserProfileDto
    {
        // Поля намеренно не добавлены.
        // Студенты самостоятельно добавят нужные свойства (AvatarId, ФИО, дата рождения и т.д.).
        public Guid UserId { get; set; }
        public Guid? AvatarId { get; set; }
        public string? FullName { get; set; }
        public DateTime? BirthDate { get; set; }
    }
}

