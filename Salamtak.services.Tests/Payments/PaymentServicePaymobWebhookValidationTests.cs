using Microsoft.Extensions.Options;
using Salamtak.Domain.Interfaces.Repository;
using Salamtak.Domain.Interfaces.UnitOfWork;
using Salamtak.Domain.Models;
using Salamtak.Domain.Models.Common_Entity;
using Salamtak.Domain.Models.Enums;
using Salamtak.Domain.Specifications;
using Salamtak.services.Abstractions.Interfaces_Services;
using Salamtak.services.Exceptions;
using Salamtak.services.Implementation_Of_Services;
using Salamtak.services.Payments;
using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Salamtak.services.Tests.Payments;

public sealed class PaymentServicePaymobWebhookValidationTests
{
    private const int ConfiguredIntegrationId = 4097558;
    private const string ConfiguredCurrency = "EGP";

    [Fact]
    public async Task MatchingTransactionDataProcessesSuccessAndSavesOnce()
    {
        var fixture = CreateFixture(123.45m);

        await fixture.Service.HandlePaymobWebhookAsync(
            CreatePayload(fixture.Payment, 12345),
            "test-hmac");

        Assert.Equal(PaymentStatus.Paid, fixture.Payment.Status);
        Assert.Equal("987654321", fixture.Payment.PaymobTransactionId);
        Assert.NotNull(fixture.Payment.PaidAt);
        Assert.Equal(1, fixture.PaymentRepository.UpdateCalls);
        Assert.Equal(1, fixture.AppointmentRepository.GetByIdCalls);
        Assert.Equal(AppointmentStatus.Confirmed, fixture.Appointment.Status);
        Assert.Equal(1, fixture.AppointmentRepository.UpdateCalls);
        Assert.Equal(1, fixture.UnitOfWork.SaveChangesCalls);
        Assert.Equal(1, fixture.Verifier.Calls);
    }

