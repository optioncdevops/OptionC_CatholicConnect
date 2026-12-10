namespace CatholicConnect.Diocese.API.Validators.PastorTransfer
{
    /// <summary>
    /// FluentValidation validator for PastorTransferMoveDTO (one move): the person and the target parish are required and the target role is Pastor, Associate Pastor or
    /// Assistant Pastor. Whether the person and the parish belong to the diocese is a business rule of the procedure.
    /// </summary>
    public class PastorTransferMoveDTOValidator: AbstractValidator<PastorTransferMoveDTO>
    {
        /// <summary>
        /// Declares the rules of one move.
        /// </summary>
        public PastorTransferMoveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(move => move.UserId).GreaterThan(0).WithMessage(DioceseMessages.TransferUserRequired);
            RuleFor(move => move.TargetParishId).GreaterThan(0).WithMessage(DioceseMessages.TransferParishRequired);
            RuleFor(move => move.TargetRoleId).Must(role => role is PriestLimits.PastorRoleId or PriestLimits.AssociatePastorRoleId or PriestLimits.AssistantPastorRoleId).WithMessage(DioceseMessages.TransferRoleInvalid);
            RuleFor(move => move.TargetClusterId).GreaterThan(0).WithMessage(DioceseMessages.TransferClusterInvalid).When(move => move.TargetClusterId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PastorTransferDTO (the transfer): one to 200 moves, each valid, a person at most once and at most one parish priest (role 6 with
    /// AsParishPriest) per target parish; any number of pastors that are not the parish priest may go to one parish (script 614).
    /// These are the same rules as the procedure's, which stays authoritative; the validator answers them before the database is reached.
    /// </summary>
    public class PastorTransferDTOValidator: AbstractValidator<PastorTransferDTO>
    {
        /// <summary>
        /// Declares the rules of the transfer.
        /// </summary>
        public PastorTransferDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Moves).NotEmpty().WithMessage(DioceseMessages.TransferMovesRequired).Must(moves => moves.Count <= PastorTransferLimits.MaxMoves).WithMessage(DioceseMessages.TransferTooManyMoves);
            RuleForEach(input => input.Moves).NotNull().WithMessage(DioceseMessages.TransferMovesRequired).SetValidator(new PastorTransferMoveDTOValidator());
            RuleFor(input => input.Moves).Must(moves => moves.Select(move => move.UserId).Distinct().Count() == moves.Count).WithMessage(DioceseMessages.TransferPersonDuplicate);
            RuleFor(input => input.Moves).Must(moves => moves.Where(IsParishPriestMove).Select(move => move.TargetParishId).Distinct().Count() == moves.Count(IsParishPriestMove)).WithMessage(DioceseMessages.TransferPastorConflict);
        }

        /// <summary>
        /// Says whether a move makes the person the parish priest of the target parish: role 6 (Pastor) with AsParishPriest.
        /// </summary>
        /// <param name="move">The move to look at.</param>
        /// <returns>True for a parish priest move.</returns>
        private static bool IsParishPriestMove(PastorTransferMoveDTO move)
        {
            return move.TargetRoleId == PriestLimits.PastorRoleId && move.AsParishPriest;
        }
    }

    /// <summary>
    /// FluentValidation validator for PastorTransferQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator) and a Type filter that is Parish or Cluster.
    /// </summary>
    public class PastorTransferQueryDTOValidator: AbstractValidator<PastorTransferQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PastorTransferQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.TransferType).IsInEnum().WithMessage(DioceseMessages.TransferTypeInvalid).When(query => query.TransferType is not null);
        }
    }
}
