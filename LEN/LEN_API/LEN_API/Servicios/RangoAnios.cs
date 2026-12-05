using LEN_API.Infraestructura;

namespace LEN_API.Servicios;

// Anios que aceptan el tablero y el reporte: de 2000 al siguiente al actual.
// Sin esto un anio absurdo desborda la fecha en SQL Server y sale como 500
public static class RangoAnios
{
    private const int Minimo = 2000;

    public static void Validar(int anio)
    {
        var maximo = DateTime.Now.Year + 1;

        if (anio < Minimo || anio > maximo)
            throw new ExcepcionNegocio($"El año debe estar entre {Minimo} y {maximo}.");
    }
}
