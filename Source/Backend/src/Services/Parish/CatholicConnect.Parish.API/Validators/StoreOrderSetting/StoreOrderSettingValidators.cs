namespace CatholicConnect.Parish.API.Validators.StoreOrderSetting
{
    /// <summary>
    /// FluentValidation validator for StoreOrderSettingDTO: a hold time of 1 to 720 hours, 1 to 50 open orders per member, 1 to 100 lines per order and pickup instructions within
    /// their column; when the delivery setting is given, the choice about payment on delivery is required and the delivery note is within its column.
    /// </summary>
    public class StoreOrderSettingDTOValidator: AbstractValidator<StoreOrderSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the Order Settings page.
        /// </summary>
        public StoreOrderSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ReservationHours).InclusiveBetween(1, StoreLimits.ReservationHoursMax).WithMessage(ParishMessages.StoreReservationHoursInvalid);
            RuleFor(input => input.MaxOpenOrdersPerMember).InclusiveBetween(1, StoreLimits.OpenOrdersMax).WithMessage(ParishMessages.StoreMaxOpenOrdersInvalid);
            RuleFor(input => input.MaxLinesPerOrder).InclusiveBetween(1, StoreLimits.OrderLinesMax).WithMessage(ParishMessages.StoreMaxLinesInvalid);
            RuleFor(input => input.PickupInstructions).MaximumLength(StoreLimits.PickupInstructionsMaxLength).WithMessage(ParishMessages.StorePickupInstructionsTooLong);
            RuleFor(input => input.AllowCashOnDelivery).NotNull().WithMessage(ParishMessages.StoreCashOnDeliveryRequired).When(input => input.DeliveryEnabled is not null);
            RuleFor(input => input.DeliveryNote).MaximumLength(StoreLimits.DeliverySettingNoteMaxLength).WithMessage(ParishMessages.StoreDeliverySettingNoteTooLong);
        }
    }
}
