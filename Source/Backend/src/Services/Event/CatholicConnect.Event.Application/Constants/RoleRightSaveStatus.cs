namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// The outcome of Event.usp_RoleRight_Manage ActionId 3 (the Result column).
    /// </summary>
    public enum RoleRightSaveStatus
    {
        /// <summary>The page rights were saved.</summary>
        Done = 1,

        /// <summary>The role is not one whose rights can be edited.</summary>
        RoleNotFound = -1,

        /// <summary>A page of the list does not exist or is a section header.</summary>
        PageNotFound = -2
    }
}
