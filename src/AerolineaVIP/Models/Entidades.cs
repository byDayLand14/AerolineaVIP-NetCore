using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP.Models
{
    public interface IEntidadMongo
    {
        string Id { get; set; }
    }

    [BsonIgnoreExtraElements]
    public partial class Aeropuerto : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;

        public string Codigo { get; set; } = default!;

        public string Nombre { get; set; } = default!;

        public string Ciudad { get; set; } = default!;

        public string Pais { get; set; } = "Ecuador";
    }

    [BsonIgnoreExtraElements]
    public partial class Aeronave : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;

        public string Matricula { get; set; } = default!;

        public string Modelo { get; set; } = "Embraer Phenom 300E";

        public int Capacidad { get; set; } = 7;

        public string Estado { get; set; } = Estados.AeronaveDisponible;
    }

    [BsonIgnoreExtraElements]
    public partial class Ruta : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;

        [BsonRepresentation(BsonType.ObjectId)]
        public string OrigenId { get; set; } = default!;

        [BsonRepresentation(BsonType.ObjectId)]
        public string DestinoId { get; set; } = default!;

        public string DiasOperacion { get; set; } = "1,2,3,4,5,6";

        public string Horarios { get; set; } = "09:00,19:00";

        public int DuracionMinutos { get; set; } = 60;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Precio { get; set; } = 150m;

        public bool Activa { get; set; } = true;
    }

    [BsonIgnoreExtraElements]
    public partial class Vuelo : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime Fecha { get; set; } = DateTime.Today;

        [BsonRepresentation(BsonType.ObjectId)]
        public string RutaId { get; set; } = default!;

        [BsonRepresentation(BsonType.ObjectId)]
        public string AeronaveId { get; set; } = default!;

        public string HoraSalida { get; set; } = default!;

        public string HoraLlegada { get; set; } = "";

        public string Estado { get; set; } = Estados.VueloProgramado;

        [BsonIgnore]
        public DateTime Salida => Fecha.Date + TimeSpan.Parse(HoraSalida);

        [BsonIgnore, BindNever, ValidateNever]
        public Ruta Ruta { get; set; } = default!;
        [BsonIgnore, BindNever, ValidateNever]
        public Aeropuerto Origen { get; set; } = default!;
        [BsonIgnore, BindNever, ValidateNever]
        public Aeropuerto Destino { get; set; } = default!;
        [BsonIgnore, BindNever, ValidateNever]
        public Aeronave? Aeronave { get; set; }
        [BsonIgnore, BindNever, ValidateNever]
        public int Disponibles { get; set; }
        [BsonIgnore, BindNever, ValidateNever]
        public HashSet<string> Ocupados { get; set; } = new();
    }

    [BsonIgnoreExtraElements]
    public class TramoItinerario
    {
        [BsonRepresentation(BsonType.ObjectId)]
        public string AeropuertoSalidaId { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string AeropuertoLlegadaId { get; set; } = default!;
        public string HoraSalida { get; set; } = default!;
        public string HoraLlegada { get; set; } = default!;
    }

    [BsonIgnoreExtraElements]
    public class Itinerario : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string VueloId { get; set; } = default!;
        public List<TramoItinerario> Tramos { get; set; } = new();
    }

    [BsonIgnoreExtraElements]
    public partial class Pasajero : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        [ValidateNever]
        public string Id { get; set; } = default!;

        public string Nombres { get; set; } = default!;

        public string Apellidos { get; set; } = default!;

        public string Identificacion { get; set; } = default!;

        public string Correo { get; set; } = default!;

        public string? Telefono { get; set; }

        [BsonIgnore]
        public string? Asiento { get; set; }

        [Display(Name = "Nombre completo")]
        [BsonIgnore]
        public string NombreCompleto => $"{Nombres} {Apellidos}";
    }

    [BsonIgnoreExtraElements]
    public partial class Reserva : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;
        public string Codigo { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string VueloId { get; set; } = default!;
        public string TitularId { get; set; } = default!;
        public string Estado { get; set; } = Estados.ReservaPendiente;
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime FechaExpiracion { get; set; }
        public int CantidadPasajeros { get; set; }
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Total { get; set; }
        public string? MotivoCancelacion { get; set; }

        [BsonIgnore, BindNever, ValidateNever]
        public Vuelo? Info { get; set; }
        [BsonIgnore, BindNever, ValidateNever]
        public List<Pasajero> Pasajeros { get; set; } = new();
        [BsonIgnore, BindNever, ValidateNever]
        public List<(ReservaPasajeroVuelo Asignacion, Pasajero? Pasajero, bool CheckInHecho)> Asientos { get; set; } = new();
        [BsonIgnore, BindNever, ValidateNever]
        public bool PuedeCancelar { get; set; }
        [BsonIgnore, BindNever, ValidateNever]
        public bool PuedePagar { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class ReservaPasajeroVuelo : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string ReservaId { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string VueloId { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string PasajeroId { get; set; } = default!;
        public string Asiento { get; set; } = default!;
        public string Estado { get; set; } = "Activo";
    }

    [BsonIgnoreExtraElements]
    public class Compra : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string ReservaId { get; set; } = default!;
        public string UsuarioId { get; set; } = default!;
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Total { get; set; }
        public string Estado { get; set; } = "Pendiente";
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime Fecha { get; set; } = DateTime.Now;
    }

    [BsonIgnoreExtraElements]
    public partial class Pago : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        [ValidateNever]
        public string Id { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        [ValidateNever]
        public string CompraId { get; set; } = default!;
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Monto { get; set; }
        [ValidateNever]
        public string Estado { get; set; } = default!;
        public string Metodo { get; set; } = "Tarjeta (simulado)";
        public string UltimosDigitos { get; set; } = "";
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime Fecha { get; set; } = DateTime.Now;
        [BsonIgnore]
        public string ReservaId { get; set; } = "";

        [BsonIgnore]
        public string Titular { get; set; } = "";

        [BsonIgnore]
        public string NumeroTarjeta { get; set; } = "";

        [BsonIgnore]
        public string Vencimiento { get; set; } = "";

        [BsonIgnore]
        public string Cvv { get; set; } = "";
    }

    [BsonIgnoreExtraElements]
    public class CheckIn : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string AsignacionId { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string ReservaId { get; set; } = default!;
        public string Estado { get; set; } = "Realizado";
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime Fecha { get; set; } = DateTime.Now;
        public string RealizadoPor { get; set; } = "";
    }

    [BsonIgnoreExtraElements]
    public class Comprobante : IEntidadMongo
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;
        public string Numero { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string CompraId { get; set; } = default!;
        [BsonRepresentation(BsonType.ObjectId)]
        public string ReservaId { get; set; } = default!;
        public string UsuarioId { get; set; } = default!;
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Total { get; set; }
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime Fecha { get; set; } = DateTime.Now;
        public string Detalle { get; set; } = "";
    }
}
