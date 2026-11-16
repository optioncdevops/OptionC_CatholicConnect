namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the sacramental register forms (phase 5). The lengths equal the columns of Parish.Baptism (script 076), which the later registers repeat; the
    /// validators and the parameter sizes both use them.
    /// </summary>
    public static class SacramentLimits
    {
        /// <summary>The longest register code (nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The longest first, middle or last name, or Christian name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest parent, godparent, sponsor or minister name, or place (nvarchar(150)).</summary>
        public const int PersonNameMaxLength = 150;

        /// <summary>The longest register book number, page or entry number (nvarchar(20)).</summary>
        public const int BookMaxLength = 20;

        /// <summary>The longest notations text (nvarchar(1000)).</summary>
        public const int NotationsMaxLength = 1000;

        /// <summary>The longest remarks text (nvarchar(500)).</summary>
        public const int RemarksMaxLength = 500;

        /// <summary>The highest gender value (0 male, 1 female; the member gender).</summary>
        public const byte GenderMax = 1;

        /// <summary>The role of a parishioner with sign-in (dbo.Role 10): sees the own family's entries only and may not search the parish members.</summary>
        public const int MemberRoleId = 10;
    }
}
