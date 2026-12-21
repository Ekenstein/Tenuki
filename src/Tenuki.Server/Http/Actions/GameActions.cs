using System.Collections.Immutable;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenuki.Commons;
using Tenuki.Server.Http.Bindings;
using Tenuki.Server.Http.Models;
using Tenuki.Services.Application.Game;

namespace Tenuki.Server.Http.Actions;

internal static class GameActions
{
    public static async Task<
        Results<
            Ok<PostGameCommandResponse>,
            NotFound<GameId>,
            Conflict<GameCommandConflictResponse>,
            BadRequest<ImmutableList<Error>>,
            UnauthorizedHttpResult,
            StatusCodeHttpResult
        >
    > PostGameCommandAsync(
        GameService service,
        GameId gameId,
        PostGameCommandRequest request,
        OwnershipCredentials? credentials,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (credentials == null)
        {
            return TypedResults.Unauthorized();
        }

        var result = await service.ApplyGameCommandAsync(
            gameId,
            request.ExpectedRevision,
            request.Command,
            credentials.Token,
            cancellationToken
        );

        return result switch
        {
            GameCommandResponse.RevisionMismatch =>
                TypedResults.Conflict<GameCommandConflictResponse>(
                    new GameCommandConflictResponse.RevisionMismatch()
                ),
            GameCommandResponse.NotFound notFound => TypedResults.NotFound(notFound.GameId),
            GameCommandResponse.Rejected rejected => TypedResults.BadRequest(rejected.Errors),
            GameCommandResponse.Applied applied => TypedResults.Ok(
                new PostGameCommandResponse(applied.Revision)
            ),
            GameCommandResponse.TimeExpired timeExpired =>
                TypedResults.Conflict<GameCommandConflictResponse>(
                    new GameCommandConflictResponse.TimeExpired(timeExpired.Revision)
                ),
            GameCommandResponse.Forbidden => TypedResults.StatusCode(
                StatusCodes.Status403Forbidden
            ),
        };
    }

    public static async Task<Results<Ok<GameState>, NotFound<GameId>>> GetGameAsync(
        GameService service,
        GameId gameId,
        CancellationToken cancellationToken
    )
    {
        var game = await service.GetGameAsync(gameId, cancellationToken);
        return game != null ? TypedResults.Ok(game) : TypedResults.NotFound(gameId);
    }

    public static async Task<Ok<GetGamesResponse>> GetLiveGamesAsync(
        GameService service,
        CancellationToken cancellationToken
    )
    {
        var games = await service
            .GetLiveGamesAsync(cancellationToken)
            .ToArrayAsync(cancellationToken);
        return TypedResults.Ok(new GetGamesResponse([.. games]));
    }
}
