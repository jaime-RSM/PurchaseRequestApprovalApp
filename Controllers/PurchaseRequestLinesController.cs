using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PurchaseRequestApprovalApp.Data;
using PurchaseRequestApprovalApp.Models;

namespace PurchaseRequestApprovalApp.Controllers
{
    public class PurchaseRequestLinesController : Controller
    {
        private readonly AppDbContext _db;

        public PurchaseRequestLinesController(AppDbContext db)
        {
            _db = db;
        }

        // GET: /PurchaseRequestLines/Create?purchaseRequestId=5
        public async Task<IActionResult> Create(int purchaseRequestId)
        {
            var pr = await _db.PurchaseRequests.FindAsync(purchaseRequestId);
            if (pr == null) return NotFound();

            if (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received)
            {
                TempData["Error"] = "Cannot add line items to an approved or received request.";
                return RedirectToAction("Details", "PurchaseRequests", new { id = purchaseRequestId });
            }

            var line = new PurchaseRequestLine { PurchaseRequestId = purchaseRequestId, Quantity = 1, UnitPrice = 0 };
            return View(line);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PurchaseRequestLine line)
        {
            if (!ModelState.IsValid) return View(line);

            var pr = await _db.PurchaseRequests.FindAsync(line.PurchaseRequestId);
            if (pr == null) return NotFound();
            if (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received)
            {
                TempData["Error"] = "Cannot add line items to an approved or received request.";
                return RedirectToAction("Details", "PurchaseRequests", new { id = pr.Id });
            }

            _db.PurchaseRequestLines.Add(line);
            await _db.SaveChangesAsync();

            // update parent total
            pr.TotalAmount = Math.Round(await _db.PurchaseRequestLines.Where(l => l.PurchaseRequestId == pr.Id).SumAsync(l => l.Quantity * l.UnitPrice), 2);
            await _db.SaveChangesAsync();

            return RedirectToAction("Details", "PurchaseRequests", new { id = line.PurchaseRequestId });
        }

        // GET: /PurchaseRequestLines/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var line = await _db.PurchaseRequestLines.FindAsync(id.Value);
            if (line == null) return NotFound();
            var pr = await _db.PurchaseRequests.FindAsync(line.PurchaseRequestId);
            if (pr != null && (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received))
            {
                TempData["Error"] = "Cannot edit line items for an approved or received request.";
                return RedirectToAction("Details", "PurchaseRequests", new { id = pr.Id });
            }
            return View(line);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PurchaseRequestLine line)
        {
            if (id != line.Id) return BadRequest();
            if (!ModelState.IsValid) return View(line);

            var existing = await _db.PurchaseRequestLines.FindAsync(id);
            if (existing == null) return NotFound();
            var pr = await _db.PurchaseRequests.FindAsync(existing.PurchaseRequestId);
            if (pr != null && (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received))
            {
                TempData["Error"] = "Cannot edit line items for an approved or received request.";
                return RedirectToAction("Details", "PurchaseRequests", new { id = pr.Id });
            }

            existing.ItemName = line.ItemName;
            existing.Quantity = line.Quantity;
            existing.UnitPrice = line.UnitPrice;

            await _db.SaveChangesAsync();

            // recompute parent total
            if (pr != null)
            {
                pr.TotalAmount = Math.Round(await _db.PurchaseRequestLines.Where(l => l.PurchaseRequestId == pr.Id).SumAsync(l => l.Quantity * l.UnitPrice), 2);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Details", "PurchaseRequests", new { id = existing.PurchaseRequestId });
        }

        // GET: /PurchaseRequestLines/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var line = await _db.PurchaseRequestLines.Include(l => l.PurchaseRequest).FirstOrDefaultAsync(l => l.Id == id.Value);
            if (line == null) return NotFound();
            var pr = line.PurchaseRequest;
            if (pr != null && (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received))
            {
                TempData["Error"] = "Cannot delete line items for an approved or received request.";
                return RedirectToAction("Details", "PurchaseRequests", new { id = pr.Id });
            }
            return View(line);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var line = await _db.PurchaseRequestLines.FindAsync(id);
            if (line == null) return NotFound();
            var prId = line.PurchaseRequestId;
            var pr = await _db.PurchaseRequests.FindAsync(prId);
            if (pr != null && (pr.Status == PurchaseRequestStatus.Approved || pr.Status == PurchaseRequestStatus.Received))
            {
                TempData["Error"] = "Cannot delete line items for an approved or received request.";
                return RedirectToAction("Details", "PurchaseRequests", new { id = pr.Id });
            }

            _db.PurchaseRequestLines.Remove(line);
            await _db.SaveChangesAsync();

            // recompute parent total
            if (pr != null)
            {
                pr.TotalAmount = Math.Round(await _db.PurchaseRequestLines.Where(l => l.PurchaseRequestId == pr.Id).SumAsync(l => l.Quantity * l.UnitPrice), 2);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Details", "PurchaseRequests", new { id = prId });
        }
    }
}
