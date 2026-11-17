using FAM.Application.Produtos;
using FAM.Domain.Entities;
using FAM.Presentation.UI.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace FAM.Presentation.UI.Web.Controllers
{
    public class HomeController(CatalogoService catalogo) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(string? busca, CategoriaProduto? categoria, string? local,
            bool personalizacao, int pagina = 1, CancellationToken ct = default)
        {
            busca = busca?.Trim();
            if (busca?.Length > 150)
                busca = busca[..150];
            if (categoria.HasValue && !Enum.IsDefined(categoria.Value))
                categoria = null;
            return View(await catalogo.BuscarVitrineAsync(new(busca, categoria, local, personalizacao, pagina), ct));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
