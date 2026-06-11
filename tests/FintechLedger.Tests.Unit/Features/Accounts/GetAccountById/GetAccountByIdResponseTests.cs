using FintechLedger.Api.Features.Accounts.GetAccountById;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FluentAssertions;

namespace FintechLedger.Tests.Unit.Features.Accounts.GetAccountById;

public sealed class GetAccountByIdResponseTests
{
    [Fact]
    public void FromAccount_MapsAllResponseFields()
    {
        DateTime createdAt = DateTime.UtcNow.AddMinutes(-5);
        DateTime updatedAt = DateTime.UtcNow;
        Account account = new()
        {
            Id = Guid.NewGuid(),
            ExternalId = "customer:123",
            Name = "Customer Wallet",
            Type = AccountType.Liability,
            Currency = "BRL",
            Status = AccountStatus.Active,
            Metadata = new Dictionary<string, object>
            {
                ["customerTier"] = "premium"
            },
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };

        GetAccountByIdResponse response = GetAccountByIdResponse.FromAccount(account);

        response.Id.Should().Be(account.Id);
        response.Name.Should().Be(account.Name);
        response.Type.Should().Be(account.Type);
        response.Currency.Should().Be(account.Currency);
        response.Status.Should().Be(account.Status);
        response.Metadata.Should().BeSameAs(account.Metadata);
        response.CreatedAt.Should().Be(createdAt);
        response.UpdatedAt.Should().Be(updatedAt);
    }
}
