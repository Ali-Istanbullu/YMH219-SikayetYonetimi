using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SikayetYonetimi.Api.Kimlik;

// OpenAPI belgesine "Bearer" kimlik dogrulamasini ekler: Scalar'da erisim anahtari girilip uclar denenebilsin.
internal sealed class JwtBelgeDuzenleyici : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument belge, OpenApiDocumentTransformerContext baglam, CancellationToken iptal)
    {
        belge.Components ??= new OpenApiComponents();
        belge.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        belge.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "POST /api/v1/kimlik/giris cevabindaki erisimAnahtari"
        };
        belge.Security ??= [];
        belge.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", belge)] = [] });
        return Task.CompletedTask;
    }
}
