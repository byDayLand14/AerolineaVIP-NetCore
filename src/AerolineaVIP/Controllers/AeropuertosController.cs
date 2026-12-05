using AerolineaVIP.Data;
using AerolineaVIP.Models;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    public class AeropuertosController : CrudMongoController<Aeropuerto>
    {
        public AeropuertosController(AerolineaMongoContext db) : base(db) { }

        protected override IMongoCollection<Aeropuerto> Coleccion => Db.Aeropuertos;

        protected override async Task<List<string>> ValidarAsync(Aeropuerto a, bool esNuevo)
        {
            var errores = new List<string>();
            var codigo = a.Codigo.Trim().ToUpperInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(codigo, "^[A-Z]{3}$"))
                errores.Add("El codigo IATA debe tener 3 letras.");
            var duplicado = await Db.Aeropuertos.Find(x => x.Codigo == codigo && x.Id != a.Id).AnyAsync();
            if (duplicado) errores.Add("Ya existe un aeropuerto con ese codigo IATA.");
            return errores;
        }

        protected override Task AntesDeGuardarAsync(Aeropuerto a, bool esNuevo)
        {
            a.Codigo = a.Codigo.Trim().ToUpperInvariant();
            return Task.CompletedTask;
        }

        protected override async Task<string?> MotivoNoEliminarAsync(Aeropuerto a)
        {
            var enUso = await Db.Rutas.Find(r => r.OrigenId == a.Id || r.DestinoId == a.Id).AnyAsync();
            return enUso ? "No se puede eliminar: el aeropuerto esta asociado a una o mas rutas." : null;
        }
    }
}
