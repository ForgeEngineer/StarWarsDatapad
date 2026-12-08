using System.Net;
using System.Text;

namespace StarWarsDatapad.UnitTests.Fakes;

/// <summary>
/// An <see cref="HttpMessageHandler"/> that replays queued responses (or exceptions) in order
/// and records every requested URI. Lets unit tests drive a real <see cref="HttpClient"/> without the network.
/// </summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses = new();

    public List<Uri> RequestedUris { get; } = [];

    public StubHttpMessageHandler RespondWithJson(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        _responses.Enqueue(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        });
        return this;
    }

    public StubHttpMessageHandler RespondWithStatus(HttpStatusCode status)
    {
        _responses.Enqueue(_ => new HttpResponseMessage(status) { Content = new StringContent(string.Empty) });
        return this;
    }

    public StubHttpMessageHandler Throw(Exception exception)
    {
        _responses.Enqueue(_ => throw exception);
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestedUris.Add(request.RequestUri!);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_responses.Count == 0)
            {
                throw new InvalidOperationException($"No response queued for {request.RequestUri}.");
            }

            return Task.FromResult(_responses.Dequeue()(request));
        }
        catch (Exception ex)
        {
            return Task.FromException<HttpResponseMessage>(ex);
        }
    }
}
