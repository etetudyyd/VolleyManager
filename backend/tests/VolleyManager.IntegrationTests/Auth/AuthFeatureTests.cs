using System.Net;
using System.Net.Http.Json;
using Auth.Application.Features.UseCases;
using Auth.Contracts.Requests;
using Auth.Contracts.Responses;
using Microsoft.EntityFrameworkCore;
using SharedKernel;
using VolleyManager.IntegrationTests.Infrastructure;

namespace VolleyManager.IntegrationTests.Auth;

public sealed class AuthFeatureTests : VolleyManagerBaseTests
{
    public AuthFeatureTests(VolleyManagerTestWebFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Register_WithValidRequest_CreatesUserAndReturnsToken()
    {
        RegisterUserRequest request = new(
            "olena.shevchenko@example.com",
            "SecurePass123",
            "Olena",
            "Shevchenko");

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Envelope<AuthResponse> envelope = await ReadEnvelope<AuthResponse>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(request.Email, envelope.Result.User.Email);
        Assert.Equal(request.FirstName, envelope.Result.User.FirstName);
        Assert.Equal(request.LastName, envelope.Result.User.LastName);

        int usersCount = await ExecuteInAuthDb(async dbContext =>
            await dbContext.Users.CountAsync());

        Assert.Equal(1, usersCount);

        bool playerProfileCreated = await ExecuteInPlayersDb(async dbContext =>
            await dbContext.Players.AnyAsync(player =>
                player.UserId == envelope.Result.User.Id &&
                player.FirstName == request.FirstName &&
                player.LastName == request.LastName));

        Assert.True(playerProfileCreated);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsConflict()
    {
        RegisterUserRequest request = new(
            "andriy.melnyk@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage firstResponse = await Client.PostAsJsonAsync("/api/auth/register", request);
        HttpResponseMessage secondResponse = await Client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        Envelope<AuthResponse> envelope = await ReadEnvelope<AuthResponse>(secondResponse);
        Assert.NotNull(envelope.Error);
        Assert.Equal("auth.email.conflict", envelope.Error.Messages[0].Code);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsUser()
    {
        RegisterUserRequest registerRequest = new(
            "login.valid@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        LoginRequest request = new(registerRequest.Email, registerRequest.Password);

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/auth/login", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Envelope<AuthResponse> envelope = await ReadEnvelope<AuthResponse>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(registerRequest.Email, envelope.Result.User.Email);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        RegisterUserRequest registerRequest = new(
            "login.invalid@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(registerRequest.Email, "WrongPassword123"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WithAuthCookie_ReturnsUser()
    {
        RegisterUserRequest registerRequest = new(
            "me.valid@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        HttpResponseMessage loginResponse = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(registerRequest.Email, registerRequest.Password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        HttpResponseMessage response = await Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Envelope<UserResponse> envelope = await ReadEnvelope<UserResponse>(response);
        Assert.NotNull(envelope.Result);
        Assert.Equal(registerRequest.Email, envelope.Result.Email);
        Assert.Equal(registerRequest.FirstName, envelope.Result.FirstName);
        Assert.Equal(registerRequest.LastName, envelope.Result.LastName);
    }

    [Fact]
    public async Task GetCurrentUser_WithoutToken_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCurrentUser_WithChangedName_ReturnsBadRequest()
    {
        RegisterUserRequest registerRequest = new(
            "name.immutable@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        HttpResponseMessage loginResponse = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(registerRequest.Email, registerRequest.Password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            "/api/auth/me",
            new UpdateCurrentUserRequest("Ivan", registerRequest.LastName));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithAuthCookie_ClearsSession()
    {
        RegisterUserRequest registerRequest = new(
            "logout.valid@example.com",
            "SecurePass123",
            "Andriy",
            "Melnyk");

        HttpResponseMessage registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        HttpResponseMessage loginResponse = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(registerRequest.Email, registerRequest.Password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        HttpResponseMessage logoutResponse = await Client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        HttpResponseMessage meResponse = await Client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
    }
}
