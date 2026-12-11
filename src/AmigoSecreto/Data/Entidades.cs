namespace AmigoSecreto.Data;

/// <summary>
/// Empresa u organización que hace su propio intercambio: tiene sus inscritos, su sorteo, su clave
/// de organizador y su dirección propia (/{Slug}). Las empresas no ven los datos de las demás.
/// </summary>
public sealed class Empresa
{
    public int Id { get; set; }

    /// <summary>Identificador en la URL: minúsculas, números y guiones (ver <see cref="Servicios.Slug"/>).</summary>
    public required string Slug { get; set; }

    public required string Nombre { get; set; }

    /// <summary>Texto bajo el nombre, p. ej. «Intercambio de postres».</summary>
    public required string Subtitulo { get; set; }

    /// <summary>Cuándo se hará el sorteo, en texto libre: «el sábado 21 de noviembre a las 9:00 p. m.». Vacío = sin anunciar.</summary>
    public string FechaSorteo { get; set; } = "";

    /// <summary>Hash de la clave del organizador de esta empresa (<see cref="Servicios.HashClave"/>). Nulo = solo con ADMIN_KEY.</summary>
    public string? ClaveHash { get; set; }

    /// <summary>La que se muestra en la página principal (/) y en las direcciones sin empresa. Como máximo una.</summary>
    public bool Predeterminada { get; set; }

    // ---------- Cómo es el intercambio (lo configuran el administrador y el organizador) ----------

    /// <summary>Qué se intercambia, en singular y minúsculas: «postre», «regalo», «libro»…</summary>
    public string Articulo { get; set; } = "postre";

    /// <summary>Cuántas opciones escribe cada participante (1 a 3), p. ej. «elige 3 posibles regalos».</summary>
    public int CantidadOpciones { get; set; } = 1;

    /// <summary>Si la inscripción pregunta dónde se puede comprar.</summary>
    public bool PedirLugarCompra { get; set; } = true;

    /// <summary>Monto del intercambio en texto libre: «Q100», «entre Q100 y Q150». Vacío = sin monto definido.</summary>
    public string MontoIntercambio { get; set; } = "";

    public ModoCorreo ModoCorreo { get; set; } = ModoCorreo.Obligatorio;

    /// <summary>Al realizar o rehacer el sorteo se envía a cada participante su amigo secreto por correo.</summary>
    public bool EnviarCorreoAlSortear { get; set; } = true;

    public bool SorteoRealizado { get; set; }
    public DateTime? FechaSorteoUtc { get; set; }
    public DateTime FechaCreacionUtc { get; set; }

    public bool PideCorreo => ModoCorreo != ModoCorreo.NoPedir;
    public bool EnviaCorreoAlSortear => EnviarCorreoAlSortear && PideCorreo;
}

/// <summary>Si la inscripción pide correo. Se guarda como número en la base.</summary>
public enum ModoCorreo
{
    Obligatorio = 0,
    Opcional = 1,
    NoPedir = 2,
}

public sealed class Participante
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    public required string NombreCompleto { get; set; }

    /// <summary>Nombre en mayúsculas y sin tildes; sirve para evitar inscripciones duplicadas dentro de la empresa.</summary>
    public required string NombreNormalizado { get; set; }

    /// <summary>Primera opción de lo que le gustaría recibir (columna «Postre», de cuando solo había postres).</summary>
    public required string Opcion1 { get; set; }

    /// <summary>Opciones 2 y 3; vacías si la empresa pide menos opciones.</summary>
    public string Opcion2 { get; set; } = "";
    public string Opcion3 { get; set; } = "";

    /// <summary>Dónde se puede comprar; vacío si la empresa no lo pide.</summary>
    public string LugarCompra { get; set; } = "";
    public bool Asistira { get; set; }

    /// <summary>Correo para enviarle su código. Nulo en inscripciones anteriores a este campo.</summary>
    public string? Correo { get; set; }

    /// <summary>Código personal de 6 caracteres (ver <see cref="Servicios.CodigoPersonal"/>). Único en toda la base.</summary>
    public required string Codigo { get; set; }

    public DateTime FechaInscripcionUtc { get; set; }
    public DateTime? FechaActualizacionUtc { get; set; }

    /// <summary>Las opciones escritas, en orden y sin las vacías.</summary>
    public IReadOnlyList<string> Opciones =>
        new[] { Opcion1, Opcion2, Opcion3 }.Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
}

/// <summary>Quién (<see cref="DaId"/>) le regala a quién (<see cref="RecibeId"/>). Ambos son de la misma empresa.</summary>
public sealed class Asignacion
{
    public int DaId { get; set; }
    public int RecibeId { get; set; }

    public Participante? Da { get; set; }
    public Participante? Recibe { get; set; }
}
