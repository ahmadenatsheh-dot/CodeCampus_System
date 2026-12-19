using CodeCampus.API.Models;
using CodeCampus.API.Roles;

namespace CodeCampus.API.Models_Users
{
    public class Instructor : User
    {
        private Instructor() : base()
        {
            this.Role = UserRole.Instructor;
        }

        public Instructor(string fullName, string email, string passwordHash)
            : base(fullName, email, passwordHash, UserRole.Instructor)
        {
        }

        public ICollection<Section> Sections { get; set; } = new List<Section>();
    }
}