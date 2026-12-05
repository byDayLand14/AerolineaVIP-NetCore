using AerolineaVIP.Models;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP.Controllers
{
    public class VuelosController : Controller
    {
        private readonly ServicioOperaciones _servicio;

        public VuelosController(ServicioOperaciones servicio)
        {
            _servicio = servicio;
        }

        // Pantalla 5: busqueda de vuelos
        public async Task<IActionResult> Buscar()
        {
            ViewBag.Aeropuertos = await _servicio.ListarAeropuertosAsync();
            return View();
        }

        // Pantalla 6: resultados y horarios
        public async Task<IActionResult> Resultados(string? origenId, string? destinoId, DateTime? fecha, int pasajeros = 1)
        {
            ViewBag.OrigenId = origenId;
            ViewBag.DestinoId = destinoId;
            ViewBag.Fecha = fecha;
            ViewBag.Pasajeros = Math.Clamp(pasajeros, 1, _servicio.Reglas.CapacidadMaxima);
            ViewBag.Aeropuertos = await _servicio.ListarAeropuertosAsync();

            if (!string.IsNullOrEmpty(origenId) && origenId == destinoId)
            {
                ModelState.AddModelError(string.Empty, "El origen y el destino deben ser distintos.");
                return View(new List<Vuelo>());
            }

            if (fecha.HasValue && fecha.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError(string.Empty, "La fecha de salida no puede ser anterior a hoy.");
                return View(new List<Vuelo>());
            }

            return View(await _servicio.BuscarAsync(origenId, destinoId, fecha));
        }

        // Pantalla 7: consulta de disponibilidad de asientos
        public async Task<IActionResult> Disponibilidad(string id)
        {
            await _servicio.LiberarReservasVencidasAsync();
            var info = await _servicio.ObtenerResultadoAsync(id);
            if (info == null) return NotFound();
            return View(info);
        }
    }
}
