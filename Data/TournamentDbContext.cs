using Microsoft.EntityFrameworkCore;
using TournamentApi.Models;
namespace TournamentApi.Data;
public class TournamentDbContext(DbContextOptions<TournamentDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Bracket> Brackets => Set<Bracket>();
    public DbSet<Match> Matches => Set<Match>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Tournament>().HasMany(t => t.Participants).WithMany(u => u.Tournaments);
        modelBuilder.Entity<Tournament>().HasOne(t => t.Bracket).WithOne(b => b.Tournament).HasForeignKey<Bracket>(b => b.TournamentId);
        modelBuilder.Entity<Match>().HasOne(m => m.Player1).WithMany().HasForeignKey(m => m.Player1Id).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Match>().HasOne(m => m.Player2).WithMany().HasForeignKey(m => m.Player2Id).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Match>().HasOne(m => m.Winner).WithMany().HasForeignKey(m => m.WinnerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Match>().HasOne(m => m.NextMatch).WithMany().HasForeignKey(m => m.NextMatchId).OnDelete(DeleteBehavior.Restrict);
    }
}