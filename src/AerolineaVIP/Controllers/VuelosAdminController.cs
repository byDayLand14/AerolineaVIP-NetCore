using AerolineaVIP.Data;
using AerolineaVIP.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    public class VuelosAdminController : CrudMongoController<Vuelo>
    {
        public VuelosAdminController(AerolineaMongoContext db) : base(db) { }

        protected override IMongoCollection<Vuelo> Coleccion => Db.Vuelos;

        protected override async Task PrepararAsync()
        {
            var aeropuertos = (await Db.Aeropuertos.Find(Builders<Aeropuerto>.Filter.Empty).ToListAsync()).ToDictionary(a => a.Id);
            var rutas = await Db.Rutas.Find(Builders<Ruta>.Filter.Empty).ToListAsync();
            var aeronaves = await Db.Aeronaves.Find(Builders<Aeronave>.Filter.Empty).ToListAsync();

            string NombreRuta(Ruta r) =>
                $"{(aeropuertos.TryGetValue(r.OrigenId, out var o) ? o.Codigo : "?")} > {(aeropuertos.TryGetValue(r.DestinoId, out var d) ? d.Codigo : "?")}  ({r.Horarios})";

            ViewBag.Rutas = new SelectList(rutas.Select(r => new { r.Id, Texto = NombreRuta(r) }), "Id", "Texto");
            ViewBag.RutaNombres = rutas.ToDictionary(r => r.Id, r => NombreRuta(r));
            ViewBag.Aeronaves = new SelectList(aeronaves.Select(a => new { a.Id, Texto = $"{a.Matricula} ({a.Estado})" }), "Id", "Texto");
            ViewBag.AeronaveNombres = aeronaves.ToDictionary(a => a.Id, a => a.Matricula);
            ViewBag.EstadosVuelo = new SelectList(new[] { Estados.VueloProgramado, Estados.VueloCancelado, Estados.VueloCompletado });
        }

        protected override void LimpiarModelState()
        {
            ModelState.Remove("HoraLlegada");
        }

        protected override async Task<List<string>> ValidarAsync(Vuelo v, bool esNuevo)
        {
            var errores = new List<string>();

            var ruta = await Db.Rutas.Find(r => r.Id == v.RutaId).FirstOrDefaultAsync();
            if (ruta == null) { errores.Add("La ruta seleccionada no existe."); return errores; }
            if (!ruta.Activa) errores.Add("La ruta seleccionada no esta activa.");

            var fecha = ServicioOperaciones_Fecha(v.Fecha);
            if (esNuevo && fecha < ServicioFecha.Hoy()) errores.Add("No se puede programar un vuelo en una fecha pasada.");

            int diaIso = fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;
            if (!ruta.DiasOperacion.Split(',').Contains(diaIso.ToString()))
                errores.Add("La ruta no opera ese dia de la semana segun su frecuencia autorizada.");

            if (!ruta.Horarios.Split(',').Contains(v.HoraSalida))
                errores.Add($"La hora de salida debe ser uno de los horarios de la ruta: {ruta.Horarios}.");

            var aeronave = await Db.Aeronaves.Find(a => a.Id == v.AeronaveId).FirstOrDefaultAsync();
            if (aeronave == null) { errores.Add("La aeronave seleccionada no existe."); return errores; }

            if (v.Estado == Estados.VueloProgramado)
            {
                // aeronave no disponible.
                if (aeronave.Estado != Estados.AeronaveDisponible)
                    errores.Add("La aeronave seleccionada no esta disponible (mantenimiento).");

                // sin solapamiento horario de la misma aeronave.
                var inicio = fecha + TimeSpan.Parse(v.HoraSalida);
                var fin = inicio.AddMinutes(ruta.DuracionMinutos);
                var delDia = await Db.Vuelos.Find(x => x.AeronaveId == v.AeronaveId && x.Fecha == fecha
                    && x.Estado != Estados.VueloCancelado && x.Id != v.Id).ToListAsync();
                foreach (var otro in delDia)
                {
                    var rutaOtro = await Db.Rutas.Find(r => r.Id == otro.RutaId).FirstOrDefaultAsync();
                    var duracion = rutaOtro?.DuracionMinutos ?? 60;
                    var inicioOtro = otro.Fecha.Date + TimeSpan.Parse(otro.HoraSalida);
                    var finOtro = inicioOtro.AddMinutes(duracion);
                    if (inicio < finOtro && fin > inicioOtro)
                    {
                        errores.Add($"La aeronave ya tiene un vuelo asignado en ese horario ({otro.HoraSalida}).");
                        break;
                    }
                }
            }
            return errores;
        }

        private static DateTime ServicioOperaciones_Fecha(DateTime f) => DateTime.SpecifyKind(f.Date, DateTimeKind.Utc);

        protected override async Task AntesDeGuardarAsync(Vuelo v, bool esNuevo)
        {
            v.Fecha = ServicioOperaciones_Fecha(v.Fecha);
            var ruta = await Db.Rutas.Find(r => r.Id == v.RutaId).FirstAsync();
            v.HoraLlegada = (v.Fecha + TimeSpan.Parse(v.HoraSalida)).AddMinutes(ruta.DuracionMinutos).ToString("HH:mm");
        }

        protected override async Task DespuesDeGuardarAsync(Vuelo v, bool esNuevo)
        {
            var ruta = await Db.Rutas.Find(r => r.Id == v.RutaId).FirstAsync();
            await Db.Itinerarios.DeleteManyAsync(i => i.VueloId == v.Id);
            await Db.Itinerarios.InsertOneAsync(new Itinerario
            {
                VueloId = v.Id,
                Tramos = new List<TramoItinerario>
                {
                    new TramoItinerario
                    {
                        AeropuertoSalidaId = ruta.OrigenId,
                        AeropuertoLlegadaId = ruta.DestinoId,
                        HoraSalida = v.HoraSalida,
                        HoraLlegada = v.HoraLlegada
                    }
                }
            });
        }

        protected override async Task<string?> MotivoNoEliminarAsync(Vuelo v)
        {
            var conReservas = await Db.Reservas.Find(r => r.VueloId == v.Id
                && (r.Estado == Estados.ReservaPendiente || r.Estado == Estados.ReservaPagada)).AnyAsync();
            return conReservas ? "No se puede eliminar: el vuelo tiene reservas activas. Cancelelo en su lugar." : null;
        }

        protected override async Task DespuesDeEliminarAsync(Vuelo v)
        {
            await Db.Itinerarios.DeleteManyAsync(i => i.VueloId == v.Id);
        }
    }
}
