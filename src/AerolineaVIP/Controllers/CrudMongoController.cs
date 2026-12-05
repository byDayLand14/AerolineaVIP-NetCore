using AerolineaVIP.Data;
using AerolineaVIP.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP.Controllers
{
    [Authorize(Roles = RolesApp.Gestores)]
    public abstract class CrudMongoController<T> : Controller where T : class, IEntidadMongo, new()
    {
        protected readonly AerolineaMongoContext Db;

        protected CrudMongoController(AerolineaMongoContext db)
        {
            Db = db;
        }

        protected abstract IMongoCollection<T> Coleccion { get; }

        protected virtual Task PrepararAsync() => Task.CompletedTask;
        protected virtual void LimpiarModelState() { }
        protected virtual Task<List<string>> ValidarAsync(T entidad, bool esNuevo) => Task.FromResult(new List<string>());
        protected virtual Task AntesDeGuardarAsync(T entidad, bool esNuevo) => Task.CompletedTask;
        protected virtual Task DespuesDeGuardarAsync(T entidad, bool esNuevo) => Task.CompletedTask;
        protected virtual Task<string?> MotivoNoEliminarAsync(T entidad) => Task.FromResult<string?>(null);
        protected virtual Task DespuesDeEliminarAsync(T entidad) => Task.CompletedTask;

        private static bool IdValido(string? id) => !string.IsNullOrEmpty(id) && ObjectId.TryParse(id, out _);

        private static FilterDefinition<T> FiltroId(string id) =>
            Builders<T>.Filter.Eq("_id", ObjectId.Parse(id));

        private async Task<T?> BuscarAsync(string? id)
        {
            if (!IdValido(id)) return null;
            return await Coleccion.Find(FiltroId(id!)).FirstOrDefaultAsync();
        }

        // GET: Index
        public async Task<IActionResult> Index()
        {
            await PrepararAsync();
            var lista = await Coleccion.Find(Builders<T>.Filter.Empty).ToListAsync();
            return View(lista);
        }

        // GET: Details/5
        public async Task<IActionResult> Details(string id)
        {
            var entidad = await BuscarAsync(id);
            if (entidad == null) return NotFound();
            await PrepararAsync();
            return View(entidad);
        }

        // GET: Create
        public async Task<IActionResult> Create()
        {
            await PrepararAsync();
            return View(new T());
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(T entidad)
        {
            entidad.Id = ObjectId.GenerateNewId().ToString();
            ModelState.Remove("Id");
            LimpiarModelState();

            if (ModelState.IsValid)
            {
                foreach (var error in await ValidarAsync(entidad, true))
                    ModelState.AddModelError(string.Empty, error);
            }

            if (!ModelState.IsValid)
            {
                await PrepararAsync();
                return View(entidad);
            }

            try
            {
                await AntesDeGuardarAsync(entidad, true);
                await Coleccion.InsertOneAsync(entidad);
                await DespuesDeGuardarAsync(entidad, true);
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                ModelState.AddModelError(string.Empty, "Ya existe un registro con esos datos.");
                await PrepararAsync();
                return View(entidad);
            }
            catch (MongoException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo guardar el registro. Intente nuevamente.");
                await PrepararAsync();
                return View(entidad);
            }

            TempData["Mensaje"] = "Registro creado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var entidad = await BuscarAsync(id);
            if (entidad == null) return NotFound();
            await PrepararAsync();
            return View(entidad);
        }

        // POST: Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, T entidad)
        {
            if (!IdValido(id) || id != entidad.Id) return NotFound();
            ModelState.Remove("Id");
            LimpiarModelState();

            if (ModelState.IsValid)
            {
                foreach (var error in await ValidarAsync(entidad, false))
                    ModelState.AddModelError(string.Empty, error);
            }

            if (!ModelState.IsValid)
            {
                await PrepararAsync();
                return View(entidad);
            }

            try
            {
                await AntesDeGuardarAsync(entidad, false);
                var resultado = await Coleccion.ReplaceOneAsync(FiltroId(id), entidad);
                if (resultado.MatchedCount == 0) return NotFound();
                await DespuesDeGuardarAsync(entidad, false);
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                ModelState.AddModelError(string.Empty, "Ya existe otro registro con esos datos.");
                await PrepararAsync();
                return View(entidad);
            }
            catch (MongoException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo actualizar el registro. Intente nuevamente.");
                await PrepararAsync();
                return View(entidad);
            }

            TempData["Mensaje"] = "Registro actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Delete/5
        [Authorize(Roles = RolesApp.Superusuario)]
        public async Task<IActionResult> Delete(string id)
        {
            var entidad = await BuscarAsync(id);
            if (entidad == null) return NotFound();
            await PrepararAsync();
            return View(entidad);
        }

        // POST: Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RolesApp.Superusuario)]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var entidad = await BuscarAsync(id);
            if (entidad == null) return NotFound();

            var motivo = await MotivoNoEliminarAsync(entidad);
            if (motivo != null)
            {
                TempData["Error"] = motivo;
                return RedirectToAction(nameof(Index));
            }

            await Coleccion.DeleteOneAsync(FiltroId(id));
            await DespuesDeEliminarAsync(entidad);
            TempData["Mensaje"] = "Registro eliminado.";
            return RedirectToAction(nameof(Index));
        }
    }
}
