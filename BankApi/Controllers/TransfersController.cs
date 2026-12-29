using BankApi.Models;
using BankApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace BankApi.Controllers
{
    // Safwan's code for Part B

    /// <summary>
    /// API surface for money transfer operations.
    /// NOTE: This controller currently contains only a stub action (no business logic).
    /// The implementation will be wired to ITransferService in a later step.
    /// </summary>
    [ApiController]
    [Route("api/transactions")]
    public sealed class TransfersController : ControllerBase
    {
        // We keep the dependency here but won't wire it until implementation step.
        // This compiles fine; app will only require DI when the action calls the service.
        private readonly ITransferService? _transferService;

        public TransfersController(ITransferService? transferService = null)
        {
            _transferService = transferService;
        }

        /// <summary>
        /// Initiates a money transfer between source and destination accounts.
        ///
        /// Atomicity (explained):
        ///   The eventual implementation invoked here MUST:
        ///     1) Open a DB transaction.
        ///     2) Validate all preconditions (ownership, balances, existence).
        ///     3) Apply debit and credit operations.
        ///     4) Persist both operations and commit the transaction.
        ///     5) On any failure, rollback to leave system consistent.
        ///
        /// Audit log (explained):
        ///   After a successful commit, the implementation should append an Admin/User
        ///   action entry capturing who did what, when, and the target entities. This gives
        ///   visibility for the "Security & Access Control (Admin)" requirement.
        /// </summary>
        /// <param name="request">Validated request payload for the transfer.</param>
        /// <param name="ct">Cancellation token for graceful shutdowns/timeouts.</param>
        /// <returns>201 Created with TransferResponseDto on success.</returns>
        [HttpPost("transfer")]
        [ProducesResponseType(typeof(TransferResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]  // Model validation error
        [ProducesResponseType(StatusCodes.Status404NotFound)]    // Account not found / not owned by actor
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)] // Insufficient funds
        [ProducesResponseType(StatusCodes.Status409Conflict)]    // Concurrency conflict (optional)
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<TransferResponseDto>> Transfer([FromBody] TransferRequestDto request, CancellationToken ct)
        {
            // With [ApiController], invalid ModelState returns 400 automatically.
            // This explicit check is just to be crystal clear for readers.
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            try
            {
                var result = await _transferService.TransferAsync(request, ct);

                // Return 201 Created. We don’t have a dedicated GET by transferId,
                // so we can just echo the current endpoint as instance.
                return Created(Request?.Path.Value ?? "/api/transactions/transfer", result);

            }
            catch (TransferService.TransferException ex)
            {
                // Map service-level errors to proper ProblemDetails.
                var pd = new ProblemDetails
                {
                    Title = ex.StatusCode switch
                    {
                        404 => "Not Found",
                        422 => "Insufficient funds",
                        409 => "Conflict",
                        400 => "Bad Request",
                        _ => "Transfer failed"
                    },
                    Detail = ex.Message,
                    Status = ex.StatusCode,
                    Instance = HttpContext?.Request?.Path.Value
                };
                return StatusCode(ex.StatusCode, pd);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Optional optimistic concurrency (if you later add RowVersion).
                return StatusCode(StatusCodes.Status409Conflict, new ProblemDetails
                {
                    Title = "Concurrency conflict",
                    Detail = ex.Message,
                    Status = StatusCodes.Status409Conflict,
                    Instance = HttpContext?.Request?.Path.Value
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Title = "Unexpected error during transfer",
                    Detail = ex.Message,
                    Status = StatusCodes.Status500InternalServerError,
                    Instance = HttpContext?.Request?.Path.Value
                });
            }
        }
    }
}
