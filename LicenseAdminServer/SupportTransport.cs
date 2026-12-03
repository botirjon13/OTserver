using System.Net;
using Microsoft.AspNetCore.Http;

internal static class SupportTransport
{
    public static bool RenderFreePublicOnlyEnabled(string? enabled, string? render, string? serviceType, string? cpuCount)
    {
        if (!string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase))
            return false;
        return string.Equals(render, "true", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(serviceType, "web", StringComparison.OrdinalIgnoreCase) &&
            cpuCount == "0.15";
    }

    public static bool IsSecure(HttpContext context, IReadOnlyList<IPNetwork> trustedProxies,
        bool allowLoopback, bool renderFreePublicOnly)
    {
        if (context.Request.IsHttps)
            return true;
        IPAddress? address = context.Connection.RemoteIpAddress;
        if (address is null)
            return false;
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (allowLoopback && IPAddress.IsLoopback(address))
            return true;
        if (renderFreePublicOnly && IPAddress.IsLoopback(address))
            return string.Equals(context.Request.Headers["X-Forwarded-Proto"].ToString(), "https", StringComparison.OrdinalIgnoreCase);
        return trustedProxies.Any(network => network.Contains(address)) &&
            string.Equals(context.Request.Headers["X-Forwarded-Proto"].ToString(), "https", StringComparison.OrdinalIgnoreCase);
    }
}
