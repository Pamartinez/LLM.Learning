using System.ClientModel;

namespace LLM.Example.Ai;

public static class ProviderErrors
{
    public static bool IsRateLimited(Exception exception) =>
        GetStatusCode(exception) == StatusCodes.Status429TooManyRequests;

    public static bool IsProviderFailure(Exception exception) =>
        exception is Google.GenAI.ApiException or ClientResultException or HttpRequestException;

    public static int? GetStatusCode(Exception exception)
    {
        if (exception is Google.GenAI.ClientError clientError)
        {
            return clientError.StatusCode;
        }

        if (exception is Google.GenAI.ServerError serverError)
        {
            return serverError.StatusCode;
        }

        if (exception is ClientResultException resultException)
        {
            return resultException.Status;
        }

        if (exception is HttpRequestException httpException)
        {
            return (int?)httpException.StatusCode;
        }

        return null;
    }
}
