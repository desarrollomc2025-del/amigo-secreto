using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace AmigoSecreto.Servicios;

/// <summary>
/// Cuando la petición llega por Amazon CloudFront (dirección *.cloudfront.net), toma de sus cabeceras
/// la IP real del visitante (para el límite de envíos por IP) y el nombre público del sitio (para los
/// enlaces de los correos). Solo se confía en ellas si traen la clave secreta que CloudFront agrega
/// en «X-Origen-CloudFront» (variable CLOUDFRONT_SECRETO); sin esa clave no hace nada.
/// </summary>
public sealed class OrigenCloudFront(RequestDelegate next, IConfiguration configuracion)
{
    private const string CabeceraSecreto = "X-Origen-CloudFront";
    private const string CabeceraHost = "X-Host-Publico";
    private const string CabeceraIp = "CloudFront-Viewer-Address";

    private readonly byte[]? secreto = string.IsNullOrWhiteSpace(configuracion["CLOUDFRONT_SECRETO"])
        ? null
        : SHA256.HashData(Encoding.UTF8.GetBytes(configuracion["CLOUDFRONT_SECRETO"]!.Trim()));

    public Task InvokeAsync(HttpContext ctx)
    {
        var cabeceras = ctx.Request.Headers;
        if (secreto is not null && cabeceras.TryGetValue(CabeceraSecreto, out var recibido)
            && CryptographicOperations.FixedTimeEquals(secreto, SHA256.HashData(Encoding.UTF8.GetBytes(recibido.ToString()))))
        {
            if (IpDeVisitante(cabeceras[CabeceraIp].ToString()) is { } ip)
                ctx.Connection.RemoteIpAddress = ip;
            if (cabeceras[CabeceraHost].ToString() is { Length: > 0 } host && Uri.CheckHostName(host) == UriHostNameType.Dns)
                ctx.Request.Host = new HostString(host);
        }
        // La cabecera secreta nunca llega a la aplicación.
        cabeceras.Remove(CabeceraSecreto);
        return next(ctx);
    }

    /// <summary>«203.0.113.5:443» o «2001:db8::1:443» → la IP sin el puerto.</summary>
    internal static IPAddress? IpDeVisitante(string valor)
    {
        var separador = valor.LastIndexOf(':');
        return separador > 0 && IPAddress.TryParse(valor[..separador], out var ip) ? ip : null;
    }
}
