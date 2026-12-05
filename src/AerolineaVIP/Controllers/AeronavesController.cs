using AerolineaVIP.Data;
using AerolineaVIP.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    public class AeronavesController : CrudMongoController<Aeronave>
    {
        public AeronavesController(AerolineaMongoContext db) : base(db) { }

        protected override IMongoCollection<Aeronave> Coleccion => Db.Aeronaves;

        protected override Task PrepararAsync()
        {
            ViewBag.Estados = new SelectList(new[] { Estados.AeronaveDisponible, Estados.AeronaveMantenimiento });
            return Task.CompletedTask;
        }

        protected override async Task<List<string>> ValidarAsync(Aeronave a, bool esNuevo)
        {
            var errores = new List<string>();
            var matricula = a.Matricula.Trim().ToUpperInvariant();
            if (await Db.Aeronaves.Find(x => x.Matricula == matricula && x.Id != a.Id).AnyAsync())
                errores.Add("Ya existe una aeronave con esa matricula.");

            if (a.Estado != Estados.AeronaveDisponible && a.Estado != Estados.AeronaveMantenimiento)
                errores.Add("El estado operativo no es valido.");

            if (a.Estado == Estados.AeronaveMantenimiento)
            {
                var hoy = ServicioFecha.Hoy();
                var tieneVuelos = await Db.Vuelos.Find(v => v.AeronaveId == a.Id && v.Estado == Estados.VueloProgramado && v.Fecha >= hoy).AnyAsync();
                if (tieneVuelos)
                    errores.Add("La aeronave tiene vuelos futuros programados. Reasigne esos vuelos antes de marcarla en mantenimiento.");
            }
            return errores;
        }

        protected override Task AntesDeGuardarAsync(Aeronave a, bool esNuevo)
        {
            a.Matricula = a.Matricula.Trim().ToUpperInvariant();
            return Task.CompletedTask;
        }

        protected override async Task<string?> MotivoNoEliminarAsync(Aeronave a)
        {
            var enUso = await Db.Vuelos.Find(v => v.AeronaveId == a.Id).AnyAsync();
            return enUso ? "No se puede eliminar: la aeronave tiene vuelos asignados." : null;
        }
    }

    internal static class ServicioFecha
    {
        public static DateTime Hoy() => DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Utc);
    }
}
