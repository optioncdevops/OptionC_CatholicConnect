namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory ICommitmentRepository: answers the configured page, form and outcomes, records the last input and can throw.
    /// </summary>
    public sealed class FakeCommitmentRepository: ICommitmentRepository
    {
        /// <summary>Gets or sets the pledge form; null = an event the caller cannot pledge to.</summary>
        public PledgeFormResult? Form { get; set; } = new() { Event = new PledgeFormEventResult { EventId = 27, EventName = "Annual Retreat" }, Items = [new PledgeFormItemResult { ItemId = 32, ItemName = "Notice", RequiredQuantity = 500 }] };

        /// <summary>Gets or sets the outcome code of a save or delete.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <inheritdoc/>
        public Task<PagedResult<CommitmentResult>> GetMineAsync(CommitmentQueryDTO query)
        {
            Seen(query);
            return Task.FromResult(new PagedResult<CommitmentResult> { Items = [new CommitmentResult { KindId = 1, CommitmentId = 9, GiftName = "Notice Print" }, new CommitmentResult { KindId = 2, DonationId = 281, GiftName = "Cash", Amount = 1m }], TotalCount = 2, PageNumber = 1, PageSize = 10 });
        }

        /// <inheritdoc/>
        public Task<List<CommitmentEventResult>> GetEventPickerAsync()
        {
            Seen(null);
            return Task.FromResult(new List<CommitmentEventResult> { new() { EventId = 27, EventName = "Annual Retreat", OrganizationId = 1040 } });
        }

        /// <inheritdoc/>
        public Task<PledgeFormResult?> GetPledgeFormAsync(int eventId)
        {
            Seen(eventId);
            return Task.FromResult(Form);
        }

        /// <inheritdoc/>
        public Task<CommitmentSaveResult> SavePledgesAsync(PledgeSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(input);
            return Task.FromResult(new CommitmentSaveResult { Outcome = Outcome, EventId = input.EventId, SavedCount = Outcome == (int)DonationOutcome.Done ? 1 : 0 });
        }

        /// <inheritdoc/>
        public Task<CommitmentDeleteResult> DeleteMineAsync(CommitmentDeleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(input);
            return Task.FromResult(new CommitmentDeleteResult { Outcome = Outcome, CommitmentId = input.CommitmentId ?? 0, DonationId = input.DonationId ?? 0 });
        }

        private void Seen(object? input)
        {
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException("Database unavailable.");
            }
        }
    }

    /// <summary>
    /// In-memory IPledgeRepository: answers the configured pages, confirmation page and outcome, records the last input and can throw.
    /// </summary>
    public sealed class FakePledgeRepository: IPledgeRepository
    {
        /// <summary>Gets or sets the confirmation page; null = nothing to confirm on an event of the organisation.</summary>
        public PledgeConfirmationResult? Confirmation { get; set; } = new() { Pledges = [new ConfirmationPledgeResult { CommitmentId = 9, CommittedQuantity = 10 }], Receivers = [new ConfirmationReceiverResult { UserId = 7, Name = "Admin, E2E" }] };

        /// <summary>Gets or sets the outcome code of a confirmation.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <inheritdoc/>
        public Task<PagedResult<PledgeResult>> GetListAsync(PledgeQueryDTO query)
        {
            Seen(query);
            return Task.FromResult(new PagedResult<PledgeResult> { Items = [new PledgeResult { KindId = 1, CommitmentId = 9, DonorId = 1273, EventId = 15 }], TotalCount = 1, PageNumber = 1, PageSize = 10 });
        }

        /// <inheritdoc/>
        public Task<PagedResult<PledgeStatusResult>> GetStatusAsync(PledgeStatusQueryDTO query)
        {
            Seen(query);
            return Task.FromResult(new PagedResult<PledgeStatusResult> { Items = [new PledgeStatusResult { ItemId = 11, CommittedQuantity = 0, ReceivedQuantity = 15, YetToReceive = 0 }], TotalCount = 1, PageNumber = 1, PageSize = 10 });
        }

        /// <inheritdoc/>
        public Task<PledgeConfirmationResult?> GetConfirmationAsync(PledgeConfirmationQueryDTO query)
        {
            Seen(query);
            return Task.FromResult(Confirmation);
        }

        /// <inheritdoc/>
        public Task<PledgeConfirmSaveResult> ConfirmAsync(PledgeConfirmDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(input);
            bool saved = Outcome == (int)DonationOutcome.Done;
            return Task.FromResult(new PledgeConfirmSaveResult { Outcome = Outcome, EventId = input.EventId, ReceiptCount = saved ? input.Lines.Count : 0 });
        }

        private void Seen(object? input)
        {
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException("Database unavailable.");
            }
        }
    }
}
