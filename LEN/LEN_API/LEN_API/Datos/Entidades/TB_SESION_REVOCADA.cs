using System;
using System.Collections.Generic;

namespace LEN_API.Datos.Entidades;

public partial class TB_SESION_REVOCADA
{
    public int IdSesionRevocada { get; set; }

    public Guid Jti { get; set; }

    public int IdUsuario { get; set; }

    public DateTime FechaVencimiento { get; set; }

    public DateTime FechaRevocacion { get; set; }

    public virtual TB_USUARIO IdUsuarioNavigation { get; set; } = null!;
}
