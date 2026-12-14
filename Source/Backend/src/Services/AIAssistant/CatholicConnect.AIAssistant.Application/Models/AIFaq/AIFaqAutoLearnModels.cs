namespace CatholicConnect.AIAssistant.Application.Models.AIFaq
{
    /// <summary>
    /// The counts of one run of the automatic FAQ job (the ResultData of IAIFaqAutoLearnService.RunAIFaqAutoLearnAsync). It holds no question or answer text.
    /// </summary>
    public class AIFaqAutoLearnRunResult
    {
        /// <summary>Gets or sets a value indicating whether the run did anything: false when the job is switched off or has nothing to learn from (the settings).</summary>
        public bool Ran { get; set; }

        /// <summary>Gets or sets how many candidate questions were read.</summary>
        public int Examined { get; set; }

        /// <summary>Gets or sets how many Draft FAQ entries were made.</summary>
        public int Promoted { get; set; }

        /// <summary>Gets or sets how many of the made entries were activated.</summary>
        public int Activated { get; set; }

        /// <summary>Gets or sets how many questions the safety screen refused (each is hidden from the top questions list).</summary>
        public int Refused { get; set; }

        /// <summary>Gets or sets how many questions were skipped without a change: no sample text, an outcome code of the procedure, or an entry left as a Draft.</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets how many questions failed with an error (logged); they are tried again at the next run.</summary>
        public int Failed { get; set; }
    }
}
