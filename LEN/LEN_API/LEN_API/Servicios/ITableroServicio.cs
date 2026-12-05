using LEN_API.Dtos;

namespace LEN_API.Servicios;

public interface ITableroServicio
{
    // HU-REP-001 y 002. Sin anio, el actual
    Task<TableroDto> Consultar(int? anio);
}
