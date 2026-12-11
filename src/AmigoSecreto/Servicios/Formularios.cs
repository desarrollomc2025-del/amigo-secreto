using System.ComponentModel.DataAnnotations;
using AmigoSecreto.Data;

namespace AmigoSecreto.Servicios;

/// <summary>
/// Inscripción de un participante. Qué campos son obligatorios depende de la empresa
/// (<see cref="ReglasInscripcion"/>): la página llama a <see cref="Para"/> antes de validar.
/// </summary>
public sealed class ParticipanteForm : IValidatableObject
{
    [Required(ErrorMessage = "Escribe tu nombre completo.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 100 caracteres.")]
    public string? NombreCompleto { get; set; }

    [StringLength(150, ErrorMessage = "Cada opción admite hasta 150 caracteres.")]
    public string? Opcion1 { get; set; }

    [StringLength(150, ErrorMessage = "Cada opción admite hasta 150 caracteres.")]
    public string? Opcion2 { get; set; }

    [StringLength(150, ErrorMessage = "Cada opción admite hasta 150 caracteres.")]
    public string? Opcion3 { get; set; }

    [StringLength(150, ErrorMessage = "El lugar de compra admite hasta 150 caracteres.")]
    public string? LugarCompra { get; set; }

    [CorreoValido]
    public string? Correo { get; set; }

    [Required(ErrorMessage = "Indica si asistirás al convivio.")]
    public bool? Asistira { get; set; }

    /// <summary>Solo se usa al editar (campo oculto).</summary>
    public string? Codigo { get; set; }

    // Campo (no propiedad pública) para que el enlace del formulario no intente llenarlo con datos enviados.
    private Empresa? empresa;

    /// <summary>Indica la empresa cuyas reglas se aplican al validar. Devuelve el mismo formulario.</summary>
    public ParticipanteForm Para(Empresa e)
    {
        empresa = e;
        return this;
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        empresa is null ? [] : ReglasInscripcion.Validar(empresa, this);

    public static ParticipanteForm Desde(Participante p, Empresa e) => new ParticipanteForm
    {
        NombreCompleto = p.NombreCompleto,
        Opcion1 = p.Opcion1,
        Opcion2 = p.Opcion2,
        Opcion3 = p.Opcion3,
        LugarCompra = p.LugarCompra,
        Asistira = p.Asistira,
        Correo = p.Correo,
        Codigo = p.Codigo,
    }.Para(e);
}

/// <summary>Qué pide la inscripción según cómo configuró la empresa su intercambio, y los textos que lo describen.</summary>
public static class ReglasInscripcion
{
    public const int MaximoOpciones = 3;

    public static IEnumerable<ValidationResult> Validar(Empresa e, ParticipanteForm f)
    {
        var opciones = new[] { f.Opcion1, f.Opcion2, f.Opcion3 };
        for (var i = 0; i < Opciones(e); i++)
        {
            var valor = Texto.Limpiar(opciones[i]);
            if (valor.Length < 2)
                yield return new ValidationResult(
                    Opciones(e) == 1 ? $"Indica qué {e.Articulo} te gustaría recibir (al menos 2 caracteres)."
                                     : $"Escribe la opción {i + 1} (al menos 2 caracteres).",
                    [$"Opcion{i + 1}"]);
        }
        if (e.PedirLugarCompra && Texto.Limpiar(f.LugarCompra).Length < 2)
            yield return new ValidationResult(
                Opciones(e) == 1 ? "Indica dónde se puede comprar." : "Indica dónde se pueden comprar.",
                [nameof(ParticipanteForm.LugarCompra)]);
        if (e.ModoCorreo == ModoCorreo.Obligatorio && string.IsNullOrWhiteSpace(f.Correo))
            yield return new ValidationResult("Escribe tu correo electrónico.", [nameof(ParticipanteForm.Correo)]);
    }

    /// <summary>Copia al participante solo lo que la empresa pide (lo demás queda vacío).</summary>
    public static void Copiar(Empresa e, ParticipanteForm f, Participante p)
    {
        var n = Opciones(e);
        p.Opcion1 = Texto.Limpiar(f.Opcion1);
        p.Opcion2 = n >= 2 ? Texto.Limpiar(f.Opcion2) : "";
        p.Opcion3 = n >= 3 ? Texto.Limpiar(f.Opcion3) : "";
        p.LugarCompra = e.PedirLugarCompra ? Texto.Limpiar(f.LugarCompra) : "";
        var correo = Servicios.Correo.Normalizar(f.Correo);
        p.Correo = e.PideCorreo && correo.Length > 0 ? correo : null;
        p.Asistira = f.Asistira == true;
    }

    public static int Opciones(Empresa e) => Math.Clamp(e.CantidadOpciones, 1, MaximoOpciones);

    public static string Emoji(Empresa e) => e.Articulo.Contains("postre", StringComparison.OrdinalIgnoreCase) ? "🍰" : "🎁";

    /// <summary>«Postre que le gustaría» / «Opciones de regalo que le gustarían».</summary>
    public static string TituloOpciones(Empresa e) =>
        Opciones(e) == 1 ? $"{Mayuscula(e.Articulo)} que le gustaría" : $"Opciones de {e.Articulo} que le gustarían";

    /// <summary>«qué postre te gustaría recibir» / «3 opciones de regalo que te gustaría recibir».</summary>
    public static string QueEscribe(Empresa e) =>
        Opciones(e) == 1 ? $"qué {e.Articulo} te gustaría recibir" : $"{Opciones(e)} opciones de {e.Articulo} que te gustaría recibir";

    public static string Mayuscula(string texto) =>
        texto.Length == 0 ? texto : char.ToUpperInvariant(texto[0]) + texto[1..];

    /// <summary>«Monto del regalo: Q100», o null si la empresa no definió monto.</summary>
    public static string? TextoMonto(Empresa e) =>
        e.MontoIntercambio.Length > 0 ? $"Monto del {e.Articulo}: {e.MontoIntercambio}" : null;

    /// <summary>«3 opciones de regalo · correo obligatorio · envía el resultado por correo».</summary>
    public static string Resumen(Empresa e)
    {
        var n = Opciones(e);
        var partes = new List<string> { n == 1 ? $"1 {e.Articulo}" : $"{n} opciones de {e.Articulo}" };
        if (e.MontoIntercambio.Length > 0) partes.Add($"monto {e.MontoIntercambio}");
        if (e.PedirLugarCompra) partes.Add("con lugar de compra");
        partes.Add(e.ModoCorreo switch
        {
            ModoCorreo.Obligatorio => "correo obligatorio",
            ModoCorreo.Opcional => "correo opcional",
            _ => "sin correo",
        });
        partes.Add(e.EnviaCorreoAlSortear ? "envía el resultado por correo al sortear" : "no envía el resultado por correo");
        return string.Join(" · ", partes);
    }
}

/// <summary>Valida el formato del correo con <see cref="Correo.EsValido"/>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class CorreoValidoAttribute : ValidationAttribute
{
    public CorreoValidoAttribute() : base("Escribe un correo electrónico válido, por ejemplo nombre@gmail.com.") { }

    // El campo vacío lo resuelve [Required].
    public override bool IsValid(object? value) =>
        value is not string s || string.IsNullOrWhiteSpace(s) || Correo.EsValido(s);
}

public sealed class BusquedaForm
{
    [Required(ErrorMessage = "Escribe tu código personal.")]
    public string? Codigo { get; set; }
}

public sealed class AccesoForm
{
    [Required(ErrorMessage = "Escribe la clave de administración.")]
    public string? Clave { get; set; }
}
