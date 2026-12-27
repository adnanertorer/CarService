using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Features.Users.Commands.Create;
using Adoroid.CarService.Application.Features.Users.Commands.ResendVerificationCode;
using Adoroid.CarService.Application.Features.Users.Commands.Update;
using Adoroid.CarService.Application.Features.Users.Dtos;
using Adoroid.CarService.Application.Features.Users.Queries.GetRefreshToken;
using Adoroid.CarService.Application.Features.Users.Queries.Login;
using Adoroid.CarService.Application.Features.Users.Queries.Logout;
using Adoroid.CarService.Application.Features.Users.Queries.ResetPassword;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Extensions;

namespace Adoroid.CarService.API.Endpoints;

public static class UserEndpointsMap
{
    private const string apiPath = "/api/user";
    public static IEndpointRouteBuilder UserEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapPoseidonCommand<UserLoginQuery, AccesTokenDto>(apiPath+"/login").WithTenantHeader()
            .RequireRateLimiting(RateLimitPolicies.Login);
        builder.MapPoseidonCommand<CreateAccessTokenByRefreshTokenQuery, AccesTokenDto>(apiPath+"/refresh").WithTenantHeader()
            .RequireRateLimiting(RateLimitPolicies.TokenRefresh);
        builder.MapPoseidonCommand<CreateUserCommand, UserDto>(apiPath).WithTenantHeader()
            .RequireRateLimiting(RateLimitPolicies.Registration);

        builder.MapPost(apiPath + "/create-company-user", async (CreateCompanyUserRequest request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new CreateCompanyUserCommand(request.User, request.Company), cancellationToken);
            return result.ToResult();

        }).WithNewTenant().RequireRateLimiting(RateLimitPolicies.Registration);

        builder.MapGet(apiPath + "/logout", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new UserLogoutQuery(), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization();

        builder.MapPost(apiPath + "/approve-otpcode", async(ApproveOtpCodeCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(request, cancellationToken);
            return result.ToResult();
        }).WithTenantHeader().RequireRateLimiting(RateLimitPolicies.OtpVerification);

        builder.MapPost(apiPath + "/resend-verification-code", async (ResendVerificationCodeCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(request, cancellationToken);
            return result.ToResult();
        }).WithTenantHeader().RequireRateLimiting(RateLimitPolicies.EmailSending);

        builder.MapPost(apiPath + "/reset-password-request", async (ResetPasswordRequestQuery request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(request, cancellationToken);
            return result.ToResult();
        }).WithTenantHeader().RequireRateLimiting(RateLimitPolicies.EmailSending);

        builder.MapPost(apiPath + "/approve-reset-password", async (ApproveResetPasswordCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(request, cancellationToken);
            return result.ToResult();
        }).WithTenantHeader().RequireRateLimiting(RateLimitPolicies.OtpVerification);

        builder.MapPost(apiPath + "/change-password", async (ChangePasswordCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(request, cancellationToken);
            return result.ToResult();
        }).RequireAuthorization().RequireRateLimiting(RateLimitPolicies.Login);

        return builder;
    }
}
