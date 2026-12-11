namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the Communication Center (script 698: Parish.PrayerRequest, Parish.Conversation, Parish.ConversationMessage); the validators and the
    /// frontend validator use the same values.
    /// </summary>
    public static class CommunicationCenterLimits
    {
        /// <summary>Maximum length of the subject of a conversation (Parish.Conversation.Subject).</summary>
        public const int SubjectMaxLength = 150;

        /// <summary>Maximum length of a message (Parish.ConversationMessage.Body).</summary>
        public const int BodyMaxLength = 2000;

        /// <summary>Maximum length of whom a prayer request is for (Parish.PrayerRequest.PrayFor).</summary>
        public const int PrayForMaxLength = 100;

        /// <summary>Maximum length of the category of a prayer request (Parish.PrayerRequest.Category).</summary>
        public const int CategoryMaxLength = 50;

        /// <summary>Maximum length of the intention of a prayer request (Parish.PrayerRequest.Intention).</summary>
        public const int IntentionMaxLength = 400;

        /// <summary>The lowest visibility of a prayer request: 1 all (wall, prayer chain and clergy).</summary>
        public const byte VisibilityMin = 1;

        /// <summary>The highest visibility of a prayer request: 4 clergy only (2 parish prayer wall, 3 prayer chain only).</summary>
        public const byte VisibilityMax = 4;

        /// <summary>Format of a quiet hour: HH:mm on the 24-hour clock (time(0) columns of Parish.CommunicationPreference).</summary>
        public const string QuietTimePattern = "^([01][0-9]|2[0-3]):[0-5][0-9]$";
    }
}
