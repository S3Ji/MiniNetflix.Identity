using AutoMapper;
using MiniNetflix.Content.Data;
using MiniNetflix.Content.DTOs;

namespace MiniNetflix.Content.Mapping;

public class MovieMappingProfile : Profile
{
    public MovieMappingProfile()
    {
        CreateMap<Movie, MovieDto>();
        CreateMap<CreateMovieRequestDto, Movie>()
            .ForMember(movie => movie.Id, options => options.Ignore())
            .ForMember(movie => movie.CreatedAt, options => options.Ignore());
        CreateMap<UpdateMovieRequestDto, Movie>()
            .ForMember(movie => movie.Id, options => options.Ignore())
            .ForMember(movie => movie.CreatedAt, options => options.Ignore());
    }
}
