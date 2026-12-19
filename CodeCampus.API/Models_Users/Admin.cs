using CodeCampus.API.Models;
using CodeCampus.API.Roles;
namespace CodeCampus.API.Models_Users
{
    public class Admin : User
    {
        private Admin() : base()
        {
            this.Role = UserRole.Admin;
        }
        public Admin(string fullName, string email, string passwordHash, string studentNumber)
        : base(fullName, email, passwordHash, UserRole.Student)
        {
           
        }
    }
}
