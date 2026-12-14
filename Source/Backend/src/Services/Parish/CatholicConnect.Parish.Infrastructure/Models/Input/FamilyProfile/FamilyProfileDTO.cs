namespace CatholicConnect.Parish.Infrastructure.Models.Input.FamilyProfile
{
    /// <summary>
    /// The Edit Family Info dialog of the Family Profile (Parish.usp_FamilyProfile_Update, script 885): the home phone, the e-mail, the physical address and the
    /// mailing address of FamilyAddressDTO. The family, its name, code, status and head are never part of the request: the procedure finds the family from the
    /// signed-in account and allows the change only to its Head of Family while General Settings allows it (AllowFamilyHeadUpdate).
    /// </summary>
    public class FamilyProfileUpdateDTO: FamilyAddressDTO
    {
    }
}
