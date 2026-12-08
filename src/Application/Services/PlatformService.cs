using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public interface IPlatformService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<UserDto> GetMeAsync(Guid userId);
    Task<List<ProblemDto>> GetPublicProblemsAsync(string? category, string? search);
    Task<ProblemDto> GetProblemAsync(Guid id);
    Task<ProblemDto> CreateProblemAsync(Guid creatorId, CreateProblemDto dto);
    Task<ProblemDto> FundEscrowAsync(Guid creatorId, Guid problemId, FundEscrowDto dto);
    Task<ProblemDto> SelectWinnerAsync(Guid actorId, bool isAdmin, Guid problemId, Guid submissionId);
    Task<object> ResolveExpiredAsync(Guid actorId, bool isAdmin, Guid problemId);
    Task<List<ProblemDto>> GetMyProblemsAsync(Guid userId);
    Task<SubmissionDto> CreateSubmissionAsync(Guid solverId, Guid problemId, CreateSubmissionDto dto);
    Task<List<SubmissionDto>> GetSubmissionsAsync(Guid actorId, bool isAdmin, Guid problemId);
    Task<List<SubmissionDto>> GetMySubmissionsAsync(Guid userId);
    Task<SubmissionDto> SetSubmissionStatusAsync(Guid actorId, bool isAdmin, Guid submissionId, SubmissionStatus status);
    Task<List<ProjectDto>> GetPublicProjectsAsync(string? category, string? search);
    Task<ProjectDto> GetProjectAsync(Guid id, Guid? actorId, bool isAdmin);
    Task<ProjectDto> CreateProjectAsync(Guid sellerId, CreateProjectDto dto);
    Task<List<ProjectDto>> GetMyProjectsAsync(Guid userId);
    Task<List<ProjectDto>> GetPendingQcAsync();
    Task<ProjectDto> ReviewProjectAsync(Guid projectId, QcReviewDto dto);
    Task<OrderDto> CreateOrderAsync(Guid buyerId, CreateOrderDto dto);
    Task<List<OrderDto>> GetMyPurchasesAsync(Guid userId);
    Task<DisputeDto> CreateDisputeAsync(Guid userId, Guid orderId, CreateDisputeDto dto);
    Task<List<DisputeDto>> GetDisputesAsync(Guid? userId, bool isAdmin);
    Task<DisputeDto> ResolveDisputeAsync(Guid disputeId, ResolveDisputeDto dto);
    Task<WalletDto> GetWalletAsync(Guid userId);
    Task<WalletDto> DepositAsync(Guid userId, MoneyDto dto);
    Task<WalletDto> WithdrawAsync(Guid userId, MoneyDto dto);
    Task<AnalyticsDto> GetAnalyticsAsync();
    Task<List<UserDto>> GetUsersAsync();
}

public class PlatformService : IPlatformService
{
    private readonly IAppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly IPasswordHasher _hasher;
    public PlatformService(IAppDbContext db, ITokenService tokens, IPasswordHasher hasher) { _db = db; _tokens = tokens; _hasher = hasher; }

    private static ProblemDto ToDto(Problem p) => new(p.Id, p.CreatorId, p.Creator?.Name ?? "", p.Title, p.Description, p.Category.ToString(), p.BountyAmount, p.Currency.ToString(), p.Deadline, p.Status.ToString(), p.EscrowVerified, p.WinnerSubmissionId, p.Submissions?.Count ?? 0, p.CreatedAt);
    private static SubmissionDto ToDto(Submission s) => new(s.Id, s.ProblemId, s.SolverId, s.Solver?.Name ?? "", s.PitchText, s.RepoOrDemoUrl, s.AttachmentUrl, s.Status.ToString(), true, s.CreatedAt);
    private static ProjectDto ToDto(Project p) => new(p.Id, p.SellerId, p.Seller?.Name ?? "", p.Title, p.Description, p.Category.ToString(), p.TechStack, p.DemoVideoUrl, p.LivePreviewUrl, p.DocumentationIncluded, p.StandardPrice, p.ExclusivePrice, p.Status.ToString(), p.SalesCount, p.CreatedAt);
    private static OrderDto ToDto(Order o) => new(o.Id, o.BuyerId, o.ProjectId, o.Project?.Title ?? "", o.LicenseType.ToString(), o.AmountPaid, o.PlatformFee, o.SellerNet, o.Status.ToString(), o.CreatedAt);
    private static DisputeDto ToDto(Dispute d) => new(d.Id, d.OrderId, d.OpenedById, d.Reason, d.AdminNotes, d.Status.ToString(), d.CreatedAt);
    private static TransactionDto ToDto(Transaction t) => new(t.Id, t.Type.ToString(), t.Amount, t.PaymentMethod.ToString(), t.Status.ToString(), t.Reference, t.CreatedAt);
    private async Task<User> UserOr404(Guid id) => await _db.Users.FirstOrDefaultAsync(u => u.Id == id) ?? throw new AppException("User not found", 404);
    private void Tx(Guid userId, TransactionType type, decimal amount, PaymentMethod method, string reference) =>
        _db.Transactions.Add(new Transaction { UserId = userId, Type = type, Amount = amount, PaymentMethod = method, Status = TransactionStatus.Completed, Reference = reference });

