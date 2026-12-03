using System.Security.Claims;
using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using TournamentApi.Data;
using TournamentApi.Models;
namespace TournamentApi.GraphQL;
public class Query
{
    public IQueryable<Tournament> GetTournaments([Service] TournamentDbContext db) =>
        db.Tournaments.Include(t => t.Participants);
    public Task<Tournament?> GetTournamentById(int id, [Service] TournamentDbContext db) =>
        db.Tournaments.Include(t => t.Participants).Include(t => t.Bracket).ThenInclude(b => b!.Matches).FirstOrDefaultAsync(t => t.Id == id);
    [Authorize]
    public async Task<List<Match>> GetMyMatches([Service] TournamentDbContext db, [Service] IHttpContextAccessor accessor)
    {
        var claim = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId)) throw new GraphQLException("Nie udało się odczytać zalogowanego użytkownika.");
        return await db.Matches.Include(m => m.Player1).Include(m => m.Player2).Include(m => m.Winner)
            .Where(m => m.Player1Id == userId || m.Player2Id == userId).OrderBy(m => m.Round).ToListAsync();
    }
    public Task<List<Match>> GetMatchesForTournament(int tournamentId, [Service] TournamentDbContext db) =>
        db.Matches.Include(m => m.Player1).Include(m => m.Player2).Include(m => m.Winner)
            .Where(m => m.Bracket.TournamentId == tournamentId).OrderBy(m => m.Round).ToListAsync();
}