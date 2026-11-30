using Microsoft.Extensions.Options;
using Salamtak.services.Payments;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Salamtak.services.Tests.Payments;

public sealed class PaymobWebhookHmacVerifierTests
{
    private const string TestOnlySecret = "paymob-hmac-unit-test-secret";

    // Fixed reference digest generated independently with PowerShell's
    // HMACSHA512 over the documented canonical fixture string.
    private const string ValidSignature =
        "88bc85f46a28eba3af12176c68e76f4489680bd4e850303742afb118f96db387" +
        "edb3207f9734cc9cfae1036bf46f875e4cbbc48d65d5fe4790f07e45bf0fb0d3";

    private const string ValidCallback = """
        {
          "type": "TRANSACTION",
          "obj": {
            "id": 987654321,
            "pending": false,
            "amount_cents": 12345,
            "success": true,
            "is_auth": false,
            "is_capture": false,
            "is_standalone_payment": true,
            "is_voided": false,
            "is_refunded": false,
            "is_3d_secure": true,
            "integration_id": 4097558,
            "has_parent_transaction": false,
            "order": { "id": 217503754 },
            "created_at": "2024-06-13T11:33:44.592345",
            "currency": "EGP",
            "error_occured": false,
            "owner": 302852,
            "source_data": {
              "pan": "2346",
              "sub_type": "MasterCard",
              "type": "card"
            }
          }
        }
        """;

    public static IEnumerable<object[]> SignedFieldPaths => new[]
    {
        "obj.amount_cents",
        "obj.created_at",
        "obj.currency",
        "obj.error_occured",
        "obj.has_parent_transaction",
        "obj.id",
        "obj.integration_id",
        "obj.is_3d_secure",
        "obj.is_auth",
        "obj.is_capture",
        "obj.is_refunded",
        "obj.is_standalone_payment",
        "obj.is_voided",
        "obj.order.id",
        "obj.owner",
        "obj.pending",
        "obj.source_data.pan",
        "obj.source_data.sub_type",
        "obj.source_data.type",
        "obj.success"
    }.Select(path => new object[] { path });

    [Fact]
    public void AcceptsCorrectSignatureForCompleteCallback()
    {
        Assert.True(Verify(ValidCallback, ValidSignature));
    }

    [Fact]
    public void RejectsIncorrectSignature()
    {
        var incorrectSignature = new string('0', 128);

        Assert.False(Verify(ValidCallback, incorrectSignature));
    }

    [Fact]
    public void RejectsOriginalSignatureAfterSignedFieldChanges()
    {
        var changedCallback = ChangeField(
            ValidCallback,
            "obj.amount_cents",
            JsonValue.Create(12346));

        Assert.False(Verify(changedCallback, ValidSignature));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void RejectsMissingHmac(string? signature)
    {
        Assert.False(Verify(ValidCallback, signature));
    }

    [Theory]
    [InlineData("not-hex")]
    [InlineData("abcd")]
    public void RejectsMalformedHexHmac(string signature)
    {
        Assert.False(Verify(ValidCallback, signature));
    }

    [Fact]
    public void RejectsNonHexSignatureWithExpectedLength()
    {
        Assert.False(Verify(ValidCallback, new string('z', 128)));
    }

    [Theory]
    [MemberData(nameof(SignedFieldPaths))]
    public void RejectsMissingSignedField(string fieldPath)
    {
        var callback = ChangeField(ValidCallback, fieldPath, null, remove: true);

        Assert.False(Verify(callback, ValidSignature));
    }

    [Theory]
    [MemberData(nameof(SignedFieldPaths))]
    public void RejectsNullSignedField(string fieldPath)
    {
        var callback = ChangeField(ValidCallback, fieldPath, null);

        Assert.False(Verify(callback, ValidSignature));
    }

    private static bool Verify(string callback, string? signature)
    {
        var verifier = new PaymobWebhookHmacVerifier(
            Options.Create(new PaymobOptions
            {
                HmacSecret = TestOnlySecret
            }));

        using var document = JsonDocument.Parse(callback);
        return verifier.IsValid(document.RootElement, signature);
    }

    private static string ChangeField(
        string callback,
        string fieldPath,
        JsonNode? value,
        bool remove = false)
    {
        var root = JsonNode.Parse(callback)!.AsObject();
        var pathParts = fieldPath.Split('.');
        var parent = root;

        foreach (var part in pathParts[..^1])
        {
            parent = parent[part]!.AsObject();
        }

        if (remove)
        {
            parent.Remove(pathParts[^1]);
        }
        else
        {
            parent[pathParts[^1]] = value?.DeepClone();
        }

        return root.ToJsonString();
    }
}
