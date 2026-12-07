using LEN_API.Dtos;
using LEN_API.Repositorios;

namespace LEN_API.Servicios;

public class MetodoPagoServicio : IMetodoPagoServicio
{
    private readonly IMetodoPagoRepositorio _repositorio;

    public MetodoPagoServicio(
        IMetodoPagoRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<List<MetodoPagoDto>> Listar()
    {
        return await _repositorio.Listar();
    }
}