using Microsoft.EntityFrameworkCore;

namespace MiniNetflix.Content.Data;

public class ContentDbContext(DbContextOptions<ContentDbContext> options) : DbContext(options)
{
    public DbSet<Movie> Movies => Set<Movie>();
}
