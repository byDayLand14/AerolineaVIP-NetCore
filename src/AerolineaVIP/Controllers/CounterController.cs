using AerolineaVIP.Data;
using AerolineaVIP.Models;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    [Authorize(Roles = RolesApp.Personal)]
    public class CounterController : Controller
    {
        private readonly AerolineaMongoContext _db;
        private readonly ServicioOperaciones _servicio;

        public CounterController(AerolineaMongoContext db, ServicioOperaciones servicio)
        {
            _db = db;
            _servicio = servicio;
        }

        public async Task<IActionResult> Buscar(string? codigo)
        {
            ViewBag.Codigo = codigo;
            if (string.IsNullOrWhiteSpace(codigo)) return View(new List<Reserva>());

            await _servicio.LiberarReservasVencidasAsync();
            var c = codigo.Trim().ToUpperInvariant();
            var reservas = await _db.Reservas.Find(r => r.Codigo == c).ToListAsync();
            if (reservas.Count == 0) ViewBag.SinResultados = true;
            var filas = await _servicio.ArmarFilasAsync(reservas);
            ViewBag.Ventanas = filas.ToDictionary(f => f.Id, f => _servicio.VentanaCheckIn(f.Info!));
            return View(filas);
        }
    }
}
