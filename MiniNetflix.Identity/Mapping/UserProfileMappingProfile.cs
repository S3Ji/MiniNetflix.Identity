using AutoMapper;
using MiniNetflix.Identity.Data.Models;
using MiniNetflix.Identity.DTOs;

namespace MiniNetflix.Identity.Mapping
{
    /// <summary>
    /// Профиль AutoMapper для профиля пользователя.
    /// </summary>
    public class UserProfileMappingProfile : Profile
    {
        public UserProfileMappingProfile()
        {
            CreateMap<UserProfile, UserProfileDto>()
                .ForMember(d => d.UserId, o => o.MapFrom(s => s.User.UserId));

            CreateMap<CreateUserProfileRequestDto, UserProfile>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.BirthDate, o => o.Ignore());

            CreateMap<UpdateUserProfileRequestDto, UserProfile>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.BirthDate, o => o.Ignore());
        }
    }
}

