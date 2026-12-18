using System.Net;
using System.Text;

namespace ForzaX.Core.Tests;

/// <summary>Testler için sahte HTTP yanıtları.</summary>
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> _routes = new(StringComparer.OrdinalIgnoreCase);

    public int RequestCount { get; private set; }

    public FakeHttpHandler Map(string url, string body, HttpStatusCode status = HttpStatusCode.OK,
        string mediaType = "application/xml")
        => Map(url, Encoding.UTF8.GetBytes(body), status, mediaType);

    public FakeHttpHandler Map(string url, byte[] body, HttpStatusCode status = HttpStatusCode.OK,
        string mediaType = "application/octet-stream")
    {
        _routes[url] = () =>
        {
            var response = new HttpResponseMessage(status)
            {
                Content = new ByteArrayContent(body)
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
            return response;
        };
        return this;
    }

    public FakeHttpHandler Fail(string url, HttpStatusCode status = HttpStatusCode.InternalServerError)
        => Map(url, "hata", status, "text/plain");

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;
        var url = request.RequestUri?.ToString() ?? "";
        if (_routes.TryGetValue(url, out var factory))
            return Task.FromResult(factory());

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    public HttpClient CreateClient() => new(this);
}
