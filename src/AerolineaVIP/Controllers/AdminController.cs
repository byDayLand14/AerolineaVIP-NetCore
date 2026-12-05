using AerolineaVIP.Data;
using AerolineaVIP.Models;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    [Authorize(Roles = RolesApp.Gestores)]
    public class AdminController : Controller
    {
        private readonly AerolineaMongoContext _db;
        private readonly ServicioOperaciones _servicio;

        public AdminController(AerolineaMongoContext db, ServicioOperaciones servicio)
        {
            _db = db;
            _servicio = servicio;
        }

        public async Task<IActionResult> Panel()
        {
            await _servicio.LiberarReservasVencidasAsync();
            var hoy = ServicioOperaciones.SoloFecha(DateTime.Today);
            var vuelos = await _db.Vuelos.Find(v => v.Fecha >= hoy && v.Estado == Estados.VueloProgramado).SortBy(v => v.Fecha).Limit(8).ToListAsync();
            var aeronaves = await _db.Aeronaves.Find(_ => true).ToListAsync();
            var pagadas = await _db.Reservas.Find(r => r.Estado == Estados.ReservaPagada).ToListAsync();
            var compras = await _db.Compras.Find(c => c.Estado == "Pagada").SortByDescending(c => c.Fecha).ToListAsync();
            var inicioHoy = DateTime.Today;

            ViewBag.VuelosProgramados = (int)await _db.Vuelos.CountDocumentsAsync(v => v.Fecha >= hoy && v.Estado == Estados.VueloProgramado);
            ViewBag.AeronavesTotales = aeronaves.Count;
            ViewBag.AeronavesDisponibles = aeronaves.Count(a => a.Estado == Estados.AeronaveDisponible);
            ViewBag.ReservasActivas = (int)await _db.Reservas.CountDocumentsAsync(r => r.Estado == Estados.ReservaPendiente);
            ViewBag.ReservasPagadas = pagadas.Count;
            ViewBag.Ventas = compras.Sum(c => c.Total);
            ViewBag.CheckInsHoy = (int)await _db.CheckIns.CountDocumentsAsync(c => c.Fecha >= inicioHoy);
            var ocupacion = new List<(string Descripcion, int Ocupados, int Capacidad)>();

            foreach (var v in vuelos)
            {
                var info = await _servicio.ObtenerResultadoAsync(v.Id);
                if (info == null) continue;
                ocupacion.Add(($"{info.Origen.Codigo}-{info.Destino.Codigo} {v.Fecha:dd/MM} {v.HoraSalida}",
                    _servicio.Reglas.CapacidadMaxima - info.Disponibles, _servicio.Reglas.CapacidadMaxima));
            }
            ViewBag.Ocupacion = ocupacion;
            return View(compras.Take(5).ToList());
        }

        public async Task<IActionResult> Reservas(string? estado)
        {
            await _servicio.LiberarReservasVencidasAsync();
            var filtro = string.IsNullOrEmpty(estado)
                ? Builders<Reserva>.Filter.Empty
                : Builders<Reserva>.Filter.Eq(r => r.Estado, estado);
            var reservas = await _db.Reservas.Find(filtro).SortByDescending(r => r.FechaCreacion).Limit(200).ToListAsync();
            ViewBag.Estado = estado;
            return View(await _servicio.ArmarFilasAsync(reservas));
        }

        public async Task<IActionResult> Reportes()
        {
            var compras = await _db.Compras.Find(c => c.Estado == "Pagada").ToListAsync();
            var reservas = await _db.Reservas.Find(_ => true).ToListAsync();
            ViewBag.PorEstado = reservas.GroupBy(r => r.Estado).Select(g => (g.Key, g.Count())).OrderBy(x => x.Key).ToList();
            ViewBag.PorDia = compras.GroupBy(c => c.Fecha.Date).OrderByDescending(g => g.Key).Take(14)
                .Select(g => (g.Key, g.Count(), g.Sum(c => c.Total))).ToList();
            ViewBag.Total = compras.Sum(c => c.Total);
            return View();
        }
    }
}
