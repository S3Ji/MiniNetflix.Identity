using AutoMapper;
using MiniNetflix.Content.Data;
using MiniNetflix.Content.DTOs;
using MiniNetflix.Content.Errors;
using MiniNetflix.Content.Repositories;

namespace MiniNetflix.Content.Services;

public interface IMovieService
{
    Task<List<MovieDto>> ListAsync(string? subscriptionLevel, CancellationToken cancellationToken);
    Task<MovieDto> GetAsync(Guid id, string? subscriptionLevel, CancellationToken cancellationToken);
    Task<MovieDto> CreateAsync(CreateMovieRequestDto request, CancellationToken cancellationToken);
    Task<MovieDto> UpdateAsync(Guid id, UpdateMovieRequestDto request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public class MovieService(IMovieRepository repository, IMapper mapper) : IMovieService
{
    private static readonly string[] FreeLevels = ["Free"];
    private static readonly string[] PremiumLevels = ["Free", "Premium"];

    public async Task<List<MovieDto>> ListAsync(string? subscriptionLevel, CancellationToken cancellationToken)
    {
        var movies = await repository.ListAsync(AllowedLevels(subscriptionLevel), cancellationToken);
        return mapper.Map<List<MovieDto>>(movies);
    }

    public async Task<MovieDto> GetAsync(Guid id, string? subscriptionLevel, CancellationToken cancellationToken)
    {
        var movie = await FindAsync(id, cancellationToken);
        if (!AllowedLevels(subscriptionLevel).Contains(movie.RequiredSubscriptionLevel))
            throw new MovieAccessDeniedException();

        return mapper.Map<MovieDto>(movie);
    }

    public async Task<MovieDto> CreateAsync(CreateMovieRequestDto request, CancellationToken cancellationToken)
    {
        var movie = mapper.Map<Movie>(request);
        await repository.AddAsync(movie, cancellationToken);
        return mapper.Map<MovieDto>(movie);
    }

    public async Task<MovieDto> UpdateAsync(
        Guid id, UpdateMovieRequestDto request, CancellationToken cancellationToken)
    {
        var movie = await FindAsync(id, cancellationToken);
        mapper.Map(request, movie);
        await repository.SaveAsync(cancellationToken);
        return mapper.Map<MovieDto>(movie);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var movie = await FindAsync(id, cancellationToken);
        await repository.DeleteAsync(movie, cancellationToken);
    }

    private async Task<Movie> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await repository.FindAsync(id, cancellationToken) ?? throw new MovieNotFoundException();
    }

    private static string[] AllowedLevels(string? subscriptionLevel)
    {
        return subscriptionLevel == "Premium" ? PremiumLevels : FreeLevels;
    }
}
