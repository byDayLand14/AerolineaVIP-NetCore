namespace AerolineaVIP.Models
{
    public class ReglasNegocio
    {
        public int CapacidadMaxima { get; set; } = 7;
        public int HorasRetencionReserva { get; set; } = 24;
        public int HorasAperturaCheckIn { get; set; } = 24;
        public int HorasCierreCheckIn { get; set; } = 1;
        public int HorasCancelacionPagada { get; set; } = 24;
        public int DiasVuelosIniciales { get; set; } = 21;

        public IReadOnlyList<string> Asientos =>
            Enumerable.Range(1, CapacidadMaxima).Select(i => "A" + i).ToList();
    }

    public static class RolesApp
    {
        public const string Superusuario = "Superusuario";
        public const string Administrador = "Administrador";
        public const string Counter = "Counter";
        public const string Pasajero = "Pasajero";

        public const string Gestores = Superusuario + "," + Administrador;
        public const string Personal = Superusuario + "," + Administrador + "," + Counter;
        public const string Todos = Superusuario + "," + Administrador + "," + Counter + "," + Pasajero;

        public static readonly string[] Lista = { Superusuario, Administrador, Counter, Pasajero };
    }

    public static class Estados
    {
        public const string ReservaPendiente = "Pendiente";
        public const string ReservaPagada = "Pagada";
        public const string ReservaCancelada = "Cancelada";
        public const string ReservaExpirada = "Expirada";

        public const string PagoAprobado = "Aprobado";
        public const string PagoRechazado = "Rechazado";

        public const string VueloProgramado = "Programado";
        public const string VueloCancelado = "Cancelado";
        public const string VueloCompletado = "Completado";

        public const string AeronaveDisponible = "Disponible";
        public const string AeronaveMantenimiento = "Mantenimiento";
    }
}
