using MiniNetflix.Identity.DTOs;
using MiniNetflix.Identity.Repositories.Interfaces;
using MiniNetflix.Identity.Services.Interfaces;
using MiniNetflix.Identity.Errors;
using AutoMapper;
using MiniNetflix.Identity.Data.Models;

namespace MiniNetflix.Identity.Services.Impl
{
    /// <inheritdoc />
    public class UserProfileService : IUserProfileService
    {
        private readonly IUserRepository _userRepository;
        private readonly IUserProfileRepository _userProfileRepository;
        private readonly IMapper _mapper;

        public UserProfileService(IUserRepository userRepository, IUserProfileRepository userProfileRepository, IMapper mapper)
        {
            _userRepository = userRepository;
            _userProfileRepository = userProfileRepository;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task<UserProfileDto?> GetAsync(Guid userId)
        {
            var user = await GetUserAsync(userId);
            var profile = await GetProfileAsync(user.Id);
            return _mapper.Map<UserProfileDto>(profile);
        }

        /// <inheritdoc />
        public async Task<UserProfileDto> CreateAsync(Guid userId, CreateUserProfileRequestDto request)
        {
            var user = await GetUserAsync(userId);
            if (await _userProfileRepository.GetByUserIdAsync(user.Id) != null)
                throw new ConflictException("profile_already_exists", "Профиль пользователя уже существует.");

            var birthDate = NormalizeBirthDate(request.BirthDate);
            var fullName = NormalizeFullName(request.FullName);
            var profile = _mapper.Map<UserProfile>(request);
            profile.UserId = user.Id;
            profile.User = user;
            profile.BirthDate = birthDate;
            profile.FullName = fullName;

            var created = await _userProfileRepository.CreateAsync(profile);
            return _mapper.Map<UserProfileDto>(created);
        }

        /// <inheritdoc />
        public async Task<UserProfileDto> UpdateAsync(Guid userId, UpdateUserProfileRequestDto request)
        {
            var user = await GetUserAsync(userId);
            var profile = await GetProfileAsync(user.Id);
            var birthDate = NormalizeBirthDate(request.BirthDate);
            var fullName = NormalizeFullName(request.FullName);

            _mapper.Map(request, profile);
            profile.BirthDate = birthDate;
            profile.FullName = fullName;
            var updated = await _userProfileRepository.UpdateAsync(profile);
            return _mapper.Map<UserProfileDto>(updated);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(Guid userId)
        {
            var user = await GetUserAsync(userId);
            if (!await _userProfileRepository.DeleteByUserIdAsync(user.Id))
                throw new NotFoundException("profile_not_found", "Профиль пользователя не найден");
            return true;
        }

        private async Task<User> GetUserAsync(Guid userId)
        {
            return await _userRepository.GetUserByUserIdAsync(userId) ?? throw new NotFoundException("user_not_found", "Пользователь не найден.");
        }

        private async Task<UserProfile> GetProfileAsync(int userId)
        {
            return await _userProfileRepository.GetByUserIdAsync(userId) ?? throw new NotFoundException("profile_not_found", "Профиль пользователя не найден.");
        }

        private static string? NormalizeFullName(string? fullName)
        {
            if (fullName?.Length > 256)
                throw new BusinessException("invalid_full_name", "ФИО не должно превышать 256 символов.");
            return string.IsNullOrWhiteSpace(fullName) ? null : fullName.Trim();
        }

        private static DateTime? NormalizeBirthDate(DateTimeOffset? birthDate)
        {
            if (birthDate == null)
                return null;

            var calendarDate = birthDate.Value.Date;
            if (calendarDate > DateTime.UtcNow.Date)
                throw new BusinessException("invalid_birth_date", "Дата рождения не может быть в будущем.");

            return DateTime.SpecifyKind(calendarDate, DateTimeKind.Utc);
        }
    }
}

