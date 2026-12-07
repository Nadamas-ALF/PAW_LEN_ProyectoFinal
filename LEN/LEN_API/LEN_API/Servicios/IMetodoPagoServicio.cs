using LEN_API.Dtos;

namespace LEN_API.Servicios;

public interface IMetodoPagoServicio
{
    Task<List<MetodoPagoDto>> Listar();
}