using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using KeeperEarnedWageAccessEngine.Api.Models;
using KeeperEarnedWageAccessEngine.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Xunit;

namespace KeeperEarnedWageAccessEngine.Api.Tests;

/// <summary>
/// Integration tests for BalanceController using WebApplicationFactory.
/// </summary>
[Collection("Sequential")] // Run tests sequentially to avoid shared state issues
public class BalanceControllerTests : IClassFixture<WebApplicationFactory<KeeperEarnedWageAccessEngine.Api.Program>>, IDisposable
{
    private readonly WebApplicationFactory<KeeperEarnedWageAccessEngine.Api.Program> _factory;
    private readonly HttpClient _client;

    public BalanceControllerTests(WebApplicationFactory<KeeperEarnedWageAccessEngine.Api.Program> factory)
    {
        // Reset repository for each test
        InMemoryEwaRepository.ResetForTesting();

        _factory = factory;

        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client?.Dispose();
    }

    #region Get Balance Tests

    [Fact]
    public async Task GetBalance_ValidUser_Returns200WithBalance()
    {
        // Arrange
        int userId = 1;

        // Act
        var response = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.UserId.Should().Be(userId);
        balanceResponse.Balance.Should().Be(1000.00m);
    }

    [Fact]
    public async Task GetBalance_NonExistentUser_Returns404()
    {
        // Arrange
        int userId = 999;

        // Act
        var response = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetBalance_InvalidUserId_Negative_Returns400()
    {
        // Arrange
        int userId = -1;

        // Act
        var response = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetBalance_InvalidUserId_Zero_Returns400()
    {
        // Arrange
        int userId = 0;

        // Act
        var response = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetBalance_LargeUserId_Returns404()
    {
        // Arrange
        int userId = 999999;

        // Act
        var response = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetBalance_AfterUpdate_ReturnsUpdatedBalance()
    {
        // Arrange
        int userId = 1;
        decimal newBalance = 750.00m;

        // First update the balance
        var updateRequest = new UpdateBalanceRequestDto { Balance = newBalance };
        var updateResponse = await _client.PutAsJsonAsync($"/api/balance/{userId}", updateRequest);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act - Get the balance
        var getResponse = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await getResponse.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(newBalance);
    }

    [Fact]
    public async Task GetBalance_UserWithZeroBalance_Returns200()
    {
        // Arrange
        int userId = 1;
        
        // Update balance to zero
        var updateRequest = new UpdateBalanceRequestDto { Balance = 0 };
        var updateResponse = await _client.PutAsJsonAsync($"/api/balance/{userId}", updateRequest);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        var getResponse = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await getResponse.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(0);
    }

    #endregion

    #region Update Balance Tests - Valid Cases

    [Fact]
    public async Task UpdateBalance_SetToZero_Returns200()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = 0 };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(0);
    }

    [Fact]
    public async Task UpdateBalance_SmallAmount_Returns200()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = 0.01m };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(0.01m);
    }

    [Fact]
    public async Task UpdateBalance_NormalAmount_Returns200()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = 500.50m };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(500.50m);
    }

    [Fact]
    public async Task UpdateBalance_LargeAmount_Returns200()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = 999999.99m };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(999999.99m);
    }

    [Fact]
    public async Task UpdateBalance_DecimalPrecision_Returns200()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = 123.456789m };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await response.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse.Should().NotBeNull();
        balanceResponse!.Balance.Should().Be(123.456789m);
    }

    [Fact]
    public async Task UpdateBalance_MultipleUpdates_EachReturns200()
    {
        // Arrange
        int userId = 1;

        // Act - Multiple updates
        var update1 = await _client.PutAsJsonAsync($"/api/balance/{userId}", new UpdateBalanceRequestDto { Balance = 100 });
        var update2 = await _client.PutAsJsonAsync($"/api/balance/{userId}", new UpdateBalanceRequestDto { Balance = 200 });
        var update3 = await _client.PutAsJsonAsync($"/api/balance/{userId}", new UpdateBalanceRequestDto { Balance = 300 });

        // Assert
        update1.StatusCode.Should().Be(HttpStatusCode.OK);
        update2.StatusCode.Should().Be(HttpStatusCode.OK);
        update3.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify final balance
        var getResponse = await _client.GetAsync($"/api/balance/{userId}");
        var balanceResponse = await getResponse.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse!.Balance.Should().Be(300);
    }

    [Fact]
    public async Task UpdateBalance_VerySmallDecimal_Returns200()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = 0.00000001m };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region Update Balance Tests - Validation Errors

    [Fact]
    public async Task UpdateBalance_NegativeBalance_Returns400()
    {
        // Arrange
        int userId = 1;
        var request = new UpdateBalanceRequestDto { Balance = -100 };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_MissingBalanceField_Returns400()
    {
        // Arrange
        int userId = 1;
        var json = "{}";
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PutAsync($"/api/balance/{userId}", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_NullBalance_Returns400()
    {
        // Arrange
        int userId = 1;
        var json = "{\"balance\": null}";
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PutAsync($"/api/balance/{userId}", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_InvalidType_String_Returns400()
    {
        // Arrange
        int userId = 1;
        var json = "{\"balance\": \"invalid\"}";
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PutAsync($"/api/balance/{userId}", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_InvalidType_Array_Returns400()
    {
        // Arrange
        int userId = 1;
        var json = "{\"balance\": [100]}";
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PutAsync($"/api/balance/{userId}", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_MalformedJSON_Returns400()
    {
        // Arrange
        int userId = 1;
        var json = "{\"balance\": 100"; // Missing closing brace
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PutAsync($"/api/balance/{userId}", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_InvalidUserId_Negative_Returns400()
    {
        // Arrange
        int userId = -1;
        var request = new UpdateBalanceRequestDto { Balance = 100 };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_InvalidUserId_Zero_Returns400()
    {
        // Arrange
        int userId = 0;
        var request = new UpdateBalanceRequestDto { Balance = 100 };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateBalance_NonExistentUser_Returns404()
    {
        // Arrange
        int userId = 999;
        var request = new UpdateBalanceRequestDto { Balance = 250.00m };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/balance/{userId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task UpdateBalance_ThenGetBalance_ReflectsChange()
    {
        // Arrange
        int userId = 1;
        decimal newBalance = 750.00m;

        // Act - Update then Get
        var updateResponse = await _client.PutAsJsonAsync($"/api/balance/{userId}", new UpdateBalanceRequestDto { Balance = newBalance });
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var getResponse = await _client.GetAsync($"/api/balance/{userId}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var balanceResponse = await getResponse.Content.ReadFromJsonAsync<BalanceResponseDto>();
        balanceResponse!.Balance.Should().Be(newBalance);
    }

    #endregion
}
