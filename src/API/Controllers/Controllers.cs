using Application.DTOs;
using Application.Services;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IPlatformService _s; public AuthController(IPlatformService s) => _s = s;
    [HttpPost("register")] public async Task<IActionResult> Register(RegisterDto dto) => Ok(await _s.RegisterAsync(dto));
    [HttpPost("login")] public async Task<IActionResult> Login(LoginDto dto) => Ok(await _s.LoginAsync(dto));
    [Authorize, HttpGet("me")] public async Task<IActionResult> Me() => Ok(await _s.GetMeAsync(UserId));
    [HttpGet("demo-accounts")] public IActionResult DemoAccounts() => Ok(new[]
    {
        new { role = "Admin", email = "admin@bountyhub.local", password = "Admin@123" },
        new { role = "Company Client", email = "company@bountyhub.local", password = "User@123" },
        new { role = "Company Client 2", email = "hospital@bountyhub.local", password = "User@123" },
        new { role = "Student/Developer", email = "ahmed@bountyhub.local", password = "User@123" },
        new { role = "Student/Developer AI", email = "sara@bountyhub.local", password = "User@123" },
    });
}

[Route("api/problems")]
public class ProblemsController : ApiControllerBase
{
    private readonly IPlatformService _s; public ProblemsController(IPlatformService s) => _s = s;
    [HttpGet] public async Task<IActionResult> List([FromQuery] string? category, [FromQuery] string? search) => Ok(await _s.GetPublicProblemsAsync(category, search));
    [HttpGet("{id:guid}")] public async Task<IActionResult> Get(Guid id) => Ok(await _s.GetProblemAsync(id));
    [Authorize, HttpPost] public async Task<IActionResult> Create(CreateProblemDto dto) => Ok(await _s.CreateProblemAsync(UserId, dto));
    [Authorize, HttpPost("{id:guid}/fund-escrow")] public async Task<IActionResult> Fund(Guid id, FundEscrowDto dto) => Ok(await _s.FundEscrowAsync(UserId, id, dto));
    [Authorize, HttpPost("{id:guid}/select-winner/{submissionId:guid}")] public async Task<IActionResult> Winner(Guid id, Guid submissionId) => Ok(await _s.SelectWinnerAsync(UserId, IsAdmin, id, submissionId));
    [Authorize, HttpPost("{id:guid}/resolve-expired")] public async Task<IActionResult> ResolveExpired(Guid id) => Ok(await _s.ResolveExpiredAsync(UserId, IsAdmin, id));
    [Authorize, HttpGet("my")] public async Task<IActionResult> My() => Ok(await _s.GetMyProblemsAsync(UserId));
    // Submissions nested under problems
    [Authorize, HttpPost("{id:guid}/submissions")] public async Task<IActionResult> Submit(Guid id, CreateSubmissionDto dto) => Ok(await _s.CreateSubmissionAsync(UserId, id, dto));
    [Authorize, HttpGet("{id:guid}/submissions")] public async Task<IActionResult> Submissions(Guid id) => Ok(await _s.GetSubmissionsAsync(UserId, IsAdmin, id));
}

[Route("api/submissions")]
public class SubmissionsController : ApiControllerBase
{
    private readonly IPlatformService _s; public SubmissionsController(IPlatformService s) => _s = s;
    [Authorize, HttpGet("my")] public async Task<IActionResult> My() => Ok(await _s.GetMySubmissionsAsync(UserId));
    [Authorize, HttpPatch("{id:guid}/shortlist")] public async Task<IActionResult> Shortlist(Guid id) => Ok(await _s.SetSubmissionStatusAsync(UserId, IsAdmin, id, SubmissionStatus.Shortlisted));
    [Authorize, HttpPatch("{id:guid}/reject")] public async Task<IActionResult> Reject(Guid id) => Ok(await _s.SetSubmissionStatusAsync(UserId, IsAdmin, id, SubmissionStatus.Rejected));
}

[Route("api/projects")]
public class ProjectsController : ApiControllerBase
{
    private readonly IPlatformService _s; public ProjectsController(IPlatformService s) => _s = s;
    [HttpGet] public async Task<IActionResult> List([FromQuery] string? category, [FromQuery] string? search) => Ok(await _s.GetPublicProjectsAsync(category, search));
    [HttpGet("{id:guid}")] public async Task<IActionResult> Get(Guid id) => Ok(await _s.GetProjectAsync(id, OptionalUserId, IsAdmin));
    [Authorize, HttpPost] public async Task<IActionResult> Create(CreateProjectDto dto) => Ok(await _s.CreateProjectAsync(UserId, dto));
    [Authorize, HttpGet("my")] public async Task<IActionResult> My() => Ok(await _s.GetMyProjectsAsync(UserId));
}

[Route("api/orders")]
public class OrdersController : ApiControllerBase
{
    private readonly IPlatformService _s; public OrdersController(IPlatformService s) => _s = s;
    [Authorize, HttpPost] public async Task<IActionResult> Create(CreateOrderDto dto) => Ok(await _s.CreateOrderAsync(UserId, dto));
    [Authorize, HttpGet("my")] public async Task<IActionResult> My() => Ok(await _s.GetMyPurchasesAsync(UserId));
    [Authorize, HttpPost("{id:guid}/disputes")] public async Task<IActionResult> Dispute(Guid id, CreateDisputeDto dto) => Ok(await _s.CreateDisputeAsync(UserId, id, dto));
    [Authorize, HttpGet("disputes/my")] public async Task<IActionResult> MyDisputes() => Ok(await _s.GetDisputesAsync(UserId, false));
}

[Route("api/wallet")]
public class WalletController : ApiControllerBase
{
    private readonly IPlatformService _s; public WalletController(IPlatformService s) => _s = s;
    [Authorize, HttpGet] public async Task<IActionResult> Get() => Ok(await _s.GetWalletAsync(UserId));
    [Authorize, HttpPost("deposit")] public async Task<IActionResult> Deposit(MoneyDto dto) => Ok(await _s.DepositAsync(UserId, dto));
    [Authorize, HttpPost("withdraw")] public async Task<IActionResult> Withdraw(MoneyDto dto) => Ok(await _s.WithdrawAsync(UserId, dto));
}

[Authorize(Roles = "Admin"), Route("api/admin")]
public class AdminController : ApiControllerBase
{
    private readonly IPlatformService _s; public AdminController(IPlatformService s) => _s = s;
    [HttpGet("projects/pending")] public async Task<IActionResult> Pending() => Ok(await _s.GetPendingQcAsync());
    [HttpPatch("projects/{id:guid}/approve")] public async Task<IActionResult> Approve(Guid id) => Ok(await _s.ReviewProjectAsync(id, new QcReviewDto(true, null)));
    [HttpPatch("projects/{id:guid}/reject")] public async Task<IActionResult> Reject(Guid id, QcReviewDto dto) => Ok(await _s.ReviewProjectAsync(id, new QcReviewDto(false, dto.Notes)));
    [HttpGet("disputes")] public async Task<IActionResult> Disputes() => Ok(await _s.GetDisputesAsync(null, true));
    [HttpPatch("disputes/{id:guid}/resolve")] public async Task<IActionResult> Resolve(Guid id, ResolveDisputeDto dto) => Ok(await _s.ResolveDisputeAsync(id, dto));
    [HttpGet("analytics")] public async Task<IActionResult> Analytics() => Ok(await _s.GetAnalyticsAsync());
    [HttpGet("users")] public async Task<IActionResult> Users() => Ok(await _s.GetUsersAsync());
}
