using AerolineaVIP.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AerolineaVIP.Data
{
    public class MongoInicializador
    {
        private readonly AerolineaMongoContext _db;
        private readonly ReglasNegocio _reglas;

        public MongoInicializador(AerolineaMongoContext db, IOptions<ReglasNegocio> reglas)
        {
            _db = db;
            _reglas = reglas.Value;
        }

        public async Task InicializarAsync()
        {
            await CrearIndicesAsync();
            await CargarCatalogoAsync();
            await GenerarVuelosAsync();
        }

        private async Task CrearIndicesAsync()
        {
            await _db.Vuelos.Indexes.CreateOneAsync(new CreateIndexModel<Vuelo>(
                Builders<Vuelo>.IndexKeys.Ascending(v => v.Fecha).Ascending(v => v.RutaId)));
            await _db.Vuelos.Indexes.CreateOneAsync(new CreateIndexModel<Vuelo>(
                Builders<Vuelo>.IndexKeys.Ascending(v => v.AeronaveId).Ascending(v => v.Fecha)));
            await _db.Reservas.Indexes.CreateOneAsync(new CreateIndexModel<Reserva>(
                Builders<Reserva>.IndexKeys.Ascending(r => r.VueloId).Ascending(r => r.TitularId)));
            await _db.Asignaciones.Indexes.CreateOneAsync(new CreateIndexModel<ReservaPasajeroVuelo>(
                Builders<ReservaPasajeroVuelo>.IndexKeys.Ascending(a => a.VueloId).Ascending(a => a.Asiento),
                new CreateIndexOptions { Unique = true }));
            await _db.CheckIns.Indexes.CreateOneAsync(new CreateIndexModel<CheckIn>(
                Builders<CheckIn>.IndexKeys.Ascending(c => c.AsignacionId),
                new CreateIndexOptions { Unique = true }));
            await _db.Pagos.Indexes.CreateOneAsync(new CreateIndexModel<Pago>(
                Builders<Pago>.IndexKeys.Ascending(p => p.CompraId).Ascending(p => p.Estado)));
            await _db.Aeropuertos.Indexes.CreateOneAsync(new CreateIndexModel<Aeropuerto>(
                Builders<Aeropuerto>.IndexKeys.Ascending(a => a.Codigo), new CreateIndexOptions { Unique = true }));
            await _db.Aeronaves.Indexes.CreateOneAsync(new CreateIndexModel<Aeronave>(
                Builders<Aeronave>.IndexKeys.Ascending(a => a.Matricula), new CreateIndexOptions { Unique = true }));
            await _db.Pasajeros.Indexes.CreateOneAsync(new CreateIndexModel<Pasajero>(
                Builders<Pasajero>.IndexKeys.Ascending(p => p.Identificacion), new CreateIndexOptions { Unique = true }));
        }

        private async Task CargarCatalogoAsync()
        {
            if (!await _db.Aeropuertos.Find(Builders<Aeropuerto>.Filter.Empty).AnyAsync())
            {
                await _db.Aeropuertos.InsertManyAsync(new[]
                {
                    new Aeropuerto { Codigo = "UIO", Nombre = "Aeropuerto Internacional Mariscal Sucre", Ciudad = "Quito", Pais = "Ecuador" },
                    new Aeropuerto { Codigo = "GYE", Nombre = "Aeropuerto Internacional Jose Joaquin de Olmedo", Ciudad = "Guayaquil", Pais = "Ecuador" },
                    new Aeropuerto { Codigo = "MEC", Nombre = "Aeropuerto Internacional Eloy Alfaro", Ciudad = "Manta", Pais = "Ecuador" },
                    new Aeropuerto { Codigo = "GPS", Nombre = "Galapagos (supuesto DP-01)", Ciudad = "Galapagos", Pais = "Ecuador" }
                });
            }

            if (!await _db.Aeronaves.Find(Builders<Aeronave>.Filter.Empty).AnyAsync())
            {
                await _db.Aeronaves.InsertManyAsync(new[]
                {
                    new Aeronave { Matricula = "HC-VIP1", Modelo = "Embraer Phenom 300E", Capacidad = 7, Estado = Estados.AeronaveDisponible },
                    new Aeronave { Matricula = "HC-VIP2", Modelo = "Embraer Phenom 300E", Capacidad = 7, Estado = Estados.AeronaveDisponible },
                    new Aeronave { Matricula = "HC-VIP3", Modelo = "Embraer Phenom 300E", Capacidad = 7, Estado = Estados.AeronaveDisponible }
                });
            }

            if (!await _db.Rutas.Find(Builders<Ruta>.Filter.Empty).AnyAsync())
            {
                var aeropuertos = await _db.Aeropuertos.Find(Builders<Aeropuerto>.Filter.Empty).ToListAsync();
                string Id(string codigo) => aeropuertos.First(a => a.Codigo == codigo).Id;
                Ruta R(string o, string d, string dias, string horas, int min, decimal precio) =>
                    new Ruta { OrigenId = Id(o), DestinoId = Id(d), DiasOperacion = dias, Horarios = horas, DuracionMinutos = min, Precio = precio };

                await _db.Rutas.InsertManyAsync(new[]
                {
                    R("UIO", "GYE", "2,4,6", "09:00,19:00", 60, 450m),   // martes, jueves y sabado
                    R("GYE", "UIO", "2,4,6", "14:00", 60, 450m),
                    R("UIO", "MEC", "1,3,5", "09:00,19:00", 60, 450m),   // lunes, miercoles y viernes
                    R("MEC", "UIO", "1,3,5", "14:00", 60, 450m),
                    R("UIO", "GYE", "7", "09:00", 60, 450m),             // domingo: itinerario Quito-Galapagos (4 tramos)
                    R("GYE", "GPS", "7", "11:00", 120, 650m),
                    R("GPS", "GYE", "7", "15:00", 120, 650m),
                    R("GYE", "UIO", "7", "18:00", 60, 450m)
                });
            }
        }

        private async Task GenerarVuelosAsync()
        {
            if (await _db.Vuelos.Find(Builders<Vuelo>.Filter.Empty).AnyAsync()) return;

            var rutas = await _db.Rutas.Find(r => r.Activa).ToListAsync();
            var aeronaves = await _db.Aeronaves.Find(a => a.Estado == Estados.AeronaveDisponible).ToListAsync();
            if (rutas.Count == 0 || aeronaves.Count == 0) return;

            var ocupacion = new List<(string AeronaveId, DateTime Inicio, DateTime Fin)>();
            var nuevos = new List<Vuelo>();

            for (int d = 0; d < _reglas.DiasVuelosIniciales; d++)
            {
                var fecha = DateTime.SpecifyKind(DateTime.Today.AddDays(d), DateTimeKind.Utc);
                int diaIso = fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

                foreach (var ruta in rutas)
                {
                    if (!ruta.DiasOperacion.Split(',').Contains(diaIso.ToString())) continue;

                    foreach (var hora in ruta.Horarios.Split(','))
                    {
                        var inicio = fecha.Date + TimeSpan.Parse(hora);
                        var fin = inicio.AddMinutes(ruta.DuracionMinutos);

                        var libre = aeronaves.FirstOrDefault(a => !ocupacion.Any(o =>
                            o.AeronaveId == a.Id && inicio < o.Fin && fin > o.Inicio));
                        if (libre == null) continue;

                        ocupacion.Add((libre.Id, inicio, fin));
                        nuevos.Add(new Vuelo
                        {
                            Fecha = fecha,
                            RutaId = ruta.Id,
                            AeronaveId = libre.Id,
                            HoraSalida = hora,
                            HoraLlegada = fin.ToString("HH:mm"),
                            Estado = Estados.VueloProgramado
                        });
                    }
                }
            }

            if (nuevos.Count == 0) return;
            await _db.Vuelos.InsertManyAsync(nuevos);

            var itinerarios = nuevos.Select(v =>
            {
                var ruta = rutas.First(r => r.Id == v.RutaId);
                return new Itinerario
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
                };
            }).ToList();
            foreach (var dia in nuevos.Where(v => v.Fecha.DayOfWeek == DayOfWeek.Sunday).GroupBy(v => v.Fecha))
            {
                var tramos = dia.OrderBy(v => v.HoraSalida).ToList();
                if (tramos.Count != 4) continue;
                var primero = itinerarios.First(i => i.VueloId == tramos[0].Id);
                primero.Tramos = tramos.Select(v =>
                {
                    var ruta = rutas.First(r => r.Id == v.RutaId);
                    return new TramoItinerario { AeropuertoSalidaId = ruta.OrigenId, AeropuertoLlegadaId = ruta.DestinoId, HoraSalida = v.HoraSalida, HoraLlegada = v.HoraLlegada };
                }).ToList();
            }
            await _db.Itinerarios.InsertManyAsync(itinerarios);
        }
    }
}
