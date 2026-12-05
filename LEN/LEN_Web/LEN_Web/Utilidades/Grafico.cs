namespace LEN_Web.Utilidades
{
    public static class Grafico
    {
        // El largo de una barra se pinta con una clase por pasos de 5, porque no
        // se permite estilo en linea. Minimo 5 si hubo algo: asi un mes flojo no
        // se ve igual que un mes en cero
        public static int Porcentaje(decimal valor, decimal mayor)
        {
            if (valor <= 0 || mayor <= 0)
                return 0;

            var crudo = (double)(valor / mayor) * 100;
            var paso = (int)Math.Round(crudo / 5, MidpointRounding.AwayFromZero) * 5;

            return Math.Clamp(paso, 5, 100);
        }
    }
}
