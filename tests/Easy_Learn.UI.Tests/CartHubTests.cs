using Easy_Learn.UI.Hubs;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// The hub guard and <see cref="Easy_Learn.UI.Services.Auth.BearerTokenHandler"/>
/// must read the token from the same place (<see cref="ITokenStore"/>), so a
/// missing token can never pass the guard and then be sent without a header.
/// </summary>
public sealed class CartHubTests
{
    private const string SessionExpiredMessage = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید.";

    private sealed class FakeTokenStore : ITokenStore
    {
        private readonly string? _token;

        public FakeTokenStore(string? token) => _token = token;

        public string? Get() => _token;

        public string? GetRefreshToken() => null;

        public void Set(string token) { }

        public void SetRefreshToken(string token) { }

        public void Clear() { }
    }

    [Fact]
    public async Task AddToCart_WithoutSessionToken_ReturnsSessionExpiredAndDoesNotCallApi()
    {
        var client = new Mock<IClient>();

        var context = new Mock<HubCallerContext>();
        context.SetupGet(c => c.ConnectionId).Returns("connection-1");
        context.SetupGet(c => c.ConnectionAborted).Returns(CancellationToken.None);

        var proxy = new Mock<ISingleClientProxy>();
        proxy.Setup(p => p.SendCoreAsync(
                It.IsAny<string>(),
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var clients = new Mock<IHubCallerClients>();
        clients.Setup(c => c.Client("connection-1")).Returns(proxy.Object);

        var hub = new CartHub(client.Object, new FakeTokenStore(null))
        {
            Context = context.Object,
            Clients = clients.Object
        };

        await hub.AddToCart(1);

        client.Verify(
            c => c.OrderDetailPOSTAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        proxy.Verify(
            p => p.SendCoreAsync(
                "ResponseAddToCart",
                It.Is<object?[]>(args =>
                    args.Length == 2 && Equals(args[0], false) && Equals(args[1], SessionExpiredMessage)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
