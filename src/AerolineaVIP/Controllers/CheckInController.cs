using System.Security.Claims;
using AerolineaVIP.Data;
using AerolineaVIP.Models;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    [Authorize]
    public class CheckInController : Controller
    {
        private readonly AerolineaMongoContext _db;
        private readonly ServicioOperaciones _servicio;

        public CheckInController(AerolineaMongoContext db, ServicioOperaciones servicio)
        {
            _db = db;
            _servicio = servicio;
        }

        private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private bool EsPersonal => User.IsInRole(RolesApp.Counter) || User.IsInRole(RolesApp.Administrador) || User.IsInRole(RolesApp.Superusuario);

        // Pantalla 15: reservas pagadas elegibles para check-in
        public async Task<IActionResult> Index()
        {
            var reservas = await _db.Reservas
                .Find(r => r.TitularId == UsuarioId && r.Estado == Estados.ReservaPagada)
                .SortBy(r => r.FechaCreacion).ToListAsync();
            var filas = await _servicio.ArmarFilasAsync(reservas);
            ViewBag.Ventanas = filas.ToDictionary(f => f.Id, f => _servicio.VentanaCheckIn(f.Info!));
            return View(filas);
        }

        // Pantalla 16: realizar check-in de un pasajero/asiento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Realizar(string asignacionId, string? volver)
        {
            var asignacion = await _db.Asignaciones.Find(a => a.Id == asignacionId).FirstOrDefaultAsync();
            if (asignacion == null) return NotFound();

            var reserva = await _db.Reservas.Find(r => r.Id == asignacion.ReservaId).FirstOrDefaultAsync();
            if (reserva == null || (reserva.TitularId != UsuarioId && !EsPersonal)) return NotFound();

            var error = await _servicio.RealizarCheckInAsync(asignacionId, User.Identity?.Name ?? UsuarioId);
            if (error != null) TempData["Error"] = error;
            else TempData["Mensaje"] = "Check-in realizado correctamente.";

            if (volver == "counter" && EsPersonal)
                return RedirectToAction("Buscar", "Counter", new { codigo = reserva.Codigo });
            return RedirectToAction(nameof(Index));
        }
    }
}
