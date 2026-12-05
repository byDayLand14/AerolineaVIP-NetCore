using AerolineaVIP.Models;
using MongoDB.Driver;

namespace AerolineaVIP.Data
{
    public class AerolineaMongoContext
    {
        public IMongoCollection<Aeropuerto> Aeropuertos { get; }
        public IMongoCollection<Ruta> Rutas { get; }
        public IMongoCollection<Aeronave> Aeronaves { get; }
        public IMongoCollection<Vuelo> Vuelos { get; }
        public IMongoCollection<Itinerario> Itinerarios { get; }
        public IMongoCollection<Pasajero> Pasajeros { get; }
        public IMongoCollection<Reserva> Reservas { get; }
        public IMongoCollection<ReservaPasajeroVuelo> Asignaciones { get; }
        public IMongoCollection<Compra> Compras { get; }
        public IMongoCollection<Pago> Pagos { get; }
        public IMongoCollection<CheckIn> CheckIns { get; }
        public IMongoCollection<Comprobante> Comprobantes { get; }

        public AerolineaMongoContext(IMongoDatabase database)
        {
            Aeropuertos = database.GetCollection<Aeropuerto>("aeropuertos");
            Rutas = database.GetCollection<Ruta>("rutas");
            Aeronaves = database.GetCollection<Aeronave>("aeronaves");
            Vuelos = database.GetCollection<Vuelo>("vuelos");
            Itinerarios = database.GetCollection<Itinerario>("itinerarios");
            Pasajeros = database.GetCollection<Pasajero>("pasajeros");
            Reservas = database.GetCollection<Reserva>("reservas");
            Asignaciones = database.GetCollection<ReservaPasajeroVuelo>("reservaPasajeroVuelo");
            Compras = database.GetCollection<Compra>("compras");
            Pagos = database.GetCollection<Pago>("pagos");
            CheckIns = database.GetCollection<CheckIn>("checkIn");
            Comprobantes = database.GetCollection<Comprobante>("comprobantes");
        }
    }
}
