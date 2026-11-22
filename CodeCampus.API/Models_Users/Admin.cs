using CodeCampus.API.Models;
using CodeCampus.API.Roles;
namespace CodeCampus.API.Models_Users
{
    public class Admin : User
    {
        public Admin() : base()
        {
            this.Role = UserRole.Admin;
        }
        public Admin(string fullName, string email, DateTime createdAt, bool isActive = true)
             : base(fullName, email, createdAt, isActive, UserRole.Admin)
        {
        }
    }
}
