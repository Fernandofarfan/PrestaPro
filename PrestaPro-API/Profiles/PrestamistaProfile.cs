using AutoMapper;
using PrestaPro.DTOs;
using PrestaPro.Models;

namespace PrestaPro.Profiles;
    public class PrestamistaProfile : Profile
    {
        public PrestamistaProfile()
        {
            CreateMap<PrestamistaRegisterDto, Prestamista>()
                .ForMember(dest => dest.EsActivo, opt => opt.MapFrom(src => true))
                .ForMember(dest => dest.ContraseniaHash, opt => opt.Ignore()) 
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Prestamos, opt => opt.Ignore())
                .ForMember(dest => dest.MovimientosCaja, opt => opt.Ignore());

            CreateMap<Prestamista, PrestamistaResponseDTO>();
            CreateMap<CajaMovimiento, CajaMovimientoDTO>();
        }
    }
