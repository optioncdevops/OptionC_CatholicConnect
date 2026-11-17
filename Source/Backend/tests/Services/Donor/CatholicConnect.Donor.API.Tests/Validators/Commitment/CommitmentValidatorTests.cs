namespace CatholicConnect.Donor.API.Tests.Validators.Commitment
{
    /// <summary>
    /// Tests of the pledge save and delete validators: quantities 0 to 9,999, a date not in the past for a pledged line, the group of a group
    /// pledge, the line count and duplicates, and exactly one pledge on a delete (legacy defect 12: nothing was checked on the server).
    /// </summary>
    public class CommitmentValidatorTests
    {
        private static PledgeSaveDTO Save()
        {
            return new PledgeSaveDTO { EventId = 27, DonorTypeId = 1, Lines = [new PledgeLineDTO { ItemId = 32, Quantity = 5, CommittedOn = DateTime.Today.AddDays(3) }] };
        }

        private static string Error(PledgeSaveDTO input)
        {
            return Assert.Single(new PledgeSaveDTOValidator().Validate(input).Errors).ErrorMessage;
        }

        /// <summary>An individual pledge with a future date is valid; so is today.</summary>
        [Fact]
        public void Save_IndividualPledge_IsValid()
        {
            var input = Save();
            Assert.True(new PledgeSaveDTOValidator().Validate(input).IsValid);

            input.Lines[0].CommittedOn = DateTime.Today;
            Assert.True(new PledgeSaveDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A date in the past answers 400.</summary>
        [Fact]
        public void Save_PastDate_FailsWithCommittedDateInPast()
        {
            var input = Save();
            input.Lines[0].CommittedOn = DateTime.Today.AddDays(-1);

            Assert.Equal(DonorMessages.CommittedDateInPast, Error(input));
        }

        /// <summary>A pledged line without a date answers 400.</summary>
        [Fact]
        public void Save_NoDate_FailsWithCommittedDateRequired()
        {
            var input = Save();
            input.Lines[0].CommittedOn = null;

            Assert.Equal(DonorMessages.CommittedDateRequired, Error(input));
        }

        /// <summary>Quantity 0 removes the pledge and needs no date, even a past one.</summary>
        [Fact]
        public void Save_QuantityZero_NeedsNoDate()
        {
            var input = Save();
            input.Lines[0].Quantity = 0;
            input.Lines[0].CommittedOn = DateTime.Today.AddDays(-10);

            Assert.True(new PledgeSaveDTOValidator().Validate(input).IsValid);
        }

        /// <summary>Quantities outside 0 to 9,999 answer 400.</summary>
        /// <param name="quantity">The quantity.</param>
        [Theory]
        [InlineData(-1)]
        [InlineData(10000)]
        public void Save_QuantityOutOfRange_FailsWithPledgeQuantityRange(int quantity)
        {
            var input = Save();
            input.Lines[0].Quantity = quantity;

            Assert.Equal(DonorMessages.PledgeQuantityRange, Error(input));
        }

        /// <summary>A group pledge needs the group; an individual one does not.</summary>
        [Fact]
        public void Save_GroupWithoutGroup_FailsWithGroupRequired()
        {
            var input = Save();
            input.DonorTypeId = 2;

            Assert.Equal(DonorMessages.GroupRequired, Error(input));

            input.GroupId = 17;
            Assert.True(new PledgeSaveDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A donor type other than 1 or 2 answers 400.</summary>
        [Fact]
        public void Save_UnknownDonorType_FailsWithDonorTypeInvalid()
        {
            var input = Save();
            input.DonorTypeId = 3;

            Assert.Equal(DonorMessages.DonorTypeInvalid, Error(input));
        }

        /// <summary>No line, the same item twice and more than 50 lines answer 400.</summary>
        [Fact]
        public void Save_Lines_AreChecked()
        {
            var input = Save();
            input.Lines = [];
            Assert.Equal(DonorMessages.PledgeLinesRequired, Error(input));

            input.Lines = [new PledgeLineDTO { ItemId = 32 }, new PledgeLineDTO { ItemId = 32 }];
            Assert.Equal(DonorMessages.PledgeLinesDuplicate, Error(input));

            input.Lines = [.. Enumerable.Range(1, 51).Select(id => new PledgeLineDTO { ItemId = id })];
            Assert.Equal(DonorMessages.PledgeLinesTooMany, Error(input));
        }

        /// <summary>The event and the item ids are required.</summary>
        [Fact]
        public void Save_MissingIds_Fail()
        {
            var input = Save();
            input.EventId = 0;
            Assert.Equal(DonorMessages.EventRequired, Error(input));

            input = Save();
            input.Lines[0].ItemId = 0;
            Assert.Equal(DonorMessages.ItemInvalid, Error(input));
        }

        /// <summary>A delete names exactly one pledge.</summary>
        /// <param name="commitmentId">The item pledge.</param>
        /// <param name="donationId">The money pledge.</param>
        /// <param name="valid">Whether the query is valid.</param>
        [Theory]
        [InlineData(9, null, true)]
        [InlineData(null, 281, true)]
        [InlineData(null, null, false)]
        [InlineData(9, 281, false)]
        [InlineData(0, null, false)]
        public void Delete_ExactlyOnePledge(int? commitmentId, int? donationId, bool valid)
        {
            var result = new CommitmentDeleteDTOValidator().Validate(new CommitmentDeleteDTO { CommitmentId = commitmentId, DonationId = donationId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.PledgeDeleteTarget, Assert.Single(result.Errors).ErrorMessage);
            }
        }
    }
}