    [Fact]
    public async Task DuplicateSuccessDoesNotChangePaidPaymentOrSave()
    {
        var fixture = CreateFixture(123.45m);
        var originalPaidAt = new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        fixture.Payment.Status = PaymentStatus.Paid;
        fixture.Payment.PaidAt = originalPaidAt;

        var response = await fixture.Service.HandlePaymobWebhookAsync(
            CreatePayload(fixture.Payment, 12345),
            "test-hmac");

        Assert.True(response.Success);
        Assert.Equal(originalPaidAt, fixture.Payment.PaidAt);
        Assert.Null(fixture.Payment.PaymobTransactionId);
        Assert.Equal(0, fixture.PaymentRepository.UpdateCalls);
        Assert.Equal(0, fixture.AppointmentRepository.GetByIdCalls);
        Assert.Equal(0, fixture.AppointmentRepository.UpdateCalls);
        Assert.Equal(0, fixture.UnitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task DelayedFailureDoesNotDowngradePaidPaymentOrSave()
    {
        var fixture = CreateFixture(123.45m);
        var originalPaidAt = new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        fixture.Payment.Status = PaymentStatus.Paid;
        fixture.Payment.PaidAt = originalPaidAt;
        fixture.Appointment.Status = AppointmentStatus.Confirmed;

        var response = await fixture.Service.HandlePaymobWebhookAsync(
            CreatePayload(fixture.Payment, 12345, success: false),
            "test-hmac");

        Assert.True(response.Success);
        Assert.Equal(PaymentStatus.Paid, fixture.Payment.Status);
        Assert.Equal(originalPaidAt, fixture.Payment.PaidAt);
        Assert.Null(fixture.Payment.FailureReason);
        Assert.Equal(0, fixture.PaymentRepository.UpdateCalls);
        Assert.Equal(0, fixture.AppointmentRepository.GetByIdCalls);
        Assert.Equal(0, fixture.AppointmentRepository.UpdateCalls);
        Assert.Equal(0, fixture.UnitOfWork.SaveChangesCalls);
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task FirstSuccessPreservesTerminalAppointmentStatus(
        AppointmentStatus appointmentStatus)
    {
        var fixture = CreateFixture(123.45m);
        fixture.Appointment.Status = appointmentStatus;

        await fixture.Service.HandlePaymobWebhookAsync(
            CreatePayload(fixture.Payment, 12345),
            "test-hmac");

        Assert.Equal(PaymentStatus.Paid, fixture.Payment.Status);
        Assert.Equal(appointmentStatus, fixture.Appointment.Status);
        Assert.Equal(1, fixture.PaymentRepository.UpdateCalls);
        Assert.Equal(1, fixture.AppointmentRepository.GetByIdCalls);
        Assert.Equal(0, fixture.AppointmentRepository.UpdateCalls);
        Assert.Equal(1, fixture.UnitOfWork.SaveChangesCalls);
    }

    [Theory]
    [InlineData(12344)]
    [InlineData(12346)]
    public async Task RejectsIncorrectAmountWithoutMutations(int amountCents)
    {
        var fixture = CreateFixture(123.45m);

        await AssertRejectedWithoutMutations(
            fixture,
            CreatePayload(fixture.Payment, amountCents));
    }

    [Fact]
    public async Task RejectsIncorrectCurrencyWithoutMutations()
    {
        var fixture = CreateFixture(123.45m);

        await AssertRejectedWithoutMutations(
            fixture,
            CreatePayload(fixture.Payment, 12345, currency: "USD"));
    }

    [Fact]
    public async Task RejectsIncorrectIntegrationIdWithoutMutations()
    {
        var fixture = CreateFixture(123.45m);

        await AssertRejectedWithoutMutations(
            fixture,
            CreatePayload(fixture.Payment, 12345, integrationId: 99));
    }

    [Fact]
    public async Task RejectsMissingAmountWithoutMutations()
    {
        var fixture = CreateFixture(123.45m);

        await AssertRejectedWithoutMutations(
            fixture,
            CreatePayload(fixture.Payment, amountCents: null));
    }

    [Fact]
    public async Task RejectsMissingCurrencyWithoutMutations()
    {
        var fixture = CreateFixture(123.45m);

        await AssertRejectedWithoutMutations(
            fixture,
            CreatePayload(fixture.Payment, 12345, currency: null));
    }

    [Fact]
    public async Task RejectsMissingIntegrationIdWithoutMutations()
    {
        var fixture = CreateFixture(123.45m);

        await AssertRejectedWithoutMutations(
            fixture,
            CreatePayload(fixture.Payment, 12345, integrationId: null));
    }

    [Theory]
    [InlineData(7654321L)]
    [InlineData(null)]
    public async Task WrongOrMissingOrderIdReturnsNotFoundWithoutMutations(
        long? orderId)
    {
        var fixture = CreateFixture(123.45m);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => fixture.Service.HandlePaymobWebhookAsync(
                CreatePayload(
                    fixture.Payment,
                    12345,
                    orderId: orderId,
                    omitOrderId: !orderId.HasValue),
                "test-hmac"));

        Assert.Equal("Payment transaction not found.", exception.Message);
        AssertRejectedStateAndNoWrites(fixture);
        Assert.Equal(0, fixture.AppointmentRepository.GetByIdCalls);
        Assert.Equal(0, fixture.AppointmentRepository.UpdateCalls);
        Assert.Equal(1, fixture.PaymentRepository.LookupCalls);
        Assert.Equal(1, fixture.Verifier.Calls);
    }

    [Theory]
    [MemberData(nameof(AmountRoundingCases))]
    public async Task MatchesAmountUsingInitiationRoundingRule(
        string amountText,
        int expectedCents)
    {
        var amount = decimal.Parse(
            amountText,
            System.Globalization.CultureInfo.InvariantCulture);
        var fixture = CreateFixture(amount);

        await fixture.Service.HandlePaymobWebhookAsync(
            CreatePayload(fixture.Payment, expectedCents),
            "test-hmac");

        Assert.Equal(PaymentStatus.Paid, fixture.Payment.Status);
        Assert.Equal(1, fixture.PaymentRepository.UpdateCalls);
        Assert.Equal(1, fixture.UnitOfWork.SaveChangesCalls);
    }

    public static IEnumerable<object[]> AmountRoundingCases => new[]
    {
        new object[] { "123.45", 12345 }, // Representative stored two-decimal amount.
        new object[] { "12.34", 1234 },
        new object[] { "12.344", 1234 },
        new object[] { "12.345", 1235 }, // Midpoint rounds away from zero.
        new object[] { "12.346", 1235 }
    };

    private static async Task AssertRejectedWithoutMutations(
        Fixture fixture,
        JsonElement payload)
    {
        await Assert.ThrowsAsync<BadRequestException>(
            () => fixture.Service.HandlePaymobWebhookAsync(payload, "test-hmac"));

        AssertRejectedStateAndNoWrites(fixture);
        Assert.Equal(0, fixture.AppointmentRepository.GetByIdCalls);
        Assert.Equal(0, fixture.AppointmentRepository.UpdateCalls);
        Assert.Equal(1, fixture.PaymentRepository.LookupCalls);
        Assert.Equal(1, fixture.Verifier.Calls);
    }

    private static void AssertRejectedStateAndNoWrites(Fixture fixture)
    {
        Assert.Equal(PaymentStatus.Pending, fixture.Payment.Status);
        Assert.Null(fixture.Payment.PaymobTransactionId);
        Assert.Null(fixture.Payment.PaidAt);
        Assert.Null(fixture.Payment.FailureReason);
        Assert.Equal(0, fixture.PaymentRepository.UpdateCalls);
        Assert.Equal(0, fixture.UnitOfWork.SaveChangesCalls);
    }

    private static Fixture CreateFixture(decimal amount)
    {
        var payment = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            AppointmentId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            Amount = amount,
            Currency = ConfiguredCurrency,
            PaymobOrderId = "217503754",
            Status = PaymentStatus.Pending
        };
        var appointment = new Appointment
        {
            Id = payment.AppointmentId,
            Status = AppointmentStatus.Pending
        };
        var paymentRepository = new FakeRepository<PaymentTransaction>(payment);
        var appointmentRepository = new FakeRepository<Appointment>(appointment);
        var unitOfWork = new FakeUnitOfWork(
            paymentRepository,
            appointmentRepository);
        var verifier = new AcceptingHmacVerifier();
        var service = new PaymentService(
            unitOfWork,
            new UnusedPaymobClient(),
            verifier,
            Options.Create(new PaymobOptions
            {
                IntegrationId = ConfiguredIntegrationId,
                Currency = ConfiguredCurrency
            }));

        return new Fixture(
            service,
            unitOfWork,
            payment,
            appointment,
            paymentRepository,
            appointmentRepository,
            verifier);
    }

    private static JsonElement CreatePayload(
        PaymentTransaction payment,
        int? amountCents,
        string? currency = ConfiguredCurrency,
        int? integrationId = ConfiguredIntegrationId,
        long? orderId = null,
        bool omitOrderId = false,
        bool success = true)
    {
        var callbackOrderId = omitOrderId
            ? (long?)null
            : orderId ?? long.Parse(
                payment.PaymobOrderId!,
                System.Globalization.CultureInfo.InvariantCulture);

        var callback = new
        {
            type = "TRANSACTION",
            obj = new
            {
                id = 987654321L,
                pending = false,
                amount_cents = amountCents,
                success,
                is_auth = false,
                is_capture = false,
                is_standalone_payment = true,
                is_voided = false,
                is_refunded = false,
                is_3d_secure = true,
                integration_id = integrationId,
                has_parent_transaction = false,
                order = new { id = callbackOrderId },
                created_at = "2024-06-13T11:33:44.592345",
                currency,
                error_occured = false,
                owner = 302852,
                source_data = new
                {
                    pan = "2346",
                    sub_type = "MasterCard",
                    type = "card"
                }
            }
        };

        var callbackNode = JsonNode.Parse(JsonSerializer.Serialize(callback))!;
        var callbackObject = callbackNode["obj"]!.AsObject();

        if (!amountCents.HasValue)
            callbackObject.Remove("amount_cents");

        if (currency is null)
            callbackObject.Remove("currency");

        if (!integrationId.HasValue)
            callbackObject.Remove("integration_id");

        if (omitOrderId)
            callbackObject["order"]!.AsObject().Remove("id");

        return JsonDocument.Parse(callbackNode.ToJsonString())
            .RootElement
            .Clone();
    }

    private sealed record Fixture(
        PaymentService Service,
        FakeUnitOfWork UnitOfWork,
        PaymentTransaction Payment,
        Appointment Appointment,
        FakeRepository<PaymentTransaction> PaymentRepository,
        FakeRepository<Appointment> AppointmentRepository,
        AcceptingHmacVerifier Verifier);

    private sealed class AcceptingHmacVerifier : IPaymobWebhookHmacVerifier
    {
        public int Calls { get; private set; }

        public bool IsValid(JsonElement payload, string? providedHmac)
        {
            Calls++;
            return true;
        }
    }

    private sealed class UnusedPaymobClient : IPaymobClient
    {
        public Task<string> GetAuthTokenAsync() => throw new NotSupportedException();

        public Task<string> CreateOrderAsync(
            string authToken,
            int amountCents,
            string merchantOrderId) => throw new NotSupportedException();

        public Task<string> CreatePaymentKeyAsync(
            string authToken,
            string paymobOrderId,
            int amountCents,
            string currency,
            int integrationId,
            string customerEmail,
            string customerPhone,
            string customerName) => throw new NotSupportedException();

        public string BuildIframeUrl(string paymentKey, int iframeId) =>
            throw new NotSupportedException();
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        private readonly FakeRepository<PaymentTransaction> _paymentRepository;
        private readonly FakeRepository<Appointment> _appointmentRepository;

        public FakeUnitOfWork(
            FakeRepository<PaymentTransaction> paymentRepository,
            FakeRepository<Appointment> appointmentRepository)
        {
            _paymentRepository = paymentRepository;
            _appointmentRepository = appointmentRepository;
        }

        public int SaveChangesCalls { get; private set; }

        public IGenericRepository<TEntity> Repository<TEntity>()
            where TEntity : BaseEntity
        {
            if (typeof(TEntity) == typeof(PaymentTransaction))
                return (IGenericRepository<TEntity>)(object)_paymentRepository;

            if (typeof(TEntity) == typeof(Appointment))
                return (IGenericRepository<TEntity>)(object)_appointmentRepository;

            throw new NotSupportedException(
                $"No fake repository registered for {typeof(TEntity).Name}.");
        }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveChangesCalls++;
            return Task.FromResult(1);
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeRepository<TEntity> : IGenericRepository<TEntity>
        where TEntity : BaseEntity
    {
        private readonly List<TEntity> _entities;

        public FakeRepository(params TEntity[] entities)
        {
            _entities = entities.ToList();
        }

        public int LookupCalls { get; private set; }
        public int GetByIdCalls { get; private set; }
        public int UpdateCalls { get; private set; }

        public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            _entities.Add(entity);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(
            IEnumerable<TEntity> entities,
            CancellationToken cancellationToken = default)
        {
            _entities.AddRange(entities);
            return Task.CompletedTask;
        }

        public void Update(TEntity entity)
        {
            UpdateCalls++;
        }

        public void Delete(TEntity entity) => throw new NotSupportedException();
        public void SoftDelete(TEntity entity) => throw new NotSupportedException();

        public Task<IReadOnlyList<TEntity>> GetAllAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TEntity>>(
                _entities.Where(entity => !entity.IsDeleted).ToList());

        public Task<IReadOnlyList<TEntity>> GetAllAsync(
            Expression<Func<TEntity, bool>>? condition,
            CancellationToken cancellationToken = default)
        {
            var query = _entities.Where(entity => !entity.IsDeleted).AsQueryable();
            if (condition is not null)
                query = query.Where(condition);

            return Task.FromResult<IReadOnlyList<TEntity>>(query.ToList());
        }

        public Task<TEntity?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            GetByIdCalls++;
            return Task.FromResult(_entities.FirstOrDefault(
                entity => entity.Id == id && !entity.IsDeleted));
        }

        public Task<TEntity?> FirstOrDefaultAsync(
            Expression<Func<TEntity, bool>> condition,
            CancellationToken cancellationToken = default)
        {
            LookupCalls++;
            return Task.FromResult(_entities
                .Where(entity => !entity.IsDeleted)
                .AsQueryable()
                .FirstOrDefault(condition));
        }

        public Task<TEntity?> FirstOrDefaultIncludingDeletedAsync(
            Expression<Func<TEntity, bool>> condition,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_entities.AsQueryable().FirstOrDefault(condition));

        public Task<bool> AnyAsync(
            Expression<Func<TEntity, bool>> condition,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_entities
                .Where(entity => !entity.IsDeleted)
                .AsQueryable()
                .Any(condition));

        public Task<TEntity?> FirstOrDefaultWithIncludesAsync(
            Expression<Func<TEntity, bool>> predicate,
            params Expression<Func<TEntity, object>>[] includes) =>
            Task.FromResult(_entities
                .Where(entity => !entity.IsDeleted)
                .AsQueryable()
                .FirstOrDefault(predicate));

        public Task<IReadOnlyList<TEntity>> GetAllWithIncludesAsync(
            Expression<Func<TEntity, bool>> predicate,
            params Expression<Func<TEntity, object>>[] includes) =>
            Task.FromResult<IReadOnlyList<TEntity>>(_entities
                .Where(entity => !entity.IsDeleted)
                .AsQueryable()
                .Where(predicate)
                .ToList());

        public Task<IReadOnlyList<TEntity>> GetAllWithSpecAsync(
            ISpecification<TEntity> specification,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TEntity?> GetEntityWithSpecAsync(
            ISpecification<TEntity> specification,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> CountAsync(
            ISpecification<TEntity> specification,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
