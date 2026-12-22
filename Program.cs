using System.Collections.Concurrent;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
var baseUrl = builder.Configuration["Partner:BaseUrl"] ?? "http://localhost:5080";
builder.Services.AddHttpClient("partner", c =>
{
    c.BaseAddress = new Uri(baseUrl);
    c.Timeout = TimeSpan.FromSeconds(5);
});
var app = builder.Build();

// shortcut: kayıtlar bellekte, yeniden başlatınca silinir; gerçek işte veritabanına yazılır.
var sent = new ConcurrentDictionary<string, Lazy<Task<bool>>>();

app.MapPost("/orders", async (Order order, IHttpClientFactory factory, ILogger<Program> log) =>
{
    if (string.IsNullOrWhiteSpace(order.Id) || order.Amount <= 0)
        return Results.BadRequest("Id dolu ve Amount sıfırdan büyük olmalı.");

    // Aynı sipariş aynı anda iki kez gelse de karşı tarafa tek gönderim yapılır.
    var job = sent.GetOrAdd(order.Id, _ => new(() => SendAsync(order, factory.CreateClient("partner"), log)));
    if (await job.Value) return Results.Ok(new { order.Id, status = "sent" });

    sent.TryRemove(new(order.Id, job)); // başarısız gönderim sonradan tekrar denenebilsin
    return Results.StatusCode(StatusCodes.Status502BadGateway);
});

// Deneme amaçlı sahte karşı servis: her siparişin ilk iki isteğinde hata verir.
var tries = new ConcurrentDictionary<string, int>();
app.MapPost("/fake-partner", (Order order) =>
    tries.AddOrUpdate(order.Id, 1, (_, n) => n + 1) < 3 ? Results.StatusCode(503) : Results.Ok());

app.Run();

static async Task<bool> SendAsync(Order order, HttpClient client, ILogger log)
{
    for (var attempt = 1; attempt <= 4; attempt++)
    {
        try
        {
            using var response = await client.PostAsJsonAsync("/fake-partner", order);
            if (response.IsSuccessStatusCode) return true;
            var code = (int)response.StatusCode;
            log.LogWarning("Order {Id} attempt {Attempt}: HTTP {Code}", order.Id, attempt, code);
            if (code < 500 && code is not (408 or 429)) return false; // kalıcı hata, tekrar deneme
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogWarning(ex, "Order {Id} attempt {Attempt} failed", order.Id, attempt);
        }
        if (attempt < 4) await Task.Delay(TimeSpan.FromMilliseconds(200 * (1 << attempt)));
    }
    log.LogError("Order {Id} could not be sent", order.Id);
    return false;
}

record Order(string Id, decimal Amount);
