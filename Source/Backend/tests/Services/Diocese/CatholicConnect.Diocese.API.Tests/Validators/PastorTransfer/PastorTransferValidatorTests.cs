namespace CatholicConnect.Diocese.API.Tests.Validators.PastorTransfer
{
    /// <summary>
    /// Tests for <see cref="PastorTransferMoveDTOValidator"/>, <see cref="PastorTransferDTOValidator"/> and <see cref="PastorTransferQueryDTOValidator"/>:
    /// the rules of one move, of the whole transfer (size, person once, one pastor per parish) and of the list query, each with its catalog message.
    /// </summary>
    public class PastorTransferValidatorTests
    {
        private static PastorTransferMoveDTO Move(int userId = 1, int parishId = 10, int roleId = PriestLimits.PastorRoleId, bool asParishPriest = true)
        {
            return new PastorTransferMoveDTO { UserId = userId, TargetParishId = parishId, TargetRoleId = roleId, AsParishPriest = asParishPriest };
        }

        private static PastorTransferDTO Transfer(params PastorTransferMoveDTO[] moves)
        {
            return new PastorTransferDTO { Moves = [.. moves] };
        }

        [Fact]
        public void Move_Complete_IsValid()
        {
            Assert.True(new PastorTransferMoveDTOValidator().Validate(Move()).IsValid);
        }

        [Theory]
        [InlineData(PriestLimits.PastorRoleId)]
        [InlineData(PriestLimits.AssociatePastorRoleId)]
        [InlineData(PriestLimits.AssistantPastorRoleId)]
        public void Move_ClergyRole_IsValid(int roleId)
        {
            Assert.True(new PastorTransferMoveDTOValidator().Validate(Move(roleId: roleId)).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(8)]
        [InlineData(35)]
        public void Move_RoleOutsideTheClergyRoles_Fails(int roleId)
        {
            var errors = new PastorTransferMoveDTOValidator().Validate(Move(roleId: roleId)).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(PastorTransferMoveDTO.TargetRoleId) && error.ErrorMessage == DioceseMessages.TransferRoleInvalid);
        }

        [Fact]
        public void Move_ToACluster_IsValid()
        {
            var move = Move();
            move.TargetClusterId = 3;

            Assert.True(new PastorTransferMoveDTOValidator().Validate(move).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void Move_InvalidCluster_Fails(int clusterId)
        {
            var move = Move();
            move.TargetClusterId = clusterId;

            var errors = new PastorTransferMoveDTOValidator().Validate(move).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(PastorTransferMoveDTO.TargetClusterId) && error.ErrorMessage == DioceseMessages.TransferClusterInvalid);
        }

        [Fact]
        public void Move_NoPersonOrParish_ListsBoth()
        {
            var errors = new PastorTransferMoveDTOValidator().Validate(Move(userId: 0, parishId: 0)).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(PastorTransferMoveDTO.UserId) && error.ErrorMessage == DioceseMessages.TransferUserRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PastorTransferMoveDTO.TargetParishId) && error.ErrorMessage == DioceseMessages.TransferParishRequired);
        }

        [Fact]
        public void Transfer_OneValidMove_IsValid()
        {
            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(Move())).IsValid);
        }

        [Fact]
        public void Transfer_NoMoves_Fails()
        {
            var errors = new PastorTransferDTOValidator().Validate(Transfer()).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.TransferMovesRequired);
        }

        [Fact]
        public void Transfer_ExactlyTheMaximumMoves_IsValid()
        {
            var moves = Enumerable.Range(1, PastorTransferLimits.MaxMoves).Select(id => Move(userId: id, parishId: id, roleId: PriestLimits.AssociatePastorRoleId)).ToArray();

            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(moves)).IsValid);
        }

        [Fact]
        public void Transfer_OneMoveOverTheMaximum_Fails()
        {
            var moves = Enumerable.Range(1, PastorTransferLimits.MaxMoves + 1).Select(id => Move(userId: id, parishId: id, roleId: PriestLimits.AssociatePastorRoleId)).ToArray();

            var errors = new PastorTransferDTOValidator().Validate(Transfer(moves)).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.TransferTooManyMoves);
        }

        [Fact]
        public void Transfer_APersonTwice_Fails()
        {
            var errors = new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10), Move(userId: 1, parishId: 11, roleId: PriestLimits.AssociatePastorRoleId))).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.TransferPersonDuplicate);
        }

        [Fact]
        public void Transfer_TwoPastorsToOneParish_Fails()
        {
            var errors = new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10), Move(userId: 2, parishId: 10))).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.TransferPastorConflict);
        }

        [Fact]
        public void Transfer_TwoPastorsNotParishPriestToOneParish_IsValid()
        {
            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10, asParishPriest: false), Move(userId: 2, parishId: 10, asParishPriest: false))).IsValid);
        }

        [Fact]
        public void Transfer_AParishPriestAndAPastorToOneParish_IsValid()
        {
            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10), Move(userId: 2, parishId: 10, asParishPriest: false))).IsValid);
        }

        [Fact]
        public void Transfer_TwoParishPriestsToOneParish_Fails()
        {
            var errors = new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10, asParishPriest: true), Move(userId: 2, parishId: 10, asParishPriest: true))).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.TransferPastorConflict);
        }

        [Fact]
        public void Transfer_TwoAssociatesWithTheFlagToOneParish_IsValid()
        {
            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10, roleId: PriestLimits.AssociatePastorRoleId), Move(userId: 2, parishId: 10, roleId: PriestLimits.AssociatePastorRoleId))).IsValid);
        }

        [Fact]
        public void Transfer_APastorAndAnAssociateToOneParish_IsValid()
        {
            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10), Move(userId: 2, parishId: 10, roleId: PriestLimits.AssociatePastorRoleId))).IsValid);
        }

        [Fact]
        public void Transfer_TwoPastorsToDifferentParishes_IsValid()
        {
            Assert.True(new PastorTransferDTOValidator().Validate(Transfer(Move(userId: 1, parishId: 10), Move(userId: 2, parishId: 11))).IsValid);
        }

        [Fact]
        public void Transfer_AnInvalidMoveInsideTheList_IsReportedWithItsIndex()
        {
            var errors = new PastorTransferDTOValidator().Validate(Transfer(Move(), Move(userId: 2, parishId: 11, roleId: 99))).Errors;

            Assert.Contains(errors, error => error.PropertyName == "Moves[1].TargetRoleId" && error.ErrorMessage == DioceseMessages.TransferRoleInvalid);
        }

        [Fact]
        public void Query_Defaults_IsValid()
        {
            Assert.True(new PastorTransferQueryDTOValidator().Validate(new PastorTransferQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(PastorTransferType.Parish)]
        [InlineData(PastorTransferType.Cluster)]
        public void Query_TypeFilter_NullParishOrCluster_IsValid(PastorTransferType? transferType)
        {
            Assert.True(new PastorTransferQueryDTOValidator().Validate(new PastorTransferQueryDTO { TransferType = transferType }).IsValid);
        }

        [Fact]
        public void Query_UnknownTypeFilter_Fails()
        {
            var errors = new PastorTransferQueryDTOValidator().Validate(new PastorTransferQueryDTO { TransferType = (PastorTransferType)3 }).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(PastorTransferQueryDTO.TransferType) && error.ErrorMessage == DioceseMessages.TransferTypeInvalid);
        }

        [Fact]
        public void Query_PageNumberZero_FailsOnTheSharedPagingRule()
        {
            Assert.False(new PastorTransferQueryDTOValidator().Validate(new PastorTransferQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
