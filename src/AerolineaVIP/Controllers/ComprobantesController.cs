using System.Security.Claims;
using AerolineaVIP.Data;
using AerolineaVIP.Models;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    [Authorize]
    public class ComprobantesController : Controller
    {
        private readonly AerolineaMongoContext _db;
        private readonly ServicioOperaciones _servicio;

        public ComprobantesController(AerolineaMongoContext db, ServicioOperaciones servicio)
        {
            _db = db;
            _servicio = servicio;
        }

        private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private bool EsPersonal => User.IsInRole(RolesApp.Counter) || User.IsInRole(RolesApp.Administrador) || User.IsInRole(RolesApp.Superusuario);

        public async Task<IActionResult> Mis()
        {
            var lista = await _db.Comprobantes.Find(c => c.UsuarioId == UsuarioId).SortByDescending(c => c.Fecha).ToListAsync();
            return View(lista);
        }

        // Pantalla 17: comprobante
        public async Task<IActionResult> Ver(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return NotFound();
            var comp = await _db.Comprobantes.Find(c => c.Id == id).FirstOrDefaultAsync();
            if (comp == null || (comp.UsuarioId != UsuarioId && !EsPersonal)) return NotFound();

            var reserva = await _db.Reservas.Find(r => r.Id == comp.ReservaId).FirstOrDefaultAsync();
            var fila = reserva == null ? null : (await _servicio.ArmarFilasAsync(new[] { reserva })).FirstOrDefault();
            var pago = await _db.Pagos.Find(p => p.CompraId == comp.CompraId).FirstOrDefaultAsync();
            ViewBag.Fila = fila;
            ViewBag.Pago = pago;
            return View(comp);
        }

        public async Task<IActionResult> Pase(string asignacionId)
        {
            if (!ObjectId.TryParse(asignacionId, out _)) return NotFound();
            var asig = await _db.Asignaciones.Find(a => a.Id == asignacionId).FirstOrDefaultAsync();
            if (asig == null) return NotFound();
            var reserva = await _db.Reservas.Find(r => r.Id == asig.ReservaId).FirstOrDefaultAsync();
            if (reserva == null || (reserva.TitularId != UsuarioId && !EsPersonal)) return NotFound();

            var hecho = await _db.CheckIns.Find(c => c.AsignacionId == asig.Id).AnyAsync();
            if (!hecho)
            {
                TempData["Error"] = "El pase de abordar se habilita despues de hacer el check-in.";
                return RedirectToAction("Detalle", "Reservas", new { id = reserva.Id });
            }

            ViewBag.Pasajero = await _db.Pasajeros.Find(p => p.Id == asig.PasajeroId).FirstOrDefaultAsync();
            ViewBag.Reserva = reserva;
            var info = await _servicio.ObtenerResultadoAsync(asig.VueloId);
            ViewBag.Asiento = asig.Asiento;
            return View(info);
        }
    }
}
