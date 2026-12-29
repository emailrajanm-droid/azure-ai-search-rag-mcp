public sealed record SearchEvaluationCase(
    int ExpectedErrorNumber,
    string Question,
    string ExpectedAnswer);

public static class SearchEvaluationCases
{
    public static IReadOnlyList<SearchEvaluationCase> All { get; } =
    [
        new(1, "Why can't my API convert the JSON value from the request?",
            "The JSON is malformed or has the wrong data type. Validate the JSON and match property types to the request model."),
        new(2, "Why does my API return 400 model validation failed?",
            "A required field is missing or violates a validation rule. Check the response errors object and send valid values."),
        new(3, "Why does my API return 401 Unauthorized?",
            "The token may be missing, expired, or invalid. Send a valid Bearer token and check issuer, audience, and expiry."),
        new(4, "Why does a signed-in user get 403 Forbidden?",
            "The user lacks the required role or policy. Assign the needed role or claim and review the authorization policy."),
        new(5, "Why does my API endpoint return 404 Not Found?",
            "The URL or route may be wrong, or the record may not exist. Check route mapping and the resource ID."),
        new(6, "Why does the endpoint return 405 Method Not Allowed?",
            "The HTTP verb doesn't match the endpoint. Use the verb configured for that endpoint."),
        new(7, "Why am I getting 409 Conflict when saving a record?",
            "There may be a duplicate record or a concurrent change. Check for duplicates and handle concurrency with a row version."),
        new(8, "Why does the API return 415 Unsupported Media Type?",
            "The Content-Type header is missing or incorrect. Send Content-Type: application/json."),
        new(9, "Why am I getting 429 Too Many Requests?",
            "The client exceeded the rate limit. Wait for Retry-After and retry with backoff."),
        new(10, "What causes a NullReferenceException in my API?",
            "Code used an object that was null. Check for null and handle missing data before using the object."),
        new(11, "Why can't dependency injection resolve a service?",
            "The service wasn't registered. Register it with the dependency injection container, for example with AddScoped."),
        new(12, "Why do I get a second operation started on this DbContext instance?",
            "A DbContext is being used concurrently, often because an operation wasn't awaited or the context is shared across threads. Await database calls and use one context per operation."),
        new(13, "Why can't my application connect to SQL Server?",
            "The connection string may be wrong, SQL Server may be down, or a firewall may block the connection. Check the connection string, service, and firewall."),
        new(14, "Why does a SQL query time out?",
            "The query may be slow, lack an index, or be blocked. Check the execution plan, add indexes, and reduce blocking."),
        new(15, "Why does my application run out of SQL connections?",
            "Connections may not be disposed or may be held too long. Dispose connections and keep transactions short."),
        new(16, "Why does JSON serialization report a possible object cycle?",
            "Entities may reference each other. Return DTOs instead of EF entities."),
        new(17, "Why is my reverse proxy returning 502 Bad Gateway?",
            "The proxy received an invalid response, often because the app crashed. Check application logs, restart the app, and verify the proxy target."),
        new(18, "Why is my application returning 503 Service Unavailable?",
            "The app pool may be stopped, the app overloaded, or it may be under maintenance. Start the app pool, check health, and scale out if needed."),
        new(19, "Why did my request fail with 504 Gateway Timeout?",
            "A request or downstream call took too long. Optimize the slow call, adjust timeouts, or move the work to a background job."),
        new(20, "Why does my browser report CORS blocked with no Access-Control-Allow-Origin header?",
            "The browser origin isn't allowed by the API. Add a CORS policy allowing that client origin and call UseCors before authorization.")
    ];
}
