using System.ComponentModel.DataAnnotations;

namespace MiniNetflix.Content.DTOs;

public record MovieDto(
    Guid Id, string Title, string Description, string Genre, int ReleaseYear,
    string RequiredSubscriptionLevel, DateTime CreatedAt);

public abstract class MovieWriteRequestDto
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Genre { get; set; } = string.Empty;

    [Range(1888, 9999)]
    public int ReleaseYear { get; set; }

    [Required, RegularExpression("^(Free|Premium)$")]
    public string RequiredSubscriptionLevel { get; set; } = "Free";
}

public class CreateMovieRequestDto : MovieWriteRequestDto { }

public class UpdateMovieRequestDto : MovieWriteRequestDto { }
