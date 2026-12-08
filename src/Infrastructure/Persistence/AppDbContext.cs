using Application.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<User> Users => Set<User>();
    public DbSet<Problem> Problems => Set<Problem>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e => { e.HasIndex(x => x.Email).IsUnique(); e.Property(x => x.WalletBalance).HasPrecision(18, 2); e.Property(x => x.EscrowBalance).HasPrecision(18, 2); });
        b.Entity<Problem>(e => { e.Property(x => x.BountyAmount).HasPrecision(18, 2); e.HasOne(x => x.Creator).WithMany(u => u.Problems).HasForeignKey(x => x.CreatorId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<Submission>(e => { e.HasOne(x => x.Problem).WithMany(p => p.Submissions).HasForeignKey(x => x.ProblemId).OnDelete(DeleteBehavior.Cascade); e.HasOne(x => x.Solver).WithMany(u => u.Submissions).HasForeignKey(x => x.SolverId).OnDelete(DeleteBehavior.Restrict); e.HasIndex(x => new { x.ProblemId, x.SolverId }).IsUnique(); });
        b.Entity<Project>(e => { e.Property(x => x.StandardPrice).HasPrecision(18, 2); e.Property(x => x.ExclusivePrice).HasPrecision(18, 2); e.HasOne(x => x.Seller).WithMany(u => u.Projects).HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<Order>(e => { e.Property(x => x.AmountPaid).HasPrecision(18, 2); e.Property(x => x.PlatformFee).HasPrecision(18, 2); e.Property(x => x.SellerNet).HasPrecision(18, 2); e.HasOne(x => x.Project).WithMany(p => p.Orders).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict); e.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<Dispute>(e => { e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade); });
        b.Entity<Transaction>(e => { e.Property(x => x.Amount).HasPrecision(18, 2); e.HasOne(x => x.User).WithMany(u => u.Transactions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade); });
    }
}
