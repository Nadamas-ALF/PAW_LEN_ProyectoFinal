using LEN_API.Dtos;

namespace LEN_API.Repositorios;

public interface IMetodoPagoRepositorio
{
    Task<List<MetodoPagoDto>> Listar();
}