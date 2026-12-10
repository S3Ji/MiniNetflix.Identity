using AutoMapper;
using MiniNetflix.Subscriptions.Data;
using MiniNetflix.Subscriptions.DTOs;

namespace MiniNetflix.Subscriptions.Mapping;

public sealed class SubscriptionMappingProfile : Profile
{
    public SubscriptionMappingProfile()
    {
        CreateMap<Subscription, SubscriptionDto>();
    }
}
