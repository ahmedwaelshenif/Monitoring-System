namespace Domain.Enums
{
    public enum Role
    {
        Admin = 1,
        User = 2
    }

    public static class RoleNames
    {
        public const string Admin = nameof(Role.Admin);
        public const string User = nameof(Role.User);

        public static readonly string[] All = [Admin, User];

        public static string FromEnum(Role role) => role switch
        {
            Role.Admin => Admin,
            Role.User => User,
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unsupported role value.")
        };

        public static Role ToEnum(string roleName) => roleName switch
        {
            Admin => Role.Admin,
            User => Role.User,
            _ => Role.User
        };
    }
}