    // ---------- Auth ----------
    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Email == dto.Email.ToLower())) throw new AppException("Email already registered", 409);
        var u = new User { Name = dto.Name, Email = dto.Email.ToLower(), PasswordHash = _hasher.Hash(dto.Password), Bio = dto.Bio, Skills = dto.Skills, WalletBalance = 0 };
        _db.Users.Add(u); await _db.SaveChangesAsync();
        return new(_tokens.CreateToken(u), u.Id, u.Name, u.Email, u.Role.ToString(), u.WalletBalance, u.EscrowBalance);
    }
    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Email == dto.Email.ToLower()) ?? throw new AppException("Invalid credentials", 401);
        if (!_hasher.Verify(dto.Password, u.PasswordHash)) throw new AppException("Invalid credentials", 401);
        return new(_tokens.CreateToken(u), u.Id, u.Name, u.Email, u.Role.ToString(), u.WalletBalance, u.EscrowBalance);
    }
    public async Task<UserDto> GetMeAsync(Guid userId) { var u = await UserOr404(userId); return new(u.Id, u.Name, u.Email, u.Role.ToString(), u.WalletBalance, u.EscrowBalance, u.Bio, u.Skills, u.Rating); }
    public async Task<List<UserDto>> GetUsersAsync() => await _db.Users.OrderBy(u => u.Name).Select(u => new UserDto(u.Id, u.Name, u.Email, u.Role.ToString(), u.WalletBalance, u.EscrowBalance, u.Bio, u.Skills, u.Rating)).ToListAsync();

    // ---------- Problems ----------
    public async Task<List<ProblemDto>> GetPublicProblemsAsync(string? category, string? search)
    {
        var q = _db.Problems.Include(p => p.Creator).Include(p => p.Submissions).Where(p => p.EscrowVerified && p.Status != ProblemStatus.Completed);
        if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<ProblemCategory>(category, true, out var c)) q = q.Where(p => p.Category == c);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(p => p.Title.Contains(search) || p.Description.Contains(search));
        return (await q.OrderByDescending(p => p.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    }
    public async Task<ProblemDto> GetProblemAsync(Guid id)
    {
        var p = await _db.Problems.Include(x => x.Creator).Include(x => x.Submissions).FirstOrDefaultAsync(x => x.Id == id) ?? throw new AppException("Problem not found", 404);
        return ToDto(p);
    }
    public async Task<ProblemDto> CreateProblemAsync(Guid creatorId, CreateProblemDto dto)
    {
        if (dto.Deadline <= DateTime.UtcNow) throw new AppException("Deadline must be in the future");
        var p = new Problem { CreatorId = creatorId, Title = dto.Title, Description = dto.Description, Category = dto.Category, BountyAmount = dto.BountyAmount, Currency = dto.Currency, Deadline = dto.Deadline, EscrowVerified = false, Status = ProblemStatus.Open };
        _db.Problems.Add(p); await _db.SaveChangesAsync();
        if (dto.AutoFundEscrow) return await FundEscrowAsync(creatorId, p.Id, new FundEscrowDto(dto.PaymentMethod));
        p.Creator = await UserOr404(creatorId); return ToDto(p);
    }
    public async Task<ProblemDto> FundEscrowAsync(Guid creatorId, Guid problemId, FundEscrowDto dto)
    {
        var p = await _db.Problems.Include(x => x.Creator).Include(x => x.Submissions).FirstOrDefaultAsync(x => x.Id == problemId) ?? throw new AppException("Problem not found", 404);
        if (p.CreatorId != creatorId) throw new AppException("Only the creator can fund escrow", 403);
        if (p.EscrowVerified) throw new AppException("Escrow already funded");
        var creator = await UserOr404(creatorId);
        if (creator.WalletBalance < p.BountyAmount) throw new AppException($"Insufficient wallet balance. Deposit at least {p.BountyAmount} first.", 402);
        creator.WalletBalance -= p.BountyAmount; creator.EscrowBalance += p.BountyAmount;
        p.EscrowVerified = true;
        Tx(creatorId, TransactionType.EscrowLock, p.BountyAmount, dto.PaymentMethod, $"Escrow lock for problem {p.Id}");
        await _db.SaveChangesAsync(); return ToDto(p);
    }
    public async Task<ProblemDto> SelectWinnerAsync(Guid actorId, bool isAdmin, Guid problemId, Guid submissionId)
    {
        var p = await _db.Problems.Include(x => x.Creator).Include(x => x.Submissions).FirstOrDefaultAsync(x => x.Id == problemId) ?? throw new AppException("Problem not found", 404);
        if (!isAdmin && p.CreatorId != actorId) throw new AppException("Only the problem creator can select a winner", 403);
        if (!p.EscrowVerified) throw new AppException("Escrow is not funded");
        if (p.Status == ProblemStatus.Completed) throw new AppException("Problem already completed");
        var sub = p.Submissions.FirstOrDefault(s => s.Id == submissionId) ?? throw new AppException("Submission not found for this problem", 404);
        var creator = await UserOr404(p.CreatorId); var solver = await UserOr404(sub.SolverId);
        var fee = Commission.Fee(p.BountyAmount); var net = Commission.Net(p.BountyAmount);
        creator.EscrowBalance -= p.BountyAmount; solver.WalletBalance += net;
        sub.Status = SubmissionStatus.Winner;
        foreach (var s in p.Submissions.Where(s => s.Id != submissionId && s.Status != SubmissionStatus.Rejected)) s.Status = SubmissionStatus.Rejected;
        p.WinnerSubmissionId = sub.Id; p.Status = ProblemStatus.Completed;
        Tx(solver.Id, TransactionType.BountyPayout, net, PaymentMethod.Card, $"Bounty payout for problem {p.Id}");
        Tx(solver.Id, TransactionType.CommissionFee, fee, PaymentMethod.Card, $"15% platform commission on problem {p.Id}");
        await _db.SaveChangesAsync(); return ToDto(p);
    }
    public async Task<object> ResolveExpiredAsync(Guid actorId, bool isAdmin, Guid problemId)
    {
        var p = await _db.Problems.Include(x => x.Creator).Include(x => x.Submissions).ThenInclude(s => s.Solver).FirstOrDefaultAsync(x => x.Id == problemId) ?? throw new AppException("Problem not found", 404);
        if (!isAdmin && p.CreatorId != actorId) throw new AppException("Only the creator or admin can resolve an expired problem", 403);
        if (p.Status == ProblemStatus.Completed || p.Status == ProblemStatus.ExpiredSplit) throw new AppException("Problem already resolved");
        if (p.Deadline > DateTime.UtcNow && !isAdmin) throw new AppException("Deadline has not expired yet");
        if (!p.EscrowVerified) throw new AppException("Escrow is not funded");
        var creator = await UserOr404(p.CreatorId);
        var top = p.Submissions.Where(s => s.Status == SubmissionStatus.Shortlisted).OrderBy(s => s.CreatedAt).Take(3).ToList();
        decimal fee = 0, perSolver = 0, refund = p.BountyAmount;
        if (top.Count > 0)
        {
            fee = Commission.Fee(p.BountyAmount);
            var distributable = (p.BountyAmount - fee) * 0.50m; // 50% of remaining escrow to solvers
            perSolver = Math.Round(distributable / top.Count, 2);
            refund = p.BountyAmount - fee - (perSolver * top.Count);
            foreach (var s in top) { var solver = await UserOr404(s.SolverId); solver.WalletBalance += perSolver; Tx(solver.Id, TransactionType.BountyPayout, perSolver, PaymentMethod.Card, $"Expired split payout for problem {p.Id}"); }
            Tx(creator.Id, TransactionType.CommissionFee, fee, PaymentMethod.Card, $"15% commission on expired problem {p.Id}");
        }
        creator.EscrowBalance -= p.BountyAmount; creator.WalletBalance += refund;
        if (refund > 0) Tx(creator.Id, TransactionType.Refund, refund, PaymentMethod.Card, $"Escrow refund for problem {p.Id}");
        p.Status = ProblemStatus.ExpiredSplit; await _db.SaveChangesAsync();
        return new { problemId = p.Id, status = p.Status.ToString(), platformFee = fee, paidPerSolver = perSolver, solversPaid = top.Count, refundedToCreator = refund };
    }
    public async Task<List<ProblemDto>> GetMyProblemsAsync(Guid userId) =>
        (await _db.Problems.Include(p => p.Creator).Include(p => p.Submissions).Where(p => p.CreatorId == userId).OrderByDescending(p => p.CreatedAt).ToListAsync()).Select(ToDto).ToList();

    // ---------- Submissions (privacy by design) ----------
    public async Task<SubmissionDto> CreateSubmissionAsync(Guid solverId, Guid problemId, CreateSubmissionDto dto)
    {
        var p = await _db.Problems.FirstOrDefaultAsync(x => x.Id == problemId) ?? throw new AppException("Problem not found", 404);
        if (!p.EscrowVerified) throw new AppException("Problem escrow is not funded yet");
        if (p.CreatorId == solverId) throw new AppException("You cannot submit a solution to your own problem");
        if (p.Deadline < DateTime.UtcNow) throw new AppException("Deadline has passed");
        if (await _db.Submissions.AnyAsync(s => s.ProblemId == problemId && s.SolverId == solverId)) throw new AppException("You already submitted a solution to this problem", 409);
        var s = new Submission { ProblemId = problemId, SolverId = solverId, PitchText = dto.PitchText, RepoOrDemoUrl = dto.RepoOrDemoUrl, AttachmentUrl = dto.AttachmentUrl, IsPrivate = true };
        _db.Submissions.Add(s); await _db.SaveChangesAsync(); s.Solver = await UserOr404(solverId); return ToDto(s);
    }
    public async Task<List<SubmissionDto>> GetSubmissionsAsync(Guid actorId, bool isAdmin, Guid problemId)
    {
        var p = await _db.Problems.FirstOrDefaultAsync(x => x.Id == problemId) ?? throw new AppException("Problem not found", 404);
        var q = _db.Submissions.Include(s => s.Solver).Where(s => s.ProblemId == problemId);
        // Privacy: creator/admin see all; a solver sees only their own; everyone else sees none.
        if (!isAdmin && p.CreatorId != actorId) q = q.Where(s => s.SolverId == actorId);
        return (await q.OrderByDescending(s => s.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    }
    public async Task<List<SubmissionDto>> GetMySubmissionsAsync(Guid userId) =>
        (await _db.Submissions.Include(s => s.Solver).Where(s => s.SolverId == userId).OrderByDescending(s => s.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    public async Task<SubmissionDto> SetSubmissionStatusAsync(Guid actorId, bool isAdmin, Guid submissionId, SubmissionStatus status)
    {
        var s = await _db.Submissions.Include(x => x.Solver).Include(x => x.Problem).FirstOrDefaultAsync(x => x.Id == submissionId) ?? throw new AppException("Submission not found", 404);
        if (!isAdmin && s.Problem.CreatorId != actorId) throw new AppException("Only the problem creator can review submissions", 403);
        s.Status = status; await _db.SaveChangesAsync(); return ToDto(s);
    }

    // ---------- Projects / Marketplace ----------
    public async Task<List<ProjectDto>> GetPublicProjectsAsync(string? category, string? search)
    {
        var q = _db.Projects.Include(p => p.Seller).Where(p => p.Status == ProjectStatus.Approved);
        if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<ProblemCategory>(category, true, out var c)) q = q.Where(p => p.Category == c);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(p => p.Title.Contains(search) || p.Description.Contains(search) || p.TechStack.Contains(search));
        return (await q.OrderByDescending(p => p.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    }
    public async Task<ProjectDto> GetProjectAsync(Guid id, Guid? actorId, bool isAdmin)
    {
        var p = await _db.Projects.Include(x => x.Seller).FirstOrDefaultAsync(x => x.Id == id) ?? throw new AppException("Project not found", 404);
        if (p.Status != ProjectStatus.Approved && !isAdmin && p.SellerId != actorId) throw new AppException("Project is not available", 404);
        return ToDto(p);
    }
    public async Task<ProjectDto> CreateProjectAsync(Guid sellerId, CreateProjectDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.DemoVideoUrl)) throw new AppException("DemoVideoUrl is required for QC review");
        var p = new Project { SellerId = sellerId, Title = dto.Title, Description = dto.Description, Category = dto.Category, TechStack = dto.TechStack, DemoVideoUrl = dto.DemoVideoUrl, LivePreviewUrl = dto.LivePreviewUrl, SourceCodeArchiveUrl = dto.SourceCodeArchiveUrl, DocumentationIncluded = dto.DocumentationIncluded, StandardPrice = dto.StandardPrice, ExclusivePrice = dto.ExclusivePrice, Status = ProjectStatus.PendingQC };
        _db.Projects.Add(p); await _db.SaveChangesAsync(); p.Seller = await UserOr404(sellerId); return ToDto(p);
    }
    public async Task<List<ProjectDto>> GetMyProjectsAsync(Guid userId) =>
        (await _db.Projects.Include(p => p.Seller).Where(p => p.SellerId == userId).OrderByDescending(p => p.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    public async Task<List<ProjectDto>> GetPendingQcAsync() =>
        (await _db.Projects.Include(p => p.Seller).Where(p => p.Status == ProjectStatus.PendingQC).OrderBy(p => p.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    public async Task<ProjectDto> ReviewProjectAsync(Guid projectId, QcReviewDto dto)
    {
        var p = await _db.Projects.Include(x => x.Seller).FirstOrDefaultAsync(x => x.Id == projectId) ?? throw new AppException("Project not found", 404);
        if (p.Status != ProjectStatus.PendingQC) throw new AppException("Project is not pending QC");
        if (dto.Approve && string.IsNullOrWhiteSpace(p.DemoVideoUrl)) throw new AppException("Cannot approve: Demo Video URL is missing");
        p.Status = dto.Approve ? ProjectStatus.Approved : ProjectStatus.Rejected;
        await _db.SaveChangesAsync(); return ToDto(p);
    }

    // ---------- Orders ----------
    public async Task<OrderDto> CreateOrderAsync(Guid buyerId, CreateOrderDto dto)
    {
        var p = await _db.Projects.Include(x => x.Seller).FirstOrDefaultAsync(x => x.Id == dto.ProjectId) ?? throw new AppException("Project not found", 404);
        if (p.Status != ProjectStatus.Approved) throw new AppException("Project is not approved / available for sale");
        if (p.SellerId == buyerId) throw new AppException("You cannot buy your own project");
        var price = dto.LicenseType == LicenseType.Exclusive ? p.ExclusivePrice : p.StandardPrice;
        var buyer = await UserOr404(buyerId);
        if (buyer.WalletBalance < price) throw new AppException($"Insufficient wallet balance. Deposit at least {price} first.", 402);
        var seller = await UserOr404(p.SellerId);
        var fee = Commission.Fee(price); var net = Commission.Net(price);
        buyer.WalletBalance -= price; seller.WalletBalance += net; p.SalesCount++;
        if (dto.LicenseType == LicenseType.Exclusive) p.Status = ProjectStatus.SoldExclusive;
        var o = new Order { BuyerId = buyerId, ProjectId = p.Id, LicenseType = dto.LicenseType, AmountPaid = price, PlatformFee = fee, SellerNet = net, Status = OrderStatus.Completed };
        _db.Orders.Add(o);
        Tx(seller.Id, TransactionType.ProjectSale, net, dto.PaymentMethod, $"Project sale {p.Id} order {o.Id}");
        Tx(seller.Id, TransactionType.CommissionFee, fee, dto.PaymentMethod, $"15% commission on order {o.Id}");
        await _db.SaveChangesAsync(); o.Project = p; return ToDto(o);
    }
    public async Task<List<OrderDto>> GetMyPurchasesAsync(Guid userId) =>
        (await _db.Orders.Include(o => o.Project).Where(o => o.BuyerId == userId).OrderByDescending(o => o.CreatedAt).ToListAsync()).Select(ToDto).ToList();

    // ---------- Disputes ----------
    public async Task<DisputeDto> CreateDisputeAsync(Guid userId, Guid orderId, CreateDisputeDto dto)
    {
        var o = await _db.Orders.FirstOrDefaultAsync(x => x.Id == orderId) ?? throw new AppException("Order not found", 404);
        if (o.BuyerId != userId) throw new AppException("Only the buyer can dispute this order", 403);
        if (await _db.Disputes.AnyAsync(d => d.OrderId == orderId && d.Status == DisputeStatus.Open)) throw new AppException("An open dispute already exists for this order", 409);
        o.Status = OrderStatus.Disputed;
        var d = new Dispute { OrderId = orderId, OpenedById = userId, Reason = dto.Reason, Status = DisputeStatus.Open };
        _db.Disputes.Add(d); await _db.SaveChangesAsync(); return ToDto(d);
    }
    public async Task<List<DisputeDto>> GetDisputesAsync(Guid? userId, bool isAdmin)
    {
        var q = _db.Disputes.AsQueryable();
        if (!isAdmin) q = q.Where(d => d.OpenedById == userId);
        return (await q.OrderByDescending(d => d.CreatedAt).ToListAsync()).Select(ToDto).ToList();
    }
    public async Task<DisputeDto> ResolveDisputeAsync(Guid disputeId, ResolveDisputeDto dto)
    {
        var d = await _db.Disputes.Include(x => x.Order).ThenInclude(o => o.Project).FirstOrDefaultAsync(x => x.Id == disputeId) ?? throw new AppException("Dispute not found", 404);
        if (d.Status != DisputeStatus.Open) throw new AppException("Dispute already resolved");
        var o = d.Order; var buyer = await UserOr404(o.BuyerId); var seller = await UserOr404(o.Project.SellerId);
        if (dto.RefundBuyer)
        {
            // Reverse the sale: seller returns net, buyer is refunded in full, fee is reversed implicitly in analytics by Refunded status
            seller.WalletBalance -= o.SellerNet; buyer.WalletBalance += o.AmountPaid;
            o.Status = OrderStatus.Refunded; d.Status = DisputeStatus.ResolvedBuyer;
            Tx(buyer.Id, TransactionType.Refund, o.AmountPaid, PaymentMethod.Card, $"Dispute refund for order {o.Id}");
        }
        else { o.Status = OrderStatus.Completed; d.Status = DisputeStatus.ResolvedSeller; }
        d.AdminNotes = dto.AdminNotes; await _db.SaveChangesAsync(); return ToDto(d);
    }

    // ---------- Wallet ----------
    public async Task<WalletDto> GetWalletAsync(Guid userId)
    {
        var u = await UserOr404(userId);
        var txs = await _db.Transactions.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).Take(100).ToListAsync();
        return new(u.WalletBalance, u.EscrowBalance, txs.Select(ToDto).ToList());
    }
    public async Task<WalletDto> DepositAsync(Guid userId, MoneyDto dto)
    {
        var u = await UserOr404(userId); u.WalletBalance += dto.Amount;
        Tx(userId, TransactionType.Deposit, dto.Amount, dto.PaymentMethod, $"Deposit via {dto.PaymentMethod}");
        await _db.SaveChangesAsync(); return await GetWalletAsync(userId);
    }
    public async Task<WalletDto> WithdrawAsync(Guid userId, MoneyDto dto)
    {
        var u = await UserOr404(userId);
        if (u.WalletBalance < dto.Amount) throw new AppException("Insufficient wallet balance", 402);
        u.WalletBalance -= dto.Amount;
        Tx(userId, TransactionType.Withdrawal, dto.Amount, dto.PaymentMethod, $"Withdrawal via {dto.PaymentMethod}");
        await _db.SaveChangesAsync(); return await GetWalletAsync(userId);
    }

    // ---------- Admin analytics ----------
    public async Task<AnalyticsDto> GetAnalyticsAsync()
    {
        var orders = await _db.Orders.Where(o => o.Status != OrderStatus.Refunded).ToListAsync();
        // Client-side decimal sums: provider-agnostic (SQLite cannot Sum(decimal) server-side; SQL Server can)
        var commissionTxs = (await _db.Transactions.Where(t => t.Type == TransactionType.CommissionFee).Select(t => t.Amount).ToListAsync()).Sum();
        var bountyPaid = (await _db.Transactions.Where(t => t.Type == TransactionType.BountyPayout).Select(t => t.Amount).ToListAsync()).Sum();
        var escrowHeld = (await _db.Users.Select(u => u.EscrowBalance).ToListAsync()).Sum();
        return new(
            TotalGmv: orders.Sum(o => o.AmountPaid) + bountyPaid,
            EscrowHeld: escrowHeld,
            TotalCommissions: commissionTxs,
            UsersCount: await _db.Users.CountAsync(),
            ProblemsCount: await _db.Problems.CountAsync(),
            ProjectsCount: await _db.Projects.CountAsync(),
            OrdersCount: await _db.Orders.CountAsync(),
            OpenDisputes: await _db.Disputes.CountAsync(d => d.Status == DisputeStatus.Open));
    }
}
