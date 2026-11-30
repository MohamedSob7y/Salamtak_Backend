using System.Text.Json;

namespace Salamtak.services.Abstractions.Interfaces_Services
{
    public interface IPaymobWebhookHmacVerifier
    {
        bool IsValid(JsonElement payload, string? providedHmac);
    }
}
