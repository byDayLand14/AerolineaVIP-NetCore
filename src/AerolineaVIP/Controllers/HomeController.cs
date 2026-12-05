using AerolineaVIP.Models;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace AerolineaVIP.Controllers
{
    public class HomeController : Controller
    {
        private readonly ServicioOperaciones _servicio;

        public HomeController(ServicioOperaciones servicio)
        {
            _servicio = servicio;
        }

        // Pantalla 1: pagina de inicio
        public async Task<IActionResult> Index()
        {
            ViewBag.Aeropuertos = await _servicio.ListarAeropuertosAsync();
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View((object)(Activity.Current?.Id ?? HttpContext.TraceIdentifier));
        }
    }
}
