using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BankApi.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Controllers
{
    /// <summary>
    /// Read-only listing endpoint for audit logs (paged + basic filters).
    /// </summary>
    [ApiController]
    [Route("api/admin-actions")]
    public sealed class AdminActionsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public AdminActionsController(AppDbContext db) => _db = db;

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? actorEmail = null,
            [FromQuery] string? actionType = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? q = null,
            CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);

            var query = _db.AdminActions.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(actorEmail))
                query = query.Where(a => a.ActorEmail.Contains(actorEmail));

            if (!string.IsNullOrWhiteSpace(actionType))
                query = query.Where(a => a.ActionType == actionType);

            if (from.HasValue) query = query.Where(a => a.CreatedUtc >= from.Value);
            if (to.HasValue) query = query.Where(a => a.CreatedUtc <= to.Value);

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(a =>
                    (a.Summary ?? "").Contains(q) ||
                    (a.TargetId ?? "").Contains(q));

            query = query.OrderByDescending(a => a.CreatedUtc);

            var total = await query.CountAsync(ct);
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

            return Ok(new
            {
                items,
                page,
                pageSize,
                totalCount = total,
                totalPages = (int)Math.Ceiling(total / (double)pageSize)
            });
        }
    }
}

