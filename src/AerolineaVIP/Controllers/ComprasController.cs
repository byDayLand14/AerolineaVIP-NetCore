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
    public class ComprasController : Controller
    {
        private readonly AerolineaMongoContext _db;
        private readonly ServicioOperaciones _servicio;

        public ComprasController(AerolineaMongoContext db, ServicioOperaciones servicio)
        {
            _db = db;
            _servicio = servicio;
        }

        private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private bool EsPersonal => User.IsInRole(RolesApp.Counter) || User.IsInRole(RolesApp.Administrador) || User.IsInRole(RolesApp.Superusuario);

        private async Task<Reserva?> ObtenerReservaAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;
            var reserva = await _db.Reservas.Find(r => r.Id == id).FirstOrDefaultAsync();
            if (reserva == null) return null;
            if (reserva.TitularId != UsuarioId && !EsPersonal) return null;
            return reserva;
        }

        // Pantalla 11: proceso de compra y pago
        [HttpGet]
        public async Task<IActionResult> Pagar(string id)
        {
            await _servicio.LiberarReservasVencidasAsync();
            var reserva = await ObtenerReservaAsync(id);
            if (reserva == null) return NotFound();

            if (reserva.Estado != Estados.ReservaPendiente)
            {
                TempData["Error"] = "Esta reserva no admite pago en su estado actual.";
                return RedirectToAction("Detalle", "Reservas", new { id });
            }
            return View(await ArmarPagoAsync(reserva));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pagar([Bind("ReservaId,Titular,NumeroTarjeta,Vencimiento,Cvv")] Pago vm)
        {
            var reserva = await ObtenerReservaAsync(vm.ReservaId);
            if (reserva == null) return NotFound();

            await ArmarPagoAsync(reserva);

            if (!VencimientoValido(vm.Vencimiento ?? ""))
                ModelState.AddModelError(nameof(vm.Vencimiento), "La tarjeta esta vencida o la fecha no es valida.");
            if (!LuhnValido(vm.NumeroTarjeta ?? ""))
                ModelState.AddModelError(nameof(vm.NumeroTarjeta), "El numero de tarjeta no es valido.");

            if (!ModelState.IsValid) return View(vm);

            var (error, compra, _) = await _servicio.ProcesarPagoAsync(reserva, UsuarioId, vm);
            if (error != null)
            {
                ModelState.AddModelError(string.Empty, error);
                vm.NumeroTarjeta = "";
                vm.Cvv = "";
                ModelState.Remove(nameof(vm.NumeroTarjeta));
                ModelState.Remove(nameof(vm.Cvv));
                return View(vm);
            }

            TempData["Mensaje"] = "Pago aprobado. Su reserva fue confirmada.";
            return RedirectToAction(nameof(Confirmacion), new { id = compra!.Id });
        }

        // Pantalla 12: confirmacion de compra
        public async Task<IActionResult> Confirmacion(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return NotFound();
            var compra = await _db.Compras.Find(c => c.Id == id).FirstOrDefaultAsync();
            if (compra == null) return NotFound();
            var reserva = await ObtenerReservaAsync(compra.ReservaId);
            if (reserva == null) return NotFound();

            var comprobante = await _db.Comprobantes.Find(c => c.CompraId == compra.Id).FirstOrDefaultAsync();
            ViewBag.ComprobanteId = comprobante?.Id;
            ViewBag.Codigo = reserva.Codigo;
            return View(compra);
        }

        // Compras y pagos del cliente
        public async Task<IActionResult> Mis()
        {
            var compras = await _db.Compras.Find(c => c.UsuarioId == UsuarioId).SortByDescending(c => c.Fecha).ToListAsync();
            var reservas = (await _db.Reservas.Find(Builders<Reserva>.Filter.In(r => r.Id, compras.Select(c => c.ReservaId)))
                .ToListAsync()).ToDictionary(r => r.Id);
            var pagos = await _db.Pagos.Find(Builders<Pago>.Filter.In(p => p.CompraId, compras.Select(c => c.Id))).ToListAsync();

            ViewBag.Reservas = reservas;
            ViewBag.Pagos = pagos;
            return View(compras);
        }

        private async Task<Pago> ArmarPagoAsync(Reserva reserva)
        {
            var info = await _servicio.ObtenerResultadoAsync(reserva.VueloId);
            ViewBag.CodigoReserva = reserva.Codigo;
            ViewBag.Total = reserva.Total;
            ViewBag.Ruta = info == null ? "" : $"{info.Origen.Ciudad} - {info.Destino.Ciudad}, {info.Fecha:dd/MM/yyyy} {info.HoraSalida}";
            return new Pago { ReservaId = reserva.Id };
        }

        private static bool VencimientoValido(string valor)
        {
            var partes = valor.Split('/');
            if (partes.Length != 2 || !int.TryParse(partes[0], out var mes) || !int.TryParse(partes[1], out var anio)) return false;
            if (mes < 1 || mes > 12) return false;
            var fin = new DateTime(2000 + anio, mes, 1).AddMonths(1);
            return fin > DateTime.Now;
        }

        private static bool LuhnValido(string numero)
        {
            int suma = 0;
            bool doble = false;
            for (int i = numero.Length - 1; i >= 0; i--)
            {
                if (!char.IsDigit(numero[i])) return false;
                int d = numero[i] - '0';
                if (doble) { d *= 2; if (d > 9) d -= 9; }
                suma += d;
                doble = !doble;
            }
            return numero.Length >= 13 && suma % 10 == 0;
        }
    }
}
