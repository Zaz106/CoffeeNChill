using Azure;

namespace CoffeeNChill.Functions.Services;

public static class StorageFailures
{
    // Azure.Core may aggregate the exhausted network attempts rather than throw one RequestFailedException.
    public static bool IsUnavailable(Exception exception) => exception switch
    {
        RequestFailedException or HttpRequestException or TimeoutException or TaskCanceledException => true,
        AggregateException aggregate => aggregate.InnerExceptions.Count > 0 && aggregate.InnerExceptions.All(IsUnavailable),
        _ => false
    };
}
