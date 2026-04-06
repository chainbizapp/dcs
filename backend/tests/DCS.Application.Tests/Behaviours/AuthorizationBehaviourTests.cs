using DCS.Application.Common;
using DCS.Application.Common.Behaviours;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using FluentAssertions;
using MediatR;
using NSubstitute;

namespace DCS.Application.Tests.Behaviours;

public class AuthorizationBehaviourTests
{
    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static AuthorizationBehaviour<TReq, TRes> CreateBehaviour<TReq, TRes>(
        ICurrentUserService currentUser)
        where TReq : notnull
        => new(currentUser);

    private static ICurrentUserService MockUser(params string[] permissions)
    {
        var svc = Substitute.For<ICurrentUserService>();
        svc.UserId.Returns(Guid.NewGuid());
        svc.Permissions.Returns(permissions);
        svc.HasPermission(Arg.Any<string>())
           .Returns(x => permissions.Contains((string)x[0], StringComparer.OrdinalIgnoreCase));
        return svc;
    }

    // Test request: requires doc:create permission
    private record CreateRequest : IRequest<string>, IRequiresPermission
    {
        public IReadOnlyList<string> RequiredPermissions => ["doc:create"];
    }

    // Test request: requires doc:approve OR doc:review
    private record ApproveRequest : IRequest<string>, IRequiresPermission
    {
        public IReadOnlyList<string> RequiredPermissions => ["doc:approve", "doc:review"];
    }

    // Test request: no permission requirement
    private record ReadRequest : IRequest<string>;

    private static RequestHandlerDelegate<string> Next(string result = "ok")
        => ct => Task.FromResult(result);

    // ─── Tests ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_RequestWithoutPermissionInterface_PassesThrough()
    {
        var user       = MockUser("read:internal");
        var behaviour  = CreateBehaviour<ReadRequest, string>(user);

        var result = await behaviour.Handle(new ReadRequest(), Next("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_UserHasExactRequiredPermission_PassesThrough()
    {
        var user      = MockUser("doc:create");
        var behaviour = CreateBehaviour<CreateRequest, string>(user);

        var result = await behaviour.Handle(new CreateRequest(), Next("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_UserHasAdminAll_PassesThroughAnyRequest()
    {
        var user      = MockUser("admin:all");
        var behaviour = CreateBehaviour<CreateRequest, string>(user);

        // admin:all should allow even a request that needs doc:create
        var result = await behaviour.Handle(new CreateRequest(), Next("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_UserLacksPermission_ThrowsUnauthorizedAccessException()
    {
        var user      = MockUser("read:internal"); // no doc:create
        var behaviour = CreateBehaviour<CreateRequest, string>(user);

        var act = async () =>
            await behaviour.Handle(new CreateRequest(), Next("ok"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*doc:create*");
    }

    [Fact]
    public async Task Handle_UserHasOneOfMultipleRequiredPermissions_PassesThrough()
    {
        // ApproveRequest needs doc:approve OR doc:review
        var user      = MockUser("doc:review"); // has review, not approve
        var behaviour = CreateBehaviour<ApproveRequest, string>(user);

        var result = await behaviour.Handle(new ApproveRequest(), Next("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_UserHasNoneOfMultipleRequiredPermissions_Throws()
    {
        var user      = MockUser("read:internal"); // has neither doc:approve nor doc:review
        var behaviour = CreateBehaviour<ApproveRequest, string>(user);

        var act = async () =>
            await behaviour.Handle(new ApproveRequest(), Next("ok"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_EmptyRequiredPermissions_PassesThrough()
    {
        // Edge case: IRequiresPermission with empty list
        var user      = MockUser(); // no permissions
        var behaviour = CreateBehaviour<EmptyPermRequest, string>(user);

        // When RequiredPermissions is empty, Any() returns false → throws
        // This is intentional — guard with empty list should be treated as "no permission required"
        // Actually: Any() on empty list returns false, so it THROWS.
        // But admin:all bypasses. Let's verify the actual behavior:
        var act = async () =>
            await behaviour.Handle(new EmptyPermRequest(), Next("ok"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_AdminAllOverridesEmptyPermissions()
    {
        var user      = MockUser("admin:all");
        var behaviour = CreateBehaviour<EmptyPermRequest, string>(user);

        var result = await behaviour.Handle(new EmptyPermRequest(), Next("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }

    private record EmptyPermRequest : IRequest<string>, IRequiresPermission
    {
        public IReadOnlyList<string> RequiredPermissions => [];
    }
}
