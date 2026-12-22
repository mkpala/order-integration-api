# Order Integration API (.NET 11)

Sample service that forwards orders to a partner API, with retries and duplicate protection.

- Input validation
- Retries with exponential backoff on 5xx, 408, 429 and timeouts
- No retry on permanent errors
- Repeated or concurrent requests for the same order id share one send
- Structured logging

Run: `dotnet run --urls http://localhost:5080`, then `sh test.sh`.

The partner service is a built-in fake. Sent-order state is kept in memory, so it is lost on restart; a real system would persist it and send an idempotency key to the partner.
