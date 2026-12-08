using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Common;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Problem> Problems { get; }
    DbSet<Submission> Submissions { get; }
    DbSet<Project> Projects { get; }
    DbSet<Order> Orders { get; }
    DbSet<Dispute> Disputes { get; }
    DbSet<Transaction> Transactions { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ITokenService { string CreateToken(User user); }
public interface IPasswordHasher { string Hash(string password); bool Verify(string password, string hash); }

public static class Commission
{
    public const decimal Rate = 0.15m;
    public static decimal Fee(decimal amount) => Math.Round(amount * Rate, 2);
    public static decimal Net(decimal amount) => amount - Fee(amount);
}

public class AppException : Exception
{
    public int Status { get; }
    public AppException(string message, int status = 400) : base(message) { Status = status; }
}
