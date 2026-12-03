using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using TournamentApi.Data;
using TournamentApi.Models;
namespace TournamentApi.GraphQL;
public class Mutation
{
    public async Task<Tournament> CreateTournament(string name, DateTime startDate, [Service] TournamentDbContext db)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new GraphQLException("Nazwa turnieju jest wymagana.");
        var t = new Tournament { Name = name.Trim(), StartDate = startDate, Status = "Planned" };
        db.Tournaments.Add(t); await db.SaveChangesAsync(); return t;
    }
    public async Task<Tournament> AddParticipant(int tournamentId, int userId, [Service] TournamentDbContext db)
    {
        var t = await db.Tournaments.Include(x => x.Participants).FirstOrDefaultAsync(x => x.Id == tournamentId) ?? throw new GraphQLException("Nie znaleziono turnieju.");
        var u = await db.Users.FindAsync(userId) ?? throw new GraphQLException("Nie znaleziono użytkownika.");
        if (t.Status != "Planned") throw new GraphQLException("Turniej już trwa.");
        if (t.Participants.All(x => x.Id != userId)) t.Participants.Add(u);
        await db.SaveChangesAsync(); return t;
    }
    public async Task<Tournament> StartTournament(int tournamentId, [Service] TournamentDbContext db)
    {
        var t = await db.Tournaments.Include(x => x.Participants).Include(x => x.Bracket).FirstOrDefaultAsync(x => x.Id == tournamentId)
            ?? throw new GraphQLException("Nie znaleziono turnieju.");
        if (t.Status != "Planned" || t.Bracket != null) throw new GraphQLException("Turniej został już rozpoczęty.");
        var count = t.Participants.Count;
        if (count < 2 || (count & (count - 1)) != 0) throw new GraphQLException("Liczba uczestników musi wynosić 2, 4, 8, 16 itd.");
        var bracket = new Bracket { TournamentId = t.Id };
        db.Brackets.Add(bracket); await db.SaveChangesAsync();
        var players = t.Participants.OrderBy(x => x.Id).ToList();
        var totalRounds = (int)Math.Log2(count);
        var rounds = new List<List<Match>>();
        for (var r = 1; r <= totalRounds; r++)
        {
            var round = new List<Match>();
            var matchCount = count / (int)Math.Pow(2, r);
            for (var i = 0; i < matchCount; i++)
            {
                var m = new Match { BracketId = bracket.Id, Round = r };
                if (r == 1) { m.Player1Id = players[i * 2].Id; m.Player2Id = players[i * 2 + 1].Id; }
                db.Matches.Add(m); round.Add(m);
            }
            rounds.Add(round);
        }
        await db.SaveChangesAsync();
        for (var r = 0; r < rounds.Count - 1; r++)
            for (var i = 0; i < rounds[r].Count; i++)
            { rounds[r][i].NextMatchId = rounds[r + 1][i / 2].Id; rounds[r][i].NextSlot = i % 2 + 1; }
        t.Status = "InProgress"; await db.SaveChangesAsync(); return t;
    }
    public async Task<List<Match>> GenerateBracket(int tournamentId, [Service] TournamentDbContext db)
    {
        var t = await db.Tournaments.Include(x => x.Bracket).FirstOrDefaultAsync(x => x.Id == tournamentId) ?? throw new GraphQLException("Nie znaleziono turnieju.");
        if (t.Bracket == null) throw new GraphQLException("Najpierw uruchom turniej przez startTournament.");
        return await db.Matches.Include(m => m.Player1).Include(m => m.Player2).Include(m => m.Winner)
            .Where(m => m.BracketId == t.Bracket.Id).OrderBy(m => m.Round).ThenBy(m => m.Id).ToListAsync();
    }
    public async Task<List<Match>> GetMatchesForRound(int tournamentId, int round, [Service] TournamentDbContext db)
    {
        var t = await db.Tournaments.Include(x => x.Bracket).FirstOrDefaultAsync(x => x.Id == tournamentId) ?? throw new GraphQLException("Nie znaleziono turnieju.");
        if (t.Bracket == null) throw new GraphQLException("Turniej nie ma drabinki.");
        return await db.Matches.Include(m => m.Player1).Include(m => m.Player2).Include(m => m.Winner)
            .Where(m => m.BracketId == t.Bracket.Id && m.Round == round).OrderBy(m => m.Id).ToListAsync();
    }
    public async Task<Match> PlayMatch(int matchId, int winnerId, [Service] TournamentDbContext db)
    {
        var m = await db.Matches.Include(x => x.NextMatch).FirstOrDefaultAsync(x => x.Id == matchId) ?? throw new GraphQLException("Nie znaleziono meczu.");
        if (m.WinnerId != null) throw new GraphQLException("Mecz został już rozegrany.");
        if (winnerId != m.Player1Id && winnerId != m.Player2Id) throw new GraphQLException("Zwycięzca musi być jednym z graczy.");
        m.WinnerId = winnerId;
        if (m.NextMatch != null)
        {
            if (m.NextSlot == 1) m.NextMatch.Player1Id = winnerId; else m.NextMatch.Player2Id = winnerId;
        }
        else
        {
            var tournament = await db.Tournaments.Include(x => x.Bracket).FirstAsync(x => x.Bracket!.Id == m.BracketId);
            tournament.Status = "Finished";
        }
        await db.SaveChangesAsync();
        return await db.Matches.Include(x => x.Player1).Include(x => x.Player2).Include(x => x.Winner).FirstAsync(x => x.Id == matchId);
    }
    public async Task<Tournament> FinishTournament(int tournamentId, [Service] TournamentDbContext db)
    {
        var t = await db.Tournaments.Include(x => x.Bracket).FirstOrDefaultAsync(x => x.Id == tournamentId) ?? throw new GraphQLException("Nie znaleziono turnieju.");
        if (t.Bracket == null) throw new GraphQLException("Turniej nie został rozpoczęty.");
        var final = await db.Matches.FirstOrDefaultAsync(m => m.BracketId == t.Bracket.Id && m.NextMatchId == null);
        if (final?.WinnerId == null) throw new GraphQLException("Najpierw rozegraj finał.");
        t.Status = "Finished"; await db.SaveChangesAsync(); return t;
    }
}