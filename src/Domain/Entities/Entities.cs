using Domain.Enums;
namespace Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.User;
    public decimal WalletBalance { get; set; }
    public decimal EscrowBalance { get; set; }
    public string? Bio { get; set; }
    public string? Skills { get; set; }
    public double Rating { get; set; } = 5.0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Problem> Problems { get; set; } = new List<Problem>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}

public class Problem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CreatorId { get; set; }
    public User Creator { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public ProblemCategory Category { get; set; }
    public decimal BountyAmount { get; set; }
    public Currency Currency { get; set; } = Currency.EGP;
    public DateTime Deadline { get; set; }
    public ProblemStatus Status { get; set; } = ProblemStatus.Open;
    public bool EscrowVerified { get; set; }
    public Guid? WinnerSubmissionId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}

public class Submission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProblemId { get; set; }
    public Problem Problem { get; set; } = null!;
    public Guid SolverId { get; set; }
    public User Solver { get; set; } = null!;
    public string PitchText { get; set; } = "";
    public string? RepoOrDemoUrl { get; set; }
    public string? AttachmentUrl { get; set; }
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
    public bool IsPrivate { get; set; } = true; // Always true by design
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SellerId { get; set; }
    public User Seller { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public ProblemCategory Category { get; set; }
    public string TechStack { get; set; } = "";
    public string DemoVideoUrl { get; set; } = ""; // Required for QC
    public string? LivePreviewUrl { get; set; }
    public string? SourceCodeArchiveUrl { get; set; }
    public bool DocumentationIncluded { get; set; }
    public decimal StandardPrice { get; set; }
    public decimal ExclusivePrice { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.PendingQC;
    public int SalesCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BuyerId { get; set; }
    public User Buyer { get; set; } = null!;
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public LicenseType LicenseType { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal PlatformFee { get; set; } // 15%
    public decimal SellerNet { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Completed;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Dispute
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid OpenedById { get; set; }
    public string Reason { get; set; } = "";
    public string? AdminNotes { get; set; }
    public DisputeStatus Status { get; set; } = DisputeStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Transaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Completed;
    public string? Reference { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
