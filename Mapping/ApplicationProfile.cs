using AutoMapper;
using JobTracker.Api.Dtos;
using JobTracker.Api.Models;

namespace JobTracker.Api.Mapping;

public class ApplicationProfile : Profile
{
    public ApplicationProfile()
    {
        CreateMap<Application, ApplicationDto>();

        CreateMap<ApplicationCreateDto, Application>()
            .ForMember(dest => dest.AppliedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore());
    }
}
