using AerolineaVIP.Models;
using Microsoft.AspNetCore.Identity;

namespace AerolineaVIP.Roles
{
    public class RolesUsuarios
    {
        public static async Task InitializeRoles(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

            // 1) Roles
            foreach (var role in RolesApp.Lista)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2) Usuarios iniciales y 3) asignacion de roles
            var usuarios = new[]
            {
                new { UserName = "superusuario", Email = "superusuario@aerolineavip.com", Password = "Super#2026Vip", Roles = RolesApp.Lista },
                new { UserName = "administrador", Email = "administrador@aerolineavip.com", Password = "Admin#2026Vip", Roles = new[] { RolesApp.Administrador } },
                new { UserName = "counter", Email = "counter@aerolineavip.com", Password = "Counter#2026Vip", Roles = new[] { RolesApp.Counter } },
                new { UserName = "pasajero", Email = "pasajero@aerolineavip.com", Password = "Pasajero#2026Vip", Roles = new[] { RolesApp.Pasajero } }
            };

            foreach (var info in usuarios)
            {
                var user = await userManager.FindByNameAsync(info.UserName);

                if (user == null)
                {
                    user = new IdentityUser
                    {
                        UserName = info.UserName,
                        Email = info.Email,
                        EmailConfirmed = true
                    };

                    var result = await userManager.CreateAsync(user, info.Password);
                    if (!result.Succeeded) continue;
                }

                foreach (var role in info.Roles)
                {
                    if (!await userManager.IsInRoleAsync(user, role))
                    {
                        await userManager.AddToRoleAsync(user, role);
                    }
                }
            }
        }
    }
}
