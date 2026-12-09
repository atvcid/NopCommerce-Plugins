using Fermatigo.EmailDesign.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;

namespace Fermatigo.EmailDesign.Controllers;

/// <summary>2.1.0: šablona Fermatigo sem v pokladně pošle vybrané výdejní místo (nebo jeho zrušení).</summary>
[Route("plugins/fw-email")]
public class PickupPointController : Controller
{
    private readonly PickupPointStore _store;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;

    public PickupPointController(PickupPointStore store, IStoreContext storeContext, IWorkContext workContext)
    {
        _store = store;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    [HttpPost("vydejni-misto")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> VydejniMisto([FromForm] string? metoda, [FromForm] string? nazev, [FromForm] string? kod)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        await _store.UlozZakaznikoviAsync(customer, PickupPointStore.Vytvor(metoda, nazev, kod), store.Id);
        return Json(new { ok = true });
    }
}
