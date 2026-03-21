using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequestApprovalApp.Data;
using PurchaseRequestApprovalApp.Models;

namespace PurchaseRequestApprovalApp.Controllers
{
    public class PurchaseRequestsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ILogger<PurchaseRequestsController> _logger;

        public PurchaseRequestsController(AppDbContext db, ILogger<PurchaseRequestsController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // GET: /PurchaseRequests
        public async Task<IActionResult> Index()
        {
            var list = await _db.PurchaseRequests
                .AsNoTracking()
                .OrderByDescending(pr => pr.RequestDate)
                .ToListAsync();
            return View(list);
        }

        // GET: /PurchaseRequests/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var pr = await _db.PurchaseRequests
                .Include(p => p.LineItems)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id.Value);
            if (pr == null) return NotFound();
            return View(pr);
        }

        // Return partial view for modal details
        public async Task<IActionResult> DetailsModal(int id)
        {
            var pr = await _db.PurchaseRequests.Include(p => p.LineItems).FirstOrDefaultAsync(p => p.Id == id);
            if (pr == null) return NotFound();
            return PartialView("_DetailsPartial", pr);
        }

        // GET: /PurchaseRequests/Create
        public IActionResult Create()
        {
            var pr = new PurchaseRequest
            {
                RequestDate = DateTime.Today,
                LineItems = new List<PurchaseRequestLine>
                {
                    new PurchaseRequestLine { Quantity = 1, UnitPrice = 0 }
                }
            };
            return View(pr);
        }

        // partial Create for modal
        public async Task<IActionResult> CreateModal()
        {
            int next = 1001;
            try
            {
                var numbers = await _db.PurchaseRequests
                    .AsNoTracking()
                    .Select(p => p.RequestNumber)
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToListAsync();

                var parsed = numbers
                    .Select(s => System.Text.RegularExpressions.Regex.Match(s ?? string.Empty, "(\\d+)$"))
                    .Where(m => m.Success)
                    .Select(m => int.TryParse(m.Value, out var v) ? v : (int?)null)
                    .Where(v => v.HasValue)
                    .Select(v => v!.Value);

                var maxNumber = parsed.Any() ? parsed.Max() : 1000;
                next = maxNumber + 1;
            }
            catch
            {
                // ignore and keep default next
            }

            var pr = new PurchaseRequest
            {
                RequestNumber = $"PR-{next}",
                RequestDate = DateTime.Today,
                LineItems = new List<PurchaseRequestLine> { new PurchaseRequestLine { Quantity = 1, UnitPrice = 0 } }
            };
            return PartialView("_CreatePartial", pr);
        }

        // POST: /PurchaseRequests/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PurchaseRequest purchaseRequest)
        {
            // Filter out blank/zero line items before validation
            purchaseRequest.LineItems = purchaseRequest.LineItems?
                .Where(li => !string.IsNullOrWhiteSpace(li.ItemName) && li.Quantity > 0)
                .ToList() ?? new List<PurchaseRequestLine>();

            // simple auto-number for demo (ensure RequestNumber is present before validation)
            if (string.IsNullOrWhiteSpace(purchaseRequest.RequestNumber))
                purchaseRequest.RequestNumber = $"PR-{DateTime.UtcNow:yyyyMMddHHmmss}";

            // compute total before saving
            purchaseRequest.TotalAmount = Math.Round(purchaseRequest.LineItems.Sum(li => li.Quantity * li.UnitPrice), 2);


            // Note: creating a PurchaseRequest can succeed with zero line items (draft). Submission requires lines.

            // log ModelState and incoming model for diagnostics
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Create PurchaseRequest model state invalid. Errors: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                _logger.LogDebug("Incoming PurchaseRequest: {@PurchaseRequest}", purchaseRequest);
                var isAjax = string.Equals(Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                             || Request.Headers["Accept"].ToString().Contains("application/json");
                if (isAjax)
                    return PartialView("_CreatePartial", purchaseRequest);
                return View(purchaseRequest);
            }

            _db.PurchaseRequests.Add(purchaseRequest);
            try
            {
                await _db.SaveChangesAsync();
                _logger.LogInformation("PurchaseRequest saved (Id={Id}, RequestNumber={Number})", purchaseRequest.Id, purchaseRequest.RequestNumber);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error saving PurchaseRequest: {@PurchaseRequest}", purchaseRequest);
                ModelState.AddModelError(string.Empty, "Unable to save purchase request. Please try again.");
                var isAjaxErr = string.Equals(Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                             || Request.Headers["Accept"].ToString().Contains("application/json");
                if (isAjaxErr)
                    return PartialView("_CreatePartial", purchaseRequest);
                return View(purchaseRequest);
            }

            var xreq = Request.Headers.ContainsKey("X-Requested-With") ? Request.Headers["X-Requested-With"].ToString() : string.Empty;
            var accept = Request.Headers.ContainsKey("Accept") ? Request.Headers["Accept"].ToString() : string.Empty;
            var isAjaxSuccess = string.Equals(xreq, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                             || (!string.IsNullOrEmpty(accept) && accept.Contains("application/json"));

            _logger.LogInformation("Create POST headers: X-Requested-With={XReq}, Accept={Accept}, isAjaxSuccess={Ajax}", xreq, accept, isAjaxSuccess);

            if (isAjaxSuccess)
            {
                return Json(new { success = true, id = purchaseRequest.Id });
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /PurchaseRequests/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var pr = await _db.PurchaseRequests.Include(p => p.LineItems).FirstOrDefaultAsync(p => p.Id == id.Value);
            if (pr == null) return NotFound();
            // prevent editing header/lines for Approved, Received, or Rejected
            if (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received || pr.Status == PurchaseRequestStatus.Rejected)
            {
                TempData["Error"] = "Approved or received requests cannot be edited.";
                return RedirectToAction(nameof(Details), new { id = pr.Id });
            }

            if (!pr.LineItems.Any()) pr.LineItems.Add(new PurchaseRequestLine { Quantity = 1, UnitPrice = 0 });
            return View(pr);
        }

        // partial Edit for modal
        public async Task<IActionResult> EditModal(int id)
        {
            var pr = await _db.PurchaseRequests.Include(p => p.LineItems).FirstOrDefaultAsync(p => p.Id == id);
            if (pr == null) return NotFound();
            if (!pr.LineItems.Any()) pr.LineItems.Add(new PurchaseRequestLine { Quantity = 1, UnitPrice = 0 });
            return PartialView("_EditPartial", pr);
        }

        // POST: /PurchaseRequests/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PurchaseRequest purchaseRequest)
        {
            if (id != purchaseRequest.Id) return BadRequest();

            var existingCheck = await _db.PurchaseRequests.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (existingCheck == null) return NotFound();
            if (existingCheck.Status == PurchaseRequestStatus.Approved || existingCheck.Status == PurchaseRequestStatus.Received || existingCheck.Status == PurchaseRequestStatus.Rejected)
            {
                TempData["Error"] = "This request cannot be edited in its current state.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!ModelState.IsValid) return View(purchaseRequest);

            var existing = await _db.PurchaseRequests.Include(p => p.LineItems).FirstOrDefaultAsync(p => p.Id == id);
            if (existing == null) return NotFound();

            // update simple scalar properties
            existing.RequesterName = purchaseRequest.RequesterName;
            existing.VendorName = purchaseRequest.VendorName;
            existing.RequestDate = purchaseRequest.RequestDate;

            // replace line items: rely on cascade delete configured in AppDbContext
            _db.PurchaseRequestLines.RemoveRange(existing.LineItems);
            existing.LineItems = purchaseRequest.LineItems?
                .Where(li => !string.IsNullOrWhiteSpace(li.ItemName) && li.Quantity > 0)
                .ToList() ?? new List<PurchaseRequestLine>();

            // recompute total
            existing.TotalAmount = Math.Round(existing.LineItems.Sum(li => li.Quantity * li.UnitPrice), 2);

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /PurchaseRequests/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var pr = await _db.PurchaseRequests
                .Include(p => p.LineItems)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id.Value);
            if (pr == null) return NotFound();
            return View(pr);
        }

        // partial Delete confirmation for modal
        public async Task<IActionResult> DeleteModal(int id)
        {
            var pr = await _db.PurchaseRequests.Include(p => p.LineItems).FirstOrDefaultAsync(p => p.Id == id);
            if (pr == null) return NotFound();
            return PartialView("_DeletePartial", pr);
        }

        // POST: /PurchaseRequests/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            _logger.LogInformation("DeleteConfirmed called for Id={Id}", id);
            var pr = await _db.PurchaseRequests.Include(p => p.LineItems).FirstOrDefaultAsync(p => p.Id == id);
            if (pr == null)
            {
                _logger.LogWarning("DeleteConfirmed: PurchaseRequest {Id} not found", id);
                return NotFound();
            }

            var before = pr.Status;
            if (pr.Status != PurchaseRequestStatus.Submitted)
            {
                _logger.LogWarning("PurchaseRequest {Id} cannot be rejected from state {Status}", id, pr.Status);
                TempData["Error"] = "Purchase request cannot be rejected from its current state.";

                var xreqErr = Request.Headers.ContainsKey("X-Requested-With") ? Request.Headers["X-Requested-With"].ToString() : string.Empty;
                var acceptErr = Request.Headers.ContainsKey("Accept") ? Request.Headers["Accept"].ToString() : string.Empty;
                var isAjaxErr = string.Equals(xreqErr, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                             || (!string.IsNullOrEmpty(acceptErr) && acceptErr.Contains("application/json"));
                if (isAjaxErr)
                {
                    return Json(new { success = false, error = "Cannot reject request in its current state." });
                }
                return RedirectToAction(nameof(Details), new { id });
            }

            pr.Status = PurchaseRequestStatus.Rejected;
            await _db.SaveChangesAsync();
            _logger.LogInformation("PurchaseRequest {Id} status changed from {Before} to {After}", id, before, pr.Status);
            TempData["Message"] = "Purchase request marked as Rejected (soft-deleted).";

            var xreq = Request.Headers.ContainsKey("X-Requested-With") ? Request.Headers["X-Requested-With"].ToString() : string.Empty;
            var accept = Request.Headers.ContainsKey("Accept") ? Request.Headers["Accept"].ToString() : string.Empty;
            var isAjax = string.Equals(xreq, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                         || (!string.IsNullOrEmpty(accept) && accept.Contains("application/json"));

            if (isAjax)
            {
                return Json(new { success = true, id = id });
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /PurchaseRequests/Submit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int id)
        {
            var pr = await _db.PurchaseRequests.FindAsync(id);
            if (pr == null) return NotFound();

            // business rule: cannot submit without line items
            var lineCount = await _db.PurchaseRequestLines.CountAsync(l => l.PurchaseRequestId == id);
            if (lineCount == 0)
            {
                TempData["Error"] = "Cannot submit a purchase request with no line items.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (pr.Status != PurchaseRequestStatus.Draft)
            {
                TempData["Error"] = "Request cannot be submitted from its current state.";
                return RedirectToAction(nameof(Details), new { id });
            }

            pr.Status = PurchaseRequestStatus.Submitted;
            await _db.SaveChangesAsync();
            TempData["Message"] = "Purchase request submitted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /PurchaseRequests/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var pr = await _db.PurchaseRequests.FindAsync(id);
            if (pr == null) return NotFound();
            if (pr.Status != PurchaseRequestStatus.Submitted) return BadRequest();
            pr.Status = PurchaseRequestStatus.Approved;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /PurchaseRequests/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var pr = await _db.PurchaseRequests.FindAsync(id);
            if (pr == null) return NotFound();
            if (pr.Status != PurchaseRequestStatus.Submitted) return BadRequest();
            pr.Status = PurchaseRequestStatus.Rejected;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /PurchaseRequests/MarkReceived/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReceived(int id)
        {
            var pr = await _db.PurchaseRequests.FindAsync(id);
            if (pr == null) return NotFound();
            if (pr.Status != PurchaseRequestStatus.Approved) return BadRequest();
            pr.Status = PurchaseRequestStatus.Received;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
