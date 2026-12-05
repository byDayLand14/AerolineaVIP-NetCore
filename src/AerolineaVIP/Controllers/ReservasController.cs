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
    public class ReservasController : Controller
    {
        private readonly AerolineaMongoContext _db;
        private readonly ServicioOperaciones _servicio;

        public ReservasController(AerolineaMongoContext db, ServicioOperaciones servicio)
        {
            _db = db;
            _servicio = servicio;
        }

        private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private bool EsPersonal => User.IsInRole(RolesApp.Counter) || User.IsInRole(RolesApp.Administrador) || User.IsInRole(RolesApp.Superusuario);

        // Pantalla 8: seleccion de vuelo y asiento
        public async Task<IActionResult> Seleccionar(string id)
        {
            await _servicio.LiberarReservasVencidasAsync();
            var info = await _servicio.ObtenerResultadoAsync(id);
            if (info == null) return NotFound();
            return View(info);
        }

        [HttpGet]
        public async Task<IActionResult> Pasajeros(string vueloId, string[] asientos)
        {
            var info = await _servicio.ObtenerResultadoAsync(vueloId);
            if (info == null) return NotFound();

            var error = ValidarAsientosElegidos(info, asientos);
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Seleccionar), new { id = vueloId });
            }

            var vm = new Reserva
            {
                VueloId = vueloId,
                Info = info,
                Total = info.Ruta.Precio * asientos.Length,
                Pasajeros = asientos.Select((a, i) => new Pasajero
                {
                    Asiento = a,
                    Correo = i == 0 ? (User.FindFirstValue(ClaimTypes.Email) ?? "") : ""
                }).ToList()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pasajeros(string vueloId, List<Pasajero> pasajeros)
        {
            var vm = new Reserva { VueloId = vueloId, Pasajeros = pasajeros };
            var info = await _servicio.ObtenerResultadoAsync(vm.VueloId);
            if (info == null) return NotFound();
            vm.Info = info;
            vm.Total = info.Ruta.Precio * vm.Pasajeros.Count;

            var error = ValidarAsientosElegidos(info, vm.Pasajeros.Select(p => p.Asiento ?? "").ToArray());
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Seleccionar), new { id = vm.VueloId });
            }

            var ids = vm.Pasajeros.Select(p => (p.Identificacion ?? "").Trim().ToUpperInvariant()).ToList();
            if (ids.Distinct().Count() != ids.Count)
                ModelState.AddModelError(string.Empty, "No puede registrar al mismo pasajero en dos asientos.");

            if (!ModelState.IsValid) return View(vm);

            // Pantalla 10: confirmacion de la solicitud
            return View("Resumen", vm);
        }

        private string? ValidarAsientosElegidos(Vuelo info, string[] asientos)
        {
            if (asientos == null || asientos.Length == 0) return "Seleccione al menos un asiento.";
            if (asientos.Length > _servicio.Reglas.CapacidadMaxima)
                return $"Un vuelo admite como maximo {_servicio.Reglas.CapacidadMaxima} pasajeros.";
            if (asientos.Distinct().Count() != asientos.Length || asientos.Any(a => !_servicio.Reglas.Asientos.Contains(a)))
                return "La seleccion de asientos no es valida.";
            if (asientos.Any(a => info.Ocupados.Contains(a)))
                return "Alguno de los asientos elegidos ya no esta disponible.";
            return null;
        }

        // Pantalla 10: confirmar reserva
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(string vueloId, List<Pasajero> pasajeros)
        {
            var vm = new Reserva { VueloId = vueloId, Pasajeros = pasajeros };
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Los datos de los pasajeros no son validos. Revise el formulario.";
                return RedirectToAction(nameof(Seleccionar), new { id = vm.VueloId });
            }

            var (mensaje, reserva) = await _servicio.CrearReservaAsync(vm.VueloId, UsuarioId, vm.Pasajeros);
            if (mensaje != null || reserva == null)
            {
                TempData["Error"] = mensaje ?? "No se pudo crear la reserva.";
                return RedirectToAction(nameof(Seleccionar), new { id = vm.VueloId });
            }

            TempData["Mensaje"] = $"Reserva {reserva.Codigo} creada. Tiene {_servicio.Reglas.HorasRetencionReserva} horas para pagarla.";
            return RedirectToAction(nameof(Detalle), new { id = reserva.Id });
        }

        // Pantalla 13: consulta de reservas
        public async Task<IActionResult> Mis(string? estado, DateTime? desde)
        {
            await _servicio.LiberarReservasVencidasAsync();

            var filtro = Builders<Reserva>.Filter.Eq(r => r.TitularId, UsuarioId);
            if (!string.IsNullOrEmpty(estado)) filtro &= Builders<Reserva>.Filter.Eq(r => r.Estado, estado);
            if (desde.HasValue) filtro &= Builders<Reserva>.Filter.Gte(r => r.FechaCreacion, desde.Value.Date);

            var reservas = await _db.Reservas.Find(filtro).SortByDescending(r => r.FechaCreacion).ToListAsync();
            ViewBag.Estado = estado;
            ViewBag.Desde = desde;
            return View(await _servicio.ArmarFilasAsync(reservas));
        }

        public async Task<IActionResult> Detalle(string id)
        {
            var fila = await ObtenerFilaAsync(id);
            if (fila == null) return NotFound();
            return View(fila);
        }

        // Pantalla 14: gestion de reservas y cancelaciones
        [HttpGet]
        public async Task<IActionResult> Cancelar(string id)
        {
            var fila = await ObtenerFilaAsync(id);
            if (fila == null) return NotFound();
            return View(fila);
        }

        [HttpPost, ActionName("Cancelar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarConfirmado(string id, string? motivo)
        {
            var fila = await ObtenerFilaAsync(id);
            if (fila == null) return NotFound();

            if (string.IsNullOrWhiteSpace(motivo) || motivo.Length > 200)
            {
                ModelState.AddModelError("motivo", "Indique el motivo de la cancelacion (maximo 200 caracteres).");
                return View(fila);
            }

            var error = await _servicio.CancelarReservaAsync(fila, motivo.Trim());
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Detalle), new { id });
            }

            TempData["Mensaje"] = "La reserva fue cancelada y los asientos quedaron liberados.";
            return RedirectToAction(nameof(Mis));
        }

        private async Task<Reserva?> ObtenerFilaAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;
            var reserva = await _db.Reservas.Find(r => r.Id == id).FirstOrDefaultAsync();
            if (reserva == null) return null;
            // solo el titular (o el personal) accede a la reserva.
            if (reserva.TitularId != UsuarioId && !EsPersonal) return null;
            return (await _servicio.ArmarFilasAsync(new[] { reserva })).FirstOrDefault();
        }
    }
}
