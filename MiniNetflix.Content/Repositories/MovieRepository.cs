using Microsoft.EntityFrameworkCore;
using MiniNetflix.Content.Data;

namespace MiniNetflix.Content.Repositories;

public interface IMovieRepository
{
    Task<List<Movie>> ListAsync(string[] allowedLevels, CancellationToken cancellationToken);
    Task<Movie?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Movie movie, CancellationToken cancellationToken);
    Task SaveAsync(CancellationToken cancellationToken);
    Task DeleteAsync(Movie movie, CancellationToken cancellationToken);
}

public class MovieRepository(ContentDbContext db) : IMovieRepository
{
    public Task<List<Movie>> ListAsync(string[] allowedLevels, CancellationToken cancellationToken)
    {
        return db.Movies.AsNoTracking()
            .Where(movie => allowedLevels.Contains(movie.RequiredSubscriptionLevel))
            .OrderBy(movie => movie.Title)
            .ThenBy(movie => movie.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Movie?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Movies.SingleOrDefaultAsync(movie => movie.Id == id, cancellationToken);
    }

    public async Task AddAsync(Movie movie, CancellationToken cancellationToken)
    {
        db.Movies.Add(movie);
        await SaveAsync(cancellationToken);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Movie movie, CancellationToken cancellationToken)
    {
        db.Movies.Remove(movie);
        await SaveAsync(cancellationToken);
    }
}
