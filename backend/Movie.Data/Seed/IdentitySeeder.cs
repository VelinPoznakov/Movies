using Microsoft.AspNetCore.Identity;
using Movie.Data.Entities;
using Movie.Data.Entities.Enums;

namespace Movie.Data.Seed
{
    public class IdentitySeeder: IIdentitySeeder
    {
        private readonly string[] _applicationRoles;
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfigurationSection _adminUserSection;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;
        private readonly ILogger<IdentitySeeder> _logger;

        public IdentitySeeder(
            RoleManager<IdentityRole<Guid>> roleManager,
            ILogger<IdentitySeeder> logger,
            UserManager<AppUser> userManager,
            IConfiguration config)
        {
            this._roleManager = roleManager;
            this._logger = logger;
            this._userManager = userManager;
            this._adminUserSection = config.GetSection("AdminUser");
            this._applicationRoles = Enum.GetValues<UserRole>()
                .Select(r => r.ToString())
                .ToArray();
        }

        public async Task SeedRolesAsync()
        {
            foreach(string role in _applicationRoles)
            {
                bool roleExist = await _roleManager.RoleExistsAsync(role);

                if (!roleExist)
                {
                    IdentityRole<Guid> newRole = new IdentityRole<Guid>(role);
                    IdentityResult identityRole = await _roleManager.CreateAsync(newRole);

                    if (!identityRole.Succeeded)
                    {
                        _logger.LogError($"There is a problem seeding role {role}: {identityRole.Errors}");
                        throw new Exception("Cannot seed roles");
                    }
                        
                }
            }
        }

        public async Task SeedAdminUserAsync()
        {
            string username = _adminUserSection.GetValue<string>("Username")!;
            string email = _adminUserSection.GetValue<string>("Email")!;
            string password = _adminUserSection.GetValue<string>("Password")!;

            AppUser? adminUser = await _userManager.FindByEmailAsync(email);

            if(adminUser == null)
            {
                AppUser newAdminUser = new AppUser
                {
                    UserName = username,
                    Email = email,
                    EmailConfirmed = true,
                };

                IdentityResult identityResult = await _userManager
                    .CreateAsync(newAdminUser, password);

                if(!identityResult.Succeeded)
                {
                    _logger.LogError($"There is a problem seeding admin user: {identityResult.Errors}");
                    throw new Exception("Cannot seed admin user");
                }

                IdentityResult roleResult = await _userManager
                    .AddToRoleAsync(newAdminUser, nameof(UserRole.Admin));

                if (!roleResult.Succeeded)
                {
                    _logger.LogError($"There is a problem assigning admin role to user: {roleResult.Errors}");
                    throw new Exception("Cannot assign admin role to user");
                }
            }
        }
    }
}
