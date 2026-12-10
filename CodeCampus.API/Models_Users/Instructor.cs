using CodeCampus.API.Models;

namespace CodeCampus.API.Models_Users
{
    public class Instructor : User
    {
        private Instructor() : base()
        {
            this.Role = Roles.UserRole.Instructor;
            
        }
        public Instructor(string fullName, string email)
            : base(fullName, email, Roles.UserRole.Instructor)
        {
        }
        public ICollection<Section> Sections { get; set; } = new List<Section>();
    }
}
