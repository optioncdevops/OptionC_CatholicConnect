namespace CatholicConnect.Event.Application.Services.Participant
{
    /// <summary>
    /// The built-in image captcha of the public participant sign-up (ICaptchaService), registered as a singleton. It keeps, per captcha, only the identifier, a random salt, the
    /// salted SHA-256 hash of the code and the expiry in memory; the code itself is never stored. A captcha that is still waiting when the host restarts is simply gone and the
    /// form asks for a new one.
    /// </summary>
    /// <param name="timeProvider">The clock; replaced in the tests.</param>
    public sealed class CaptchaService(TimeProvider timeProvider): ICaptchaService
    {
        private const int CaptchaSaltBytes = 16;

        private readonly ConcurrentDictionary<string, CaptchaEntry> _pending = new(StringComparer.Ordinal);
        private long _sequence;

        /// <summary>
        /// Gets the number of captchas waiting for an answer (never more than ParticipantLimits.CaptchaMaxPending).
        /// </summary>
        public int Pending => _pending.Count;

        /// <summary>
        /// Makes a new captcha with a random code.
        /// </summary>
        /// <returns>The identifier and the image.</returns>
        public CaptchaChallengeResult Create()
        {
            char[] code = new char[ParticipantLimits.CaptchaLength];
            for (int index = 0; index < code.Length; index++)
            {
                code[index] = ParticipantLimits.CaptchaCharacters[RandomNumberGenerator.GetInt32(ParticipantLimits.CaptchaCharacters.Length)];
            }

            return Create(new string(code));
        }

        /// <summary>
        /// Makes a captcha for a given code: its salted hash is kept for a few minutes and the image is drawn from it. The service itself always passes a random code; the tests pass
        /// a known one, because the code is never stored and cannot be read back.
        /// </summary>
        /// <param name="code">The characters of the captcha, all of ParticipantLimits.CaptchaCharacters.</param>
        /// <returns>The identifier and the image.</returns>
        public CaptchaChallengeResult Create(string code)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            var now = timeProvider.GetUtcNow();
            if (_pending.Count >= ParticipantLimits.CaptchaMaxPending)
            {
                foreach (string expired in _pending.Where(pair => pair.Value.ExpiresAt <= now).Select(pair => pair.Key).ToList())
                {
                    _pending.TryRemove(expired, out _);
                }

                while (_pending.Count >= ParticipantLimits.CaptchaMaxPending)
                {
                    _pending.TryRemove(_pending.MinBy(pair => pair.Value.Sequence).Key, out _);
                }
            }

            string id = HashEncryption.CreateToken(ParticipantLimits.CaptchaIdLength / 2);
            string salt = HashEncryption.CreateToken(CaptchaSaltBytes);
            _pending[id] = new CaptchaEntry(salt, HashEncryption.Sha256Hex(salt + code), now.AddMinutes(ParticipantLimits.CaptchaLifetimeMinutes), Interlocked.Increment(ref _sequence));
            return new CaptchaChallengeResult { CaptchaId = id, Image = CaptchaImage.Render(code) };
        }

        /// <summary>
        /// Checks an answer against the captcha with this identifier; the captcha is removed first (even when the answer is empty), so it can be tried only once.
        /// </summary>
        /// <param name="captchaId">The identifier the form was given, or null.</param>
        /// <param name="answer">The characters the person typed, or null.</param>
        /// <returns>True when the captcha exists, has not expired and the answer is right.</returns>
        public bool Verify(string? captchaId, string? answer)
        {
            if (string.IsNullOrWhiteSpace(captchaId) || !_pending.TryRemove(captchaId.Trim(), out var entry) || string.IsNullOrWhiteSpace(answer))
            {
                return false;
            }

            if (entry.ExpiresAt <= timeProvider.GetUtcNow())
            {
                return false;
            }

            string typed = HashEncryption.Sha256Hex(entry.Salt + answer.Trim().ToUpperInvariant());
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(typed), Encoding.UTF8.GetBytes(entry.Hash));
        }

        /// <summary>What is kept of one captcha: the salt, the hash of the salted code, the expiry and the creation order.</summary>
        /// <param name="Salt">The random salt.</param>
        /// <param name="Hash">The SHA-256 hash of the salt and the code.</param>
        /// <param name="ExpiresAt">When the captcha stops being valid.</param>
        /// <param name="Sequence">The creation order, used to drop the oldest when the store is full.</param>
        private sealed record CaptchaEntry(string Salt, string Hash, DateTimeOffset ExpiresAt, long Sequence);
    }
}
