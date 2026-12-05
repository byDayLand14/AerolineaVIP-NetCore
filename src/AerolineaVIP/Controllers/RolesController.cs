using AerolineaVIP.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AerolineaVIP.Controllers
{
    [Authorize(Roles = RolesApp.Gestores)]
    public class RolesController : Controller
    {
        private readonly UserManager<IdentityUser> _users;

        public RolesController(UserManager<IdentityUser> users)
        {
            _users = users;
        }

        private bool EsSuper => User.IsInRole(RolesApp.Superusuario);

        public async Task<IActionResult> Index()
        {
            var usuarios = await _users.Users.OrderBy(u => u.UserName).ToListAsync();
            var roles = new Dictionary<string, List<string>>();
            foreach (var u in usuarios)
                roles[u.Id] = (await _users.GetRolesAsync(u)).ToList();
            ViewBag.EsSuperusuario = EsSuper;
            ViewBag.RolesDisponibles = RolesPermitidosAsignar().ToList();
            ViewBag.RolesUsuarios = roles;
            return View(usuarios);
        }

        private IEnumerable<string> RolesPermitidosAsignar() =>
            EsSuper ? RolesApp.Lista : new[] { RolesApp.Counter, RolesApp.Pasajero };

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Asignar(string usuarioId, string rol)
        {
            var user = await _users.FindByIdAsync(usuarioId);
            if (user == null) return NotFound();
            if (!RolesPermitidosAsignar().Contains(rol))
            {
                TempData["Error"] = "No tiene permiso para asignar ese rol.";
                return RedirectToAction(nameof(Index));
            }
            if (!EsSuper && (await _users.GetRolesAsync(user)).Any(r => r == RolesApp.Superusuario || r == RolesApp.Administrador))
            {
                TempData["Error"] = "Solo el Superusuario modifica a usuarios con rol de gestion.";
                return RedirectToAction(nameof(Index));
            }
            if (!await _users.IsInRoleAsync(user, rol))
            {
                var r = await _users.AddToRoleAsync(user, rol);
                TempData[r.Succeeded ? "Mensaje" : "Error"] = r.Succeeded ? $"Rol {rol} asignado a {user.UserName}." : string.Join(" ", r.Errors.Select(e => e.Description));
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Quitar(string usuarioId, string rol)
        {
            var user = await _users.FindByIdAsync(usuarioId);
            if (user == null) return NotFound();
            if (!RolesPermitidosAsignar().Contains(rol))
            {
                TempData["Error"] = "No tiene permiso para quitar ese rol.";
                return RedirectToAction(nameof(Index));
            }
            if (!EsSuper && (await _users.GetRolesAsync(user)).Any(r => r == RolesApp.Superusuario || r == RolesApp.Administrador))
            {
                TempData["Error"] = "Solo el Superusuario modifica a usuarios con rol de gestion.";
                return RedirectToAction(nameof(Index));
            }
            // Evita dejar el sistema sin Superusuario.
            if (rol == RolesApp.Superusuario && (await _users.GetUsersInRoleAsync(RolesApp.Superusuario)).Count <= 1)
            {
                TempData["Error"] = "Debe existir al menos un Superusuario.";
                return RedirectToAction(nameof(Index));
            }
            if (await _users.IsInRoleAsync(user, rol))
            {
                var r = await _users.RemoveFromRoleAsync(user, rol);
                TempData[r.Succeeded ? "Mensaje" : "Error"] = r.Succeeded ? $"Rol {rol} quitado a {user.UserName}." : string.Join(" ", r.Errors.Select(e => e.Description));
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
