using Microsoft.Extensions.Options;
using Salamtak.services.Abstractions.Interfaces_Services;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Salamtak.services.Payments
{
    public sealed class PaymobWebhookHmacVerifier
        : IPaymobWebhookHmacVerifier
    {
        private const int HmacSha512Bytes = 64;

        private static readonly UTF8Encoding StrictUtf8 =
            new(false, true);

        private readonly string _secret;

        public PaymobWebhookHmacVerifier(
            IOptions<PaymobOptions> options)
        {
            _secret = options.Value.HmacSecret;
        }

        public bool IsValid(
            JsonElement payload,
            string? providedHmac)
        {
            var secretBytes = GetSecretBytes();

            if (string.IsNullOrWhiteSpace(providedHmac) ||
                providedHmac.Length != HmacSha512Bytes * 2 ||
                !TryBuildCanonicalData(payload, out var canonicalData))
            {
                return false;
            }

            byte[] suppliedDigest;

            try
            {
                suppliedDigest = Convert.FromHexString(providedHmac);
            }
            catch (FormatException)
            {
                return false;
            }

            if (suppliedDigest.Length != HmacSha512Bytes)
            {
                return false;
            }

            byte[] canonicalBytes;

            try
            {
                canonicalBytes = StrictUtf8.GetBytes(canonicalData);
            }
            catch (EncoderFallbackException)
            {
                return false;
            }

            var expectedDigest = HMACSHA512.HashData(
                secretBytes,
                canonicalBytes);

            return CryptographicOperations.FixedTimeEquals(
                expectedDigest,
                suppliedDigest);
        }

        private byte[] GetSecretBytes()
        {
            if (string.IsNullOrWhiteSpace(_secret))
            {
                throw new InvalidOperationException(
                    "Paymob webhook verification is not configured.");
            }

            try
            {
                return StrictUtf8.GetBytes(_secret);
            }
            catch (EncoderFallbackException exception)
            {
                throw new InvalidOperationException(
                    "Paymob webhook verification is not configured.",
                    exception);
            }
        }

        private static bool TryBuildCanonicalData(
            JsonElement payload,
            out string canonicalData)
        {
            canonicalData = string.Empty;

            if (payload.ValueKind != JsonValueKind.Object ||
                !TryGetString(payload, "type", out var type) ||
                !string.Equals(type, "TRANSACTION", StringComparison.Ordinal) ||
                !TryGetObject(payload, "obj", out var obj) ||
                !TryGetObject(obj, "order", out var order) ||
                !TryGetObject(obj, "source_data", out var sourceData))
            {
                return false;
            }

            var fields = new string[20];

            if (!TryGetInteger(obj, "amount_cents", out fields[0]) ||
                !TryGetString(obj, "created_at", out fields[1]) ||
                !TryGetString(obj, "currency", out fields[2]) ||
                !TryGetBoolean(obj, "error_occured", out fields[3]) ||
                !TryGetBoolean(obj, "has_parent_transaction", out fields[4]) ||
                !TryGetInteger(obj, "id", out fields[5]) ||
                !TryGetInteger(obj, "integration_id", out fields[6]) ||
                !TryGetBoolean(obj, "is_3d_secure", out fields[7]) ||
                !TryGetBoolean(obj, "is_auth", out fields[8]) ||
                !TryGetBoolean(obj, "is_capture", out fields[9]) ||
                !TryGetBoolean(obj, "is_refunded", out fields[10]) ||
                !TryGetBoolean(obj, "is_standalone_payment", out fields[11]) ||
                !TryGetBoolean(obj, "is_voided", out fields[12]) ||
                !TryGetInteger(order, "id", out fields[13]) ||
                !TryGetInteger(obj, "owner", out fields[14]) ||
                !TryGetBoolean(obj, "pending", out fields[15]) ||
                !TryGetString(sourceData, "pan", out fields[16]) ||
                !TryGetString(sourceData, "sub_type", out fields[17]) ||
                !TryGetString(sourceData, "type", out fields[18]) ||
                !TryGetBoolean(obj, "success", out fields[19]))
            {
                return false;
            }

            canonicalData = string.Concat(fields);
            return true;
        }

        private static bool TryGetObject(
            JsonElement parent,
            string propertyName,
            out JsonElement value)
        {
            value = default;

            return parent.TryGetProperty(propertyName, out value) &&
                value.ValueKind == JsonValueKind.Object;
        }

        private static bool TryGetString(
            JsonElement parent,
            string propertyName,
            out string value)
        {
            value = string.Empty;

            if (!parent.TryGetProperty(propertyName, out var element) ||
                element.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            value = element.GetString()!;
            return true;
        }

        private static bool TryGetInteger(
            JsonElement parent,
            string propertyName,
            out string value)
        {
            value = string.Empty;

            if (!parent.TryGetProperty(propertyName, out var element) ||
                element.ValueKind != JsonValueKind.Number ||
                !element.TryGetInt64(out var number))
            {
                return false;
            }

            value = number.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        private static bool TryGetBoolean(
            JsonElement parent,
            string propertyName,
            out string value)
        {
            value = string.Empty;

            if (!parent.TryGetProperty(propertyName, out var element) ||
                (element.ValueKind != JsonValueKind.True &&
                 element.ValueKind != JsonValueKind.False))
            {
                return false;
            }

            value = element.GetBoolean() ? "true" : "false";
            return true;
        }
    }
}
