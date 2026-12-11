namespace CatholicConnect.Institution.API.Tests.Validators.StaffImport
{
    /// <summary>
    /// Tests for the Import Staff validator: the workbook is required.
    /// </summary>
    public class StaffImportValidatorsTests
    {
        [Fact]
        public void StaffImportDTOValidator_FileMissing_IsRefused()
        {
            var errors = new StaffImportDTOValidator().Validate(new StaffImportDTO()).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DPCommonMessages.ImportFileRequired);
        }
    }
}
