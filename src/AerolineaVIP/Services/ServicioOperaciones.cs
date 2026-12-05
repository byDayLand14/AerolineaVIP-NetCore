using AerolineaVIP.Data;
using AerolineaVIP.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AerolineaVIP.Services
{
    public class ServicioOperaciones
    {
        private readonly AerolineaMongoContext _db;
        private readonly ReglasNegocio _reglas;

        public ServicioOperaciones(AerolineaMongoContext db, IOptions<ReglasNegocio> reglas)
        {
            _db = db;
            _reglas = reglas.Value;
        }

        public ReglasNegocio Reglas => _reglas;


        public static DateTime SoloFecha(DateTime fecha) => DateTime.SpecifyKind(fecha.Date, DateTimeKind.Utc);

        public async Task<List<Aeropuerto>> ListarAeropuertosAsync() =>
            await _db.Aeropuertos.Find(Builders<Aeropuerto>.Filter.Empty).SortBy(a => a.Ciudad).ToListAsync();

        public async Task<HashSet<string>> AsientosOcupadosAsync(string vueloId)
        {
            var lista = await _db.Asignaciones.Find(a => a.VueloId == vueloId).ToListAsync();
            return lista.Select(a => a.Asiento).ToHashSet();
        }

        public async Task<List<Vuelo>> ArmarResultadosAsync(IEnumerable<Vuelo> vuelos)
        {
            var aeropuertos = (await ListarAeropuertosAsync()).ToDictionary(a => a.Id);
            var rutas = (await _db.Rutas.Find(Builders<Ruta>.Filter.Empty).ToListAsync()).ToDictionary(r => r.Id);
            var aeronaves = (await _db.Aeronaves.Find(Builders<Aeronave>.Filter.Empty).ToListAsync()).ToDictionary(a => a.Id);

            var resultado = new List<Vuelo>();
            foreach (var v in vuelos)
            {
                if (!rutas.TryGetValue(v.RutaId, out var ruta)) continue;
                if (!aeropuertos.TryGetValue(ruta.OrigenId, out var origen)) continue;
                if (!aeropuertos.TryGetValue(ruta.DestinoId, out var destino)) continue;
                aeronaves.TryGetValue(v.AeronaveId, out var aeronave);

                var ocupados = await AsientosOcupadosAsync(v.Id);
                var capacidad = Math.Min(aeronave?.Capacidad ?? _reglas.CapacidadMaxima, _reglas.CapacidadMaxima);

                v.Ruta = ruta;
                v.Origen = origen;
                v.Destino = destino;
                v.Aeronave = aeronave;
                v.Ocupados = ocupados;
                v.Disponibles = Math.Max(0, capacidad - ocupados.Count);
                resultado.Add(v);
            }
            return resultado;
        }

        public async Task<Vuelo?> ObtenerResultadoAsync(string vueloId)
        {
            if (!MongoDB.Bson.ObjectId.TryParse(vueloId, out _)) return null;
            var vuelo = await _db.Vuelos.Find(v => v.Id == vueloId).FirstOrDefaultAsync();
            if (vuelo == null) return null;
            return (await ArmarResultadosAsync(new[] { vuelo })).FirstOrDefault();
        }

        public async Task<List<Vuelo>> BuscarAsync(string? origenId, string? destinoId, DateTime? fecha)
        {
            await LiberarReservasVencidasAsync();

            var rutasFiltro = Builders<Ruta>.Filter.Eq(r => r.Activa, true);
            if (!string.IsNullOrEmpty(origenId)) rutasFiltro &= Builders<Ruta>.Filter.Eq(r => r.OrigenId, origenId);
            if (!string.IsNullOrEmpty(destinoId)) rutasFiltro &= Builders<Ruta>.Filter.Eq(r => r.DestinoId, destinoId);
            var rutaIds = (await _db.Rutas.Find(rutasFiltro).ToListAsync()).Select(r => r.Id).ToList();
            if (rutaIds.Count == 0) return new List<Vuelo>();

            var filtro = Builders<Vuelo>.Filter.In(v => v.RutaId, rutaIds)
                       & Builders<Vuelo>.Filter.Eq(v => v.Estado, Estados.VueloProgramado);

            if (fecha.HasValue)
                filtro &= Builders<Vuelo>.Filter.Eq(v => v.Fecha, SoloFecha(fecha.Value));
            else
                filtro &= Builders<Vuelo>.Filter.Gte(v => v.Fecha, SoloFecha(DateTime.Today));

            var vuelos = await _db.Vuelos.Find(filtro).SortBy(v => v.Fecha).ThenBy(v => v.HoraSalida).Limit(60).ToListAsync();
            // solo vuelos futuros
            vuelos = vuelos.Where(v => v.Salida > DateTime.Now).ToList();
            return await ArmarResultadosAsync(vuelos);
        }


        public async Task LiberarReservasVencidasAsync()
        {
            var vencidas = await _db.Reservas
                .Find(r => r.Estado == Estados.ReservaPendiente && r.FechaExpiracion < DateTime.Now)
                .ToListAsync();

            foreach (var reserva in vencidas)
            {
                await _db.Reservas.UpdateOneAsync(r => r.Id == reserva.Id,
                    Builders<Reserva>.Update.Set(r => r.Estado, Estados.ReservaExpirada));
                await _db.Asignaciones.DeleteManyAsync(a => a.ReservaId == reserva.Id);
            }
        }

        public async Task<(string? Error, Reserva? Reserva)> CrearReservaAsync(
            string vueloId, string titularId, IList<Pasajero> pasajeros)
        {
            var info = await ObtenerResultadoAsync(vueloId);
            if (info == null) return ("El vuelo seleccionado ya no existe.", null);
            if (info.Estado != Estados.VueloProgramado || info.Salida <= DateTime.Now)
                return ("El vuelo ya no esta disponible para reservas.", null);

            if (pasajeros.Count == 0) return ("Seleccione al menos un asiento.", null);
            if (pasajeros.Count > _reglas.CapacidadMaxima)
                return ($"Un vuelo admite como maximo {_reglas.CapacidadMaxima} pasajeros.", null);

            var validos = _reglas.Asientos;
            if (pasajeros.Any(p => !validos.Contains(p.Asiento!)) || pasajeros.Select(p => p.Asiento!).Distinct().Count() != pasajeros.Count)
                return ("La seleccion de asientos no es valida.", null);

            var ids = pasajeros.Select(p => p.Identificacion.Trim().ToUpperInvariant()).ToList();
            if (ids.Distinct().Count() != ids.Count)
                return ("No puede registrar al mismo pasajero en dos asientos del mismo vuelo.", null);

            // una sola reserva activa por titular y vuelo.
            var yaReservo = await _db.Reservas.Find(r => r.VueloId == vueloId && r.TitularId == titularId
                && (r.Estado == Estados.ReservaPendiente || r.Estado == Estados.ReservaPagada)).AnyAsync();
            if (yaReservo)
                return ("Ya tiene una reserva activa para este vuelo. Consulte 'Mis reservas'.", null);

            // Primera verificacion de disponibilidad.
            var ocupados = await AsientosOcupadosAsync(vueloId);
            if (pasajeros.Any(p => ocupados.Contains(p.Asiento!)))
                return ("Alguno de los asientos elegidos ya no esta disponible. Elija otros.", null);
            if (ocupados.Count + pasajeros.Count > _reglas.CapacidadMaxima)
                return ($"El vuelo solo admite {_reglas.CapacidadMaxima} pasajeros.", null);

            var asignadas = await _db.Asignaciones.Find(a => a.VueloId == vueloId).ToListAsync();
            if (asignadas.Count > 0)
            {
                var pasajerosAsignados = await _db.Pasajeros
                    .Find(Builders<Pasajero>.Filter.In(p => p.Id, asignadas.Select(a => a.PasajeroId)))
                    .ToListAsync();
                if (pasajerosAsignados.Any(p => ids.Contains(p.Identificacion.ToUpperInvariant())))
                    return ("Uno de los pasajeros ya tiene un asiento en este vuelo.", null);
            }

            // Pasajeros: se reutilizan por identificacion.
            var pasajerosDoc = new List<Pasajero>();
            foreach (var p in pasajeros)
            {
                var identificacion = p.Identificacion.Trim().ToUpperInvariant();
                var existente = await _db.Pasajeros.Find(x => x.Identificacion == identificacion).FirstOrDefaultAsync();
                if (existente == null)
                {
                    existente = new Pasajero
                    {
                        Nombres = p.Nombres.Trim(),
                        Apellidos = p.Apellidos.Trim(),
                        Identificacion = identificacion,
                        Correo = p.Correo.Trim(),
                        Telefono = p.Telefono
                    };
                    try
                    {
                        await _db.Pasajeros.InsertOneAsync(existente);
                    }
                    catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
                    {
                        existente = await _db.Pasajeros.Find(x => x.Identificacion == identificacion).FirstAsync();
                    }
                }
                pasajerosDoc.Add(existente);
            }

            var reserva = new Reserva
            {
                Codigo = "AV-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
                VueloId = vueloId,
                TitularId = titularId,
                Estado = Estados.ReservaPendiente,
                FechaCreacion = DateTime.Now,
                FechaExpiracion = DateTime.Now.AddHours(_reglas.HorasRetencionReserva),
                CantidadPasajeros = pasajeros.Count,
                Total = info.Ruta.Precio * pasajeros.Count
            };
            await _db.Reservas.InsertOneAsync(reserva);

            var creadas = new List<string>();
            try
            {
                for (int i = 0; i < pasajeros.Count; i++)
                {
                    var asignacion = new ReservaPasajeroVuelo
                    {
                        ReservaId = reserva.Id,
                        VueloId = vueloId,
                        PasajeroId = pasajerosDoc[i].Id,
                        Asiento = pasajeros[i].Asiento
                    };
                    await _db.Asignaciones.InsertOneAsync(asignacion);
                    creadas.Add(asignacion.Id);
                }
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                if (creadas.Count > 0) await _db.Asignaciones.DeleteManyAsync(a => creadas.Contains(a.Id));
                await _db.Reservas.DeleteOneAsync(r => r.Id == reserva.Id);
                return ("Uno de los asientos acaba de ser ocupado por otro cliente. Elija otro asiento.", null);
            }

            return (null, reserva);
        }

        public bool PuedeCancelar(Reserva reserva, Vuelo vuelo)
        {
            if (reserva.Estado == Estados.ReservaPendiente) return true;
            if (reserva.Estado == Estados.ReservaPagada)
                return vuelo.Salida > DateTime.Now.AddHours(_reglas.HorasCancelacionPagada);
            return false;
        }

        public async Task<string?> CancelarReservaAsync(Reserva reserva, string motivo)
        {
            var vuelo = await _db.Vuelos.Find(v => v.Id == reserva.VueloId).FirstOrDefaultAsync();
            if (vuelo == null) return "No se encontro el vuelo de la reserva.";
            if (!PuedeCancelar(reserva, vuelo))
                return $"La reserva no se puede cancelar: las reservas pagadas solo se cancelan con mas de {_reglas.HorasCancelacionPagada} horas de anticipacion.";

            await _db.Reservas.UpdateOneAsync(r => r.Id == reserva.Id,
                Builders<Reserva>.Update.Set(r => r.Estado, Estados.ReservaCancelada).Set(r => r.MotivoCancelacion, motivo));
            await _db.Asignaciones.DeleteManyAsync(a => a.ReservaId == reserva.Id);

            if (reserva.Estado == Estados.ReservaPagada)
            {
                await _db.Compras.UpdateManyAsync(c => c.ReservaId == reserva.Id && c.Estado == "Pagada",
                    Builders<Compra>.Update.Set(c => c.Estado, "Reembolsada"));
            }
            return null;
        }

        public async Task<List<Reserva>> ArmarFilasAsync(IEnumerable<Reserva> reservas)
        {
            var filas = new List<Reserva>();
            foreach (var r in reservas)
            {
                var info = await ObtenerResultadoAsync(r.VueloId);
                if (info == null) continue;

                var asignaciones = await _db.Asignaciones.Find(a => a.ReservaId == r.Id).ToListAsync();
                var fila = r;
                fila.Info = info;
                fila.PuedeCancelar = PuedeCancelar(r, info);
                fila.PuedePagar = r.Estado == Estados.ReservaPendiente && r.FechaExpiracion > DateTime.Now;
                fila.Asientos.Clear();

                foreach (var a in asignaciones.OrderBy(a => a.Asiento))
                {
                    var pasajero = await _db.Pasajeros.Find(p => p.Id == a.PasajeroId).FirstOrDefaultAsync();
                    var hecho = await _db.CheckIns.Find(c => c.AsignacionId == a.Id).AnyAsync();
                    fila.Asientos.Add((a, pasajero, hecho));
                }
                filas.Add(fila);
            }
            return filas;
        }


        public (bool Elegible, string? Motivo) VentanaCheckIn(Vuelo vuelo)
        {
            var ahora = DateTime.Now;
            var apertura = vuelo.Salida.AddHours(-_reglas.HorasAperturaCheckIn);
            var cierre = vuelo.Salida.AddHours(-_reglas.HorasCierreCheckIn);
            if (vuelo.Estado != Estados.VueloProgramado) return (false, "El vuelo no esta programado.");
            if (ahora < apertura) return (false, $"El check-in abre el {apertura:dd/MM/yyyy HH:mm}.");
            if (ahora > cierre) return (false, "El check-in ya cerro para este vuelo.");
            return (true, null);
        }

        public async Task<string?> RealizarCheckInAsync(string asignacionId, string usuario)
        {
            var asignacion = await _db.Asignaciones.Find(a => a.Id == asignacionId).FirstOrDefaultAsync();
            if (asignacion == null) return "No se encontro la asignacion de asiento.";

            var reserva = await _db.Reservas.Find(r => r.Id == asignacion.ReservaId).FirstOrDefaultAsync();
            if (reserva == null || reserva.Estado != Estados.ReservaPagada)
                return "Solo las reservas pagadas pueden hacer check-in.";

            var vuelo = await _db.Vuelos.Find(v => v.Id == asignacion.VueloId).FirstOrDefaultAsync();
            if (vuelo == null) return "No se encontro el vuelo.";

            var (elegible, motivo) = VentanaCheckIn(vuelo);
            if (!elegible) return motivo;

            try
            {
                await _db.CheckIns.InsertOneAsync(new CheckIn
                {
                    AsignacionId = asignacion.Id,
                    ReservaId = reserva.Id,
                    RealizadoPor = usuario
                });
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                return "Este pasajero ya realizo el check-in.";
            }
            return null;
        }


        public async Task<(string? Error, Compra? Compra, Pago? Pago)> ProcesarPagoAsync(Reserva reserva, string usuarioId, Pago datos)
        {
            // no se acepta un segundo pago de una reserva ya pagada.
            if (reserva.Estado == Estados.ReservaPagada) return ("Esta reserva ya fue pagada.", null, null);
            if (reserva.Estado != Estados.ReservaPendiente) return ("La reserva no admite pago en su estado actual.", null, null);
            if (reserva.FechaExpiracion < DateTime.Now) return ("La reserva expiro. Cree una nueva reserva.", null, null);

            var compra = await _db.Compras.Find(c => c.ReservaId == reserva.Id && c.Estado != "Pagada").FirstOrDefaultAsync();
            if (compra == null)
            {
                compra = new Compra { ReservaId = reserva.Id, UsuarioId = usuarioId, Total = reserva.Total, Estado = "Pendiente" };
                await _db.Compras.InsertOneAsync(compra);
            }

            bool aprobado = !datos.NumeroTarjeta.EndsWith("0000");
            var pago = new Pago
            {
                CompraId = compra.Id,
                Monto = compra.Total,
                Estado = aprobado ? Estados.PagoAprobado : Estados.PagoRechazado,
                UltimosDigitos = datos.NumeroTarjeta[^4..]
            };
            await _db.Pagos.InsertOneAsync(pago);

            if (!aprobado)
            {
                await _db.Compras.UpdateOneAsync(c => c.Id == compra.Id, Builders<Compra>.Update.Set(c => c.Estado, "Fallida"));
                return ("El pago fue rechazado. Verifique los datos de la tarjeta e intente nuevamente.", compra, pago);
            }

            await _db.Compras.UpdateOneAsync(c => c.Id == compra.Id, Builders<Compra>.Update.Set(c => c.Estado, "Pagada"));
            await _db.Reservas.UpdateOneAsync(r => r.Id == reserva.Id, Builders<Reserva>.Update.Set(r => r.Estado, Estados.ReservaPagada));

            var info = await ObtenerResultadoAsync(reserva.VueloId);
            var detalle = info == null
                ? $"Reserva {reserva.Codigo}"
                : $"Reserva {reserva.Codigo} - {info.Origen.Ciudad} a {info.Destino.Ciudad} - {info.Fecha:dd/MM/yyyy} {info.HoraSalida} - {reserva.CantidadPasajeros} pasajero(s)";

            await _db.Comprobantes.InsertOneAsync(new Comprobante
            {
                Numero = "CMP-" + DateTime.Now.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant(),
                CompraId = compra.Id,
                ReservaId = reserva.Id,
                UsuarioId = reserva.TitularId,
                Total = compra.Total,
                Detalle = detalle
            });

            compra.Estado = "Pagada";
            return (null, compra, pago);
        }
    }
}
