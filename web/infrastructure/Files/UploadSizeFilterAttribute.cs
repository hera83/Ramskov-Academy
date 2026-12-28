using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace web.Infrastructure.Files;

/// <summary>
/// Sætter grænsen for en upload og svarer 413 på en, der er for stor. Den kører før anti-forgery-filteret,
/// som læser formularen, så en for stor upload aldrig bliver læst.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class UploadSizeFilterAttribute(long maxBytes) : Attribute, IAuthorizationFilter, IOrderedFilter
{
    // Felter og skilletegn i formularen ud over selve filerne.
    private const long FormOverhead = 1024 * 1024;

    public int Order => 100;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        if (request.ContentLength > maxBytes + FormOverhead)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status413PayloadTooLarge);
            return;
        }

        if (context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } feature)
        {
            feature.MaxRequestBodySize = maxBytes + FormOverhead;
        }

        context.HttpContext.Features.Set<IFormFeature>(new FormFeature(request, new FormOptions { MultipartBodyLengthLimit = maxBytes + FormOverhead }));
    }
}
