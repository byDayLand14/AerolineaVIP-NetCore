using AerolineaVIP.Data;
using AerolineaVIP.Models;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    public class PasajerosController : CrudMongoController<Pasajero>
    {
        public PasajerosController(AerolineaMongoContext db) : base(db) { }

        protected override IMongoCollection<Pasajero> Coleccion => Db.Pasajeros;

        protected override async Task<List<string>> ValidarAsync(Pasajero p, bool esNuevo)
        {
            var errores = new List<string>();
            var identificacion = p.Identificacion.Trim().ToUpperInvariant();
            if (await Db.Pasajeros.Find(x => x.Identificacion == identificacion && x.Id != p.Id).AnyAsync())
                errores.Add("Ya existe un pasajero con esa identificacion.");
            return errores;
        }

        protected override Task AntesDeGuardarAsync(Pasajero p, bool esNuevo)
        {
            p.Identificacion = p.Identificacion.Trim().ToUpperInvariant();
            return Task.CompletedTask;
        }

        protected override async Task<string?> MotivoNoEliminarAsync(Pasajero p)
        {
            var enUso = await Db.Asignaciones.Find(a => a.PasajeroId == p.Id).AnyAsync();
            return enUso ? "No se puede eliminar: el pasajero tiene asientos asignados en reservas." : null;
        }
    }
}
