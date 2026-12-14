using Tenuki.Server.Http.Actions;

namespace Tenuki.Server.Http.Routes;

internal static class GameRoutes
{
    public static void Register(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("games");
        group.MapGet("{gameId}", GameActions.GetGameAsync).WithName(Endpoints.GetGame);
        group.MapPost("{gameId}/command", GameActions.PostGameCommandAsync);
        group.MapGet("live", GameActions.GetLiveGamesAsync);
    }
}
