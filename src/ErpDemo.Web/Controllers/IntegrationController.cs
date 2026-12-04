using ErpDemo.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ErpDemo.Web.Controllers;

public class IntegrationController(OrderImportService imports) : Controller
{
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(1048576 + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = 1048576 + 65536)]
    public async Task<IActionResult> Import(IFormFile? file)
    {
        if (file is null || file.Length == 0 || file.Length > 1048576)
        {
            TempData["Error"] = "Boş olmayan, en fazla 1 MB bir dosya seçiniz.";
            return RedirectToAction(nameof(Index));
        }
        await using var stream = file.OpenReadStream();
        var result = await imports.ImportAsync(stream, Path.GetFileName(file.FileName));
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? $"{result.ImportedCount} sipariş aktarıldı, {result.RowErrors.Count} hatalı kayıt bulundu." : result.Message;
        return View("Index", result);
    }
}
