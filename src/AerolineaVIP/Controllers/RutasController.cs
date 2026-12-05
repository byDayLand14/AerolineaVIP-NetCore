using AerolineaVIP.Data;
using AerolineaVIP.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    public class RutasController : CrudMongoController<Ruta>
    {
        public RutasController(AerolineaMongoContext db) : base(db) { }

        protected override IMongoCollection<Ruta> Coleccion => Db.Rutas;

        protected override async Task PrepararAsync()
        {
            var aeropuertos = await Db.Aeropuertos.Find(Builders<Aeropuerto>.Filter.Empty).SortBy(a => a.Ciudad).ToListAsync();
            ViewBag.Aeropuertos = new SelectList(aeropuertos.Select(a => new { a.Id, Texto = $"{a.Codigo} - {a.Ciudad}" }), "Id", "Texto");
            ViewBag.AeropuertoNombres = aeropuertos.ToDictionary(a => a.Id, a => $"{a.Codigo} - {a.Ciudad}");
        }

        protected override async Task<List<string>> ValidarAsync(Ruta r, bool esNuevo)
        {
            var errores = new List<string>();
            if (r.OrigenId == r.DestinoId) errores.Add("El origen y el destino deben ser distintos.");

            var origen = await Db.Aeropuertos.Find(a => a.Id == r.OrigenId).AnyAsync();
            var destino = await Db.Aeropuertos.Find(a => a.Id == r.DestinoId).AnyAsync();
            if (!origen || !destino) errores.Add("El origen o el destino no existen.");

            var duplicada = await Db.Rutas.Find(x => x.OrigenId == r.OrigenId && x.DestinoId == r.DestinoId && x.Id != r.Id).AnyAsync();
            if (duplicada) errores.Add("Ya existe una ruta con ese origen y destino. Agregue los horarios a la ruta existente.");
            return errores;
        }

        protected override async Task<string?> MotivoNoEliminarAsync(Ruta r)
        {
            var enUso = await Db.Vuelos.Find(v => v.RutaId == r.Id).AnyAsync();
            return enUso ? "No se puede eliminar: la ruta tiene vuelos programados." : null;
        }
    }
}
