namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed values of the ministry bodies (council, commissions, communities, associations) and the association process. The column sizes of Diocese.Ministry,
    /// Diocese.MinistryMember and Diocese.AssociationProcess (script 089); the validators and the frontend mirror them.
    /// </summary>
    public static class MinistryLimits
    {
        /// <summary>The longest name of a body (Diocese.Ministry.Name).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest vision, mission or description (Diocese.Ministry.Vision, Mission, Description).</summary>
        public const int TextMaxLength = 500;

        /// <summary>The most members one save may carry.</summary>
        public const int MaxMembers = 200;

        /// <summary>The most people the options call returns.</summary>
        public const int MaxPersonRows = 50;

        /// <summary>The number of people the options call returns when no size is given.</summary>
        public const int DefaultPersonRows = 10;

        /// <summary>The member status Active.</summary>
        public const int MemberActive = 1;

        /// <summary>The member status Inactive.</summary>
        public const int MemberInactive = 2;

        /// <summary>The member status Exit (the exit date is then required).</summary>
        public const int MemberExit = 3;

        /// <summary>The longest title of an association process (Diocese.AssociationProcess.Title).</summary>
        public const int ProcessTitleMaxLength = 150;

        /// <summary>The longest description of an association process (Diocese.AssociationProcess.Description).</summary>
        public const int ProcessDescriptionMaxLength = 4000;
    }
}
