namespace CatholicConnect.Event.Application.Contracts.Participant
{
    /// <summary>
    /// Signs the access tokens of the participants of the public portal (decision P5-1): the same JWTSetting key and issuer as the staff tokens, but the audience of
    /// the Participant scheme, so no staff endpoint of any service accepts a participant token. Implemented in the API project (JWTSetting belongs to
    /// CatholicConnect.Core).
    /// </summary>
    public interface IParticipantTokenGenerator
    {
        /// <summary>
        /// Signs a participant access token.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the participant token after a sign-up or a sign-in.
        /// Request Flow: ParticipantAccountService.SignUpAsync() / SignInAsync() -> IParticipantTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the account.
        /// Business Logic: Claims UserId (the participant), UserName and Email (the e-mail), FirstName and LastName; no role, parish or diocese.
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry.
        /// </remarks>
        /// <param name="participant">The participant.</param>
        /// <returns>The signed token and its expiry.</returns>
        TokenResult CreateToken(ParticipantAccountResult participant);
    }
}
