using System.Reflection;
using System.Security.Claims;

namespace Goto.Services;

public static class Extensions
{
    extension (DateTimeOffset)
    {
        public static DateTimeOffset Min(params DateTimeOffset?[] values)
        {
            return values.OrderBy(x => x).FirstOrDefault(x => x is not null, DateTimeOffset.UtcNow)!.Value;
        }
    }

    extension(HttpResponse response)
    {
        public bool IsSuccessStatusCode()
        {
            return response.StatusCode is >= 200 and < 400;
        }
    }

    extension(ClaimsPrincipal principal)
    {
        public string? GetCompanyPrefix()
        {
            var gcp = principal.FindFirstValue("gs1:gcp") ?? throw new InvalidOperationException("Principal does not have company prefix claim");

            return gcp == "*" ? null : gcp;
        }
    }

    extension(Uri uri)
    {
        public string BaseUrl => string.Concat(uri.Scheme, "://", uri.Host, (uri.Port != 80 && uri.Port != 443) ? $":{uri.Port}" : "");
    }

    extension(Assembly assembly)
    {
        public string GetVersion() => assembly.GetName().Version?.ToString(3) ?? "DEV";
    }

    extension<T>(IQueryable<T> query)
    {
        public T Get(Func<T, bool> predicate)
        {
            return query.FirstOrDefault(predicate) ?? throw new NullReferenceException($"Entity not found.");
        }
    }

    extension<T>(IEnumerable<T> query)
    {
        public T Get(Func<T, bool> predicate)
        {
            return query.FirstOrDefault(predicate) ?? throw new NullReferenceException($"Entity not found.");
        }
    }
}
