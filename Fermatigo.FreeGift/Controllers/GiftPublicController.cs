using Fermatigo.FreeGift.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Customers;

namespace Fermatigo.FreeGift.Controllers;

[Route("plugins/fm-freegift")]
public class GiftPublicController : Controller
{
    private readonly FreeGiftService _service;
    private readonly IWorkContext _workContext;
    private readonly ICustomerService _customerService;

    public GiftPublicController(FreeGiftService service, IWorkContext workContext, ICustomerService customerService)
    {
        _service = service;
        _workContext = workContext;
        _customerService = customerService;
    }

    [HttpGet("status")]
    public async Task<IActionResult> Status()
    {
        var status = await _service.GetStatusAsync();
        return Json(status);
    }

    /// <summary>Úrovně pro jazyk, ve kterém zákazník prohlíží web. Ponecháno kvůli starším skriptům —
    /// nové volání si vystačí se /status, kde jsou úrovně i s naformátovanými částkami.</summary>
    [HttpGet("tiers")]
    public async Task<IActionResult> Tiers()
    {
        var list = await _service.GetTiersAsync();
        return Json(list);
    }

    [HttpPost("sync-cart")]
    public async Task<IActionResult> SyncCart()
    {
        var status = await _service.SyncCartAsync();
        // Hlášky o nastavení (názvy a ID produktů) jsou pro správce, návštěvníkovi je neposíláme.
        if (!await _customerService.IsAdminAsync(await _workContext.GetCurrentCustomerAsync()))
            status.AddWarnings = new List<string>();
        return Json(status);
    }
}
