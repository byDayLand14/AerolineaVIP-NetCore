using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP.Models
{
    [MetadataType(typeof(AeropuertoMetadata))]
    [ModelMetadataType(typeof(AeropuertoMetadata))]
    public partial class Aeropuerto { }

    public class AeropuertoMetadata
    {
        [Required(ErrorMessage = "El codigo IATA es obligatorio."), StringLength(3, MinimumLength = 3, ErrorMessage = "El codigo IATA tiene 3 letras.")]
        [Display(Name = "Codigo IATA")]
        public string Codigo { get; set; } = default!;

        [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(80)]
        public string Nombre { get; set; } = default!;

        [Required(ErrorMessage = "La ciudad es obligatoria."), StringLength(60)]
        public string Ciudad { get; set; } = default!;

        [Required(ErrorMessage = "El pais es obligatorio."), StringLength(60)]
        public string Pais { get; set; } = default!;
    }

    [MetadataType(typeof(AeronaveMetadata))]
    [ModelMetadataType(typeof(AeronaveMetadata))]
    public partial class Aeronave { }

    public class AeronaveMetadata
    {
        [Required(ErrorMessage = "La matricula es obligatoria."), StringLength(15)]
        [Display(Name = "Matricula")]
        public string Matricula { get; set; } = default!;

        [Required(ErrorMessage = "El modelo es obligatorio."), StringLength(60)]
        public string Modelo { get; set; } = default!;

        [Range(1, 7, ErrorMessage = "La capacidad debe estar entre 1 y 7 asientos.")]
        public int Capacidad { get; set; }

        [Required(ErrorMessage = "El estado operativo es obligatorio.")]
        [Display(Name = "Estado operativo")]
        public string Estado { get; set; } = default!;
    }

    [MetadataType(typeof(RutaMetadata))]
    [ModelMetadataType(typeof(RutaMetadata))]
    public partial class Ruta { }

    public class RutaMetadata
    {
        [Required(ErrorMessage = "Seleccione el aeropuerto de origen.")]
        [Display(Name = "Origen")]
        public string OrigenId { get; set; } = default!;

        [Required(ErrorMessage = "Seleccione el aeropuerto de destino.")]
        [Display(Name = "Destino")]
        public string DestinoId { get; set; } = default!;

        [Required(ErrorMessage = "Indique los dias de operacion."), RegularExpression(@"^[1-7](,[1-7])*$", ErrorMessage = "Use numeros del 1 al 7 separados por coma (1 = lunes).")]
        [Display(Name = "Dias de operacion (1=Lun ... 7=Dom)")]
        public string DiasOperacion { get; set; } = default!;

        [Required(ErrorMessage = "Indique los horarios de salida."), RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d(,([01]\d|2[0-3]):[0-5]\d)*$", ErrorMessage = "Use el formato HH:mm separado por coma. Ejemplo: 09:00,19:00")]
        [Display(Name = "Horarios de salida (HH:mm)")]
        public string Horarios { get; set; } = default!;

        [Range(15, 600, ErrorMessage = "La duracion debe estar entre 15 y 600 minutos.")]
        [Display(Name = "Duracion (minutos)")]
        public int DuracionMinutos { get; set; }

        [Range(1, 100000, ErrorMessage = "El precio debe ser mayor que cero.")]
        [Display(Name = "Precio por asiento (USD)")]
        public decimal Precio { get; set; }
    }

    [MetadataType(typeof(VueloMetadata))]
    [ModelMetadataType(typeof(VueloMetadata))]
    public partial class Vuelo { }

    public class VueloMetadata
    {
        [Required(ErrorMessage = "La fecha es obligatoria.")]
        [DataType(DataType.Date)]
        public DateTime Fecha { get; set; }

        [Required(ErrorMessage = "Seleccione la ruta.")]
        [Display(Name = "Ruta")]
        public string RutaId { get; set; } = default!;

        [Required(ErrorMessage = "Seleccione la aeronave.")]
        [Display(Name = "Aeronave")]
        public string AeronaveId { get; set; } = default!;

        [Required(ErrorMessage = "La hora de salida es obligatoria."), RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Use el formato HH:mm.")]
        [Display(Name = "Hora de salida")]
        public string HoraSalida { get; set; } = default!;

        [Display(Name = "Hora de llegada")]
        public string HoraLlegada { get; set; } = default!;

        [Required]
        public string Estado { get; set; } = default!;
    }

    [MetadataType(typeof(PasajeroMetadata))]
    [ModelMetadataType(typeof(PasajeroMetadata))]
    public partial class Pasajero { }

    public class PasajeroMetadata
    {
        [Required(ErrorMessage = "Los nombres son obligatorios."), StringLength(80)]
        public string Nombres { get; set; } = default!;

        [Required(ErrorMessage = "Los apellidos son obligatorios."), StringLength(80)]
        public string Apellidos { get; set; } = default!;

        [Required(ErrorMessage = "La identificacion es obligatoria."), StringLength(20, MinimumLength = 5)]
        [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "La identificacion solo admite letras y numeros.")]
        [Display(Name = "Identificacion")]
        public string Identificacion { get; set; } = default!;

        [Required(ErrorMessage = "El correo es obligatorio."), EmailAddress(ErrorMessage = "Correo no valido.")]
        public string Correo { get; set; } = default!;

        [Phone(ErrorMessage = "Telefono no valido.")]
        [Display(Name = "Telefono")]
        public string? Telefono { get; set; }
    }

    [MetadataType(typeof(PagoMetadata))]
    [ModelMetadataType(typeof(PagoMetadata))]
    public partial class Pago { }

    public class PagoMetadata
    {
        [Required(ErrorMessage = "Ingrese el nombre del titular de la tarjeta."), StringLength(60)]
        [Display(Name = "Titular de la tarjeta")]
        public string Titular { get; set; } = default!;

        [Required(ErrorMessage = "Ingrese el numero de tarjeta."), RegularExpression(@"^\d{13,19}$", ErrorMessage = "El numero de tarjeta debe tener entre 13 y 19 digitos.")]
        [Display(Name = "Numero de tarjeta")]
        public string NumeroTarjeta { get; set; } = default!;

        [Required(ErrorMessage = "Ingrese el vencimiento."), RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Use el formato MM/AA.")]
        [Display(Name = "Vencimiento (MM/AA)")]
        public string Vencimiento { get; set; } = default!;

        [Required(ErrorMessage = "Ingrese el CVV."), RegularExpression(@"^\d{3,4}$", ErrorMessage = "El CVV tiene 3 o 4 digitos.")]
        public string Cvv { get; set; } = default!;
    }
}
