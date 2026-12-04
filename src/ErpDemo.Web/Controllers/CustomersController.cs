using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class CustomersController(ErpDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Customers.AsNoTracking().OrderBy(c => c.Code).ToListAsync());
    public IActionResult Create() => View(new Customer());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Code,Name,City")] Customer customer)
    {
        await ValidateCustomer(customer);
        if (!ModelState.IsValid) return View(customer);
        db.Customers.Add(customer);
        return await SaveCustomer(customer, "Müşteri oluşturuldu.");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
        return customer is null ? NotFound() : View(customer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Code,Name,City")] Customer model)
    {
        if (id != model.Id) return NotFound();
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound();
        await ValidateCustomer(model);
        if (!ModelState.IsValid) return View(model);
        customer.Code = model.Code;
        customer.Name = model.Name;
        customer.City = model.City;
        return await SaveCustomer(customer, "Müşteri güncellendi.");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
        return customer is null ? NotFound() : View(customer);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound();
        if (await db.SalesOrders.AnyAsync(o => o.CustomerId == id))
        {
            TempData["Error"] = "Siparişleri bulunan müşteri silinemez.";
            return RedirectToAction(nameof(Index));
        }
        db.Customers.Remove(customer);
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Müşteri silindi.";
        }
        catch (DbUpdateException) { TempData["Error"] = "Siparişleri bulunan müşteri silinemez."; }
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateCustomer(Customer customer)
    {
        customer.Code = customer.Code?.Trim() ?? string.Empty;
        customer.Name = customer.Name?.Trim() ?? string.Empty;
        customer.City = customer.City?.Trim();
        if (await db.Customers.AnyAsync(c => c.Code == customer.Code && c.Id != customer.Id))
            ModelState.AddModelError(nameof(customer.Code), "Bu müşteri kodu zaten kullanılıyor.");
    }

    private async Task<IActionResult> SaveCustomer(Customer customer, string message)
    {
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Müşteri kaydedilemedi. Kodun benzersiz olduğunu kontrol ediniz.");
            return View(customer);
        }
    }
}
