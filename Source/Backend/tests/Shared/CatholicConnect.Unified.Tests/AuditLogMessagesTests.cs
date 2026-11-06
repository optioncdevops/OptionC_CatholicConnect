namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="AuditLogMessages"/>: the log text of the audit entries written by BaseController.AuditSeriLog.
    /// </summary>
    public class AuditLogMessagesTests
    {
        [Fact]
        public void EntryTemplate_Value_IsTheAuditMessagePlaceholder()
        {
            Assert.Equal("{AuditMessage}", AuditLogMessages.EntryTemplate);
        }

        [Fact]
        public void EntryTemplate_Value_NamesTheLogPropertyConstant()
        {
            Assert.Equal("{" + Constant.LogProperty.AuditMessage + "}", AuditLogMessages.EntryTemplate);
        }

        [Fact]
        public void DefaultMessage_Value_IsAudit()
        {
            Assert.Equal("Audit", AuditLogMessages.DefaultMessage);
        }
    }
}
