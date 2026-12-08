using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.DTOs;

// Auth
public record RegisterDto([Required] string Name, [Required, EmailAddress] string Email, [Required, MinLength(6)] string Password, string? Bio, string? Skills);
public record LoginDto([Required, EmailAddress] string Email, [Required] string Password);
public record AuthResponseDto(string Token, Guid UserId, string Name, string Email, string Role, decimal WalletBalance, decimal EscrowBalance);
public record UserDto(Guid Id, string Name, string Email, string Role, decimal WalletBalance, decimal EscrowBalance, string? Bio, string? Skills, double Rating);

// Problems
public record CreateProblemDto([Required] string Title, [Required] string Description, ProblemCategory Category, [Range(1, 10000000)] decimal BountyAmount, Currency Currency, DateTime Deadline, bool AutoFundEscrow = false, PaymentMethod PaymentMethod = PaymentMethod.VodafoneCash);
public record UpdateProblemDto(string? Title, string? Description, ProblemCategory? Category, DateTime? Deadline);
public record FundEscrowDto(PaymentMethod PaymentMethod);
public record ProblemDto(Guid Id, Guid CreatorId, string CreatorName, string Title, string Description, string Category, decimal BountyAmount, string Currency, DateTime Deadline, string Status, bool EscrowVerified, Guid? WinnerSubmissionId, int SubmissionsCount, DateTime CreatedAt);

// Submissions — IsPrivate is forced true server-side, never accepted from clients as false
public record CreateSubmissionDto([Required] string PitchText, string? RepoOrDemoUrl, string? AttachmentUrl);
public record SubmissionDto(Guid Id, Guid ProblemId, Guid SolverId, string SolverName, string PitchText, string? RepoOrDemoUrl, string? AttachmentUrl, string Status, bool IsPrivate, DateTime CreatedAt);

// Projects
public record CreateProjectDto([Required] string Title, [Required] string Description, ProblemCategory Category, [Required] string TechStack, [Required, Url] string DemoVideoUrl, string? LivePreviewUrl, string? SourceCodeArchiveUrl, bool DocumentationIncluded, [Range(1, 10000000)] decimal StandardPrice, [Range(1, 100000000)] decimal ExclusivePrice);
public record ProjectDto(Guid Id, Guid SellerId, string SellerName, string Title, string Description, string Category, string TechStack, string DemoVideoUrl, string? LivePreviewUrl, bool DocumentationIncluded, decimal StandardPrice, decimal ExclusivePrice, string Status, int SalesCount, DateTime CreatedAt);
public record QcReviewDto(bool Approve, string? Notes);

// Orders & Disputes
public record CreateOrderDto(Guid ProjectId, LicenseType LicenseType, PaymentMethod PaymentMethod = PaymentMethod.Card);
public record OrderDto(Guid Id, Guid BuyerId, Guid ProjectId, string ProjectTitle, string LicenseType, decimal AmountPaid, decimal PlatformFee, decimal SellerNet, string Status, DateTime CreatedAt);
public record CreateDisputeDto([Required] string Reason);
public record ResolveDisputeDto(bool RefundBuyer, string? AdminNotes);
public record DisputeDto(Guid Id, Guid OrderId, Guid OpenedById, string Reason, string? AdminNotes, string Status, DateTime CreatedAt);

// Wallet
public record MoneyDto([Range(1, 10000000)] decimal Amount, PaymentMethod PaymentMethod);
public record WalletDto(decimal WalletBalance, decimal EscrowBalance, List<TransactionDto> Transactions);
public record TransactionDto(Guid Id, string Type, decimal Amount, string PaymentMethod, string Status, string? Reference, DateTime CreatedAt);

// Admin
public record AnalyticsDto(decimal TotalGmv, decimal EscrowHeld, decimal TotalCommissions, int UsersCount, int ProblemsCount, int ProjectsCount, int OrdersCount, int OpenDisputes);
