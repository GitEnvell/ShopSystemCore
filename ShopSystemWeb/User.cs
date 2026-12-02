namespace ShopSystemWeb
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; } // Явная роль: "Manager" или "Seller"

        public User() { }

        public User(string login, string fullName)
        {
            Login = login;
            FullName = fullName;
        }
    }

    public class Manager : User
    {
        public string Department { get; set; }

        public Manager() { }

        public Manager(string login, string fullName, string department) : base(login, fullName)
        {
            Department = department;
            Role = "Manager";
        }
    }

    public class Seller : User
    {
        public int ShiftNumber { get; set; }

        public Seller() { }

        public Seller(string login, string fullName, int shiftNumber) : base(login, fullName)
        {
            ShiftNumber = shiftNumber;
            Role = "Seller";
        }
    }
}