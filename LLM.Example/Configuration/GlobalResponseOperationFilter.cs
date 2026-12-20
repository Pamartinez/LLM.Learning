using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LLM.Example.Configuration;

public class GlobalResponseOperationFilter : IOperationFilter
{
    private const string FallbackMediaType = "application/json";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Responses ??= new OpenApiResponses();

        AddResponseIfMissing(operation.Responses, context, StatusCodes.Status400BadRequest,
            "Bad Request - the request is missing required fields or is invalid.");
        AddResponseIfMissing(operation.Responses, context, StatusCodes.Status502BadGateway,
            "Bad Gateway - the model returned an unusable response.");
        AddResponseIfMissing(operation.Responses, context, StatusCodes.Status504GatewayTimeout,
            "Gateway Timeout - the model did not answer in time.");
        AddResponseIfMissing(operation.Responses, context, StatusCodes.Status429TooManyRequests,
            "Too Many Requests - the model's quota is used up.");
    }

    private static void AddResponseIfMissing(
        OpenApiResponses responses, OperationFilterContext context, int statusCode, string description)
    {
        var key = statusCode.ToString();
        if (responses.ContainsKey(key))
        {
            return;
        }

        var schema = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails), context.SchemaRepository);

        var mediaTypes = context.ApiDescription.SupportedResponseTypes
            .SelectMany(responseType => responseType.ApiResponseFormats)
            .Select(format => format.MediaType)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (mediaTypes.Count == 0)
        {
            mediaTypes.Add(FallbackMediaType);
        }

        responses.TryAdd(key, new OpenApiResponse
        {
            Description = description,
            Content = mediaTypes.ToDictionary(mediaType => mediaType, IOpenApiMediaType (_) => new OpenApiMediaType { Schema = schema })
        });
    }
}
