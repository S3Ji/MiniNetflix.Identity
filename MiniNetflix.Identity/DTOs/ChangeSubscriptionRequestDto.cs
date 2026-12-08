using System.ComponentModel.DataAnnotations;
namespace MiniNetflix.Identity.DTOs
{
    /// <summary>
    /// DTO запроса на изменение подписки (запрос в сервис Subscription).
    /// </summary>
    public class ChangeSubscriptionRequestDto
    {
        // Поля намеренно не добавлены.
        // Студенты самостоятельно добавят нужные свойства (что меняем, на что, параметры и т.д.).
        [Required]
        [RegularExpression("^(Free|Standard|Premium)$")]
        public string Level { get; set; } = string.Empty;

        [Range(1, 12)]
        public int Months { get; set; } = 1;
    }
}

