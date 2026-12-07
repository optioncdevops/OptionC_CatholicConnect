namespace CatholicConnect.Parish.API.Tests.Validators.StorePayment
{
    /// <summary>
    /// Tests for the online payment validators of the Virtual Store: the settings (hold 5 to 240), the account (organisation above 0, key length), the start (order and key), the signed
    /// return (ids, result code, lengths, 64-hex signature), the queue query (paging, sort whitelist, status, day range), the payment id, the report days, the refund request (exactly one of
    /// order or return, amount, reason, key), the refund ids, the manual close (reference) and the provider callback (reference, payment, status 0 to 7, amount, lengths), and the payment
    /// mode of placing an order. Every message is the catalog text.
    /// </summary>
    public class StorePaymentValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A hold of 5 to 240 minutes passes; anything else is refused with the catalog text.</summary>
        /// <param name="minutes">The hold.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(4, false)]
        [InlineData(5, true)]
        [InlineData(30, true)]
        [InlineData(240, true)]
        [InlineData(241, false)]
        public void Settings_HoldRange(int minutes, bool valid)
        {
            var result = new StorePaymentSettingDTOValidator().Validate(new StorePaymentSettingDTO { PaymentHoldMinutes = minutes });

            Assert.Equal(valid, result.IsValid);
            Assert.All(Messages(result), message => Assert.Equal(StorePaymentMessages.HoldInvalid, message));
        }

        /// <summary>The account needs an organisation above 0 and a key within its column; no key is allowed (it keeps the saved one).</summary>
        [Fact]
        public void Account_OrganizationAndKeyLength()
        {
            var validator = new StorePaymentAccountDTOValidator();

            Assert.Equal([StorePaymentMessages.OrganizationInvalid], Messages(validator.Validate(new StorePaymentAccountDTO { ProviderOrganizationId = 0 })));
            Assert.Equal([StorePaymentMessages.OrgKeyTooLong], Messages(validator.Validate(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = new string('k', StorePaymentLimits.OrgKeyMaxLength + 1) })));
            Assert.True(validator.Validate(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = new string('k', StorePaymentLimits.OrgKeyMaxLength) }).IsValid);
            Assert.True(validator.Validate(new StorePaymentAccountDTO { ProviderOrganizationId = 5 }).IsValid);
            Assert.Equal([StorePaymentMessages.AppKeyTooLong], Messages(validator.Validate(new StorePaymentAccountDTO { ProviderOrganizationId = 5, AppKey = new string('k', StorePaymentLimits.AppKeyMaxLength + 1) })));
            Assert.True(validator.Validate(new StorePaymentAccountDTO { ProviderOrganizationId = 5, AppKey = new string('k', StorePaymentLimits.AppKeyMaxLength) }).IsValid);
        }

        /// <summary>The start needs an order above 0 and a submission key of at most 64 characters.</summary>
        [Fact]
        public void Start_OrderAndKey()
        {
            var validator = new StorePaymentStartDTOValidator();

            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StorePaymentStartDTO { OrderId = 0, IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.KeyRequired], Messages(validator.Validate(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = " " })));
            Assert.Equal([StorePaymentMessages.KeyTooLong], Messages(validator.Validate(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = new string('k', 65) })));
            Assert.True(validator.Validate(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = new string('k', 64) }).IsValid);
        }

        /// <summary>Builds a valid return.</summary>
        /// <returns>The return.</returns>
        private static StorePaymentReturnDTO Return()
        {
            return new StorePaymentReturnDTO { OrderId = 7, PaymentId = 41, PartnerUserId = 7, MMUserId = 5, ResultCode = 0, RefId = "R1", TotalAmount = "25.50", T = 1795000000, Sig = new string('a', 64) };
        }

        /// <summary>A signed return with valid values passes; a bad id, code, length, time or signature is refused.</summary>
        [Fact]
        public void Return_ValuesAndSignatureShape()
        {
            var validator = new StorePaymentReturnDTOValidator();

            Assert.True(validator.Validate(Return()).IsValid);
            StorePaymentReturnDTO[] bad =
            [
                Return().With(input => input.OrderId = 0), Return().With(input => input.PaymentId = 0), Return().With(input => input.PartnerUserId = 0), Return().With(input => input.ResultCode = 100),
                Return().With(input => input.RefId = new string('r', 101)), Return().With(input => input.TotalAmount = new string('9', 21)), Return().With(input => input.T = 0)
            ];
            Assert.All(bad, input => Assert.False(validator.Validate(input).IsValid));
            Assert.Equal([StorePaymentMessages.ReturnInvalid], Messages(validator.Validate(Return().With(input => input.Sig = new string('z', 64)))));
            Assert.Equal([StorePaymentMessages.ReturnInvalid], Messages(validator.Validate(Return().With(input => input.Sig = "abc"))));
        }

        /// <summary>The queue query passes with a known sort, status and days; an unknown sort, status or reversed days are refused.</summary>
        [Fact]
        public void Query_SortStatusAndDays()
        {
            var validator = new StorePaymentQueryDTOValidator();

            Assert.True(validator.Validate(new StorePaymentQueryDTO { SortBy = StorePaymentLimits.SortByAmount, AttemptStatus = 4, DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30) }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StorePaymentQueryDTO { SortBy = "member" })));
            Assert.Equal([StorePaymentMessages.StatusInvalid], Messages(validator.Validate(new StorePaymentQueryDTO { AttemptStatus = 10 })));
            Assert.Equal([StorePaymentMessages.StatusInvalid], Messages(validator.Validate(new StorePaymentQueryDTO { AttemptStatus = 0 })));
            Assert.Equal([StorePaymentMessages.DateRangeInvalid], Messages(validator.Validate(new StorePaymentQueryDTO { DateFrom = new DateTime(2026, 11, 30), DateTo = new DateTime(2026, 11, 1) })));
            Assert.False(validator.Validate(new StorePaymentQueryDTO { PageNumber = 0 }).IsValid);
        }

        /// <summary>The payment id must be above 0 and the report days must not run backwards.</summary>
        [Fact]
        public void PaymentIdAndReportDays()
        {
            Assert.Equal([StorePaymentMessages.AttemptInvalid], Messages(new StorePaymentIdDTOValidator().Validate(new StorePaymentIdDTO { AttemptId = 0 })));
            Assert.True(new StorePaymentIdDTOValidator().Validate(new StorePaymentIdDTO { AttemptId = 1 }).IsValid);
            Assert.True(new StorePaymentReportQueryDTOValidator().Validate(new StorePaymentReportQueryDTO()).IsValid);
            Assert.Equal([StorePaymentMessages.DateRangeInvalid], Messages(new StorePaymentReportQueryDTOValidator().Validate(new StorePaymentReportQueryDTO { DateFrom = new DateTime(2026, 11, 30), DateTo = new DateTime(2026, 11, 1) })));
        }

        /// <summary>A refund names exactly one of a cancelled order or a return, an amount above 0 when given, a reason and a key.</summary>
        [Fact]
        public void RefundRequest_TargetAmountReasonAndKey()
        {
            var validator = new StorePaymentRefundRequestDTOValidator();

            Assert.True(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "Cancelled", IdempotencyKey = "K" }).IsValid);
            Assert.True(validator.Validate(new StorePaymentRefundRequestDTO { ReturnId = 3, Amount = 5m, Reason = "Return", IdempotencyKey = "K" }).IsValid);
            Assert.Equal([StorePaymentMessages.RefundTargetInvalid], Messages(validator.Validate(new StorePaymentRefundRequestDTO { Reason = "x", IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.RefundTargetInvalid], Messages(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, ReturnId = 3, Reason = "x", IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.RefundAmountInvalid], Messages(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, Amount = 0m, Reason = "x", IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.RefundAmountInvalid], Messages(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, Amount = -1m, Reason = "x", IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.RefundReasonRequired], Messages(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "", IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.RefundReasonTooLong], Messages(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = new string('r', 251), IdempotencyKey = "K" })));
            Assert.Equal([StorePaymentMessages.KeyRequired], Messages(validator.Validate(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "x", IdempotencyKey = "" })));
        }

        /// <summary>The retry needs a refund and a payment; the manual close needs a refund and a reference of at most 100 characters.</summary>
        [Fact]
        public void RefundIdsAndManualClose()
        {
            Assert.Equal([StorePaymentMessages.RefundInvalid], Messages(new StorePaymentRefundIdDTOValidator().Validate(new StorePaymentRefundIdDTO { RefundId = 0, AttemptId = 1 })));
            Assert.Equal([StorePaymentMessages.AttemptInvalid], Messages(new StorePaymentRefundIdDTOValidator().Validate(new StorePaymentRefundIdDTO { RefundId = 1, AttemptId = 0 })));
            Assert.Equal([StorePaymentMessages.RefundReferenceRequired], Messages(new StorePaymentRefundDoneDTOValidator().Validate(new StorePaymentRefundDoneDTO { RefundId = 1, GatewayRefundReference = "" })));
            Assert.Equal([StorePaymentMessages.RefundReferenceTooLong], Messages(new StorePaymentRefundDoneDTOValidator().Validate(new StorePaymentRefundDoneDTO { RefundId = 1, GatewayRefundReference = new string('r', 101) })));
            Assert.True(new StorePaymentRefundDoneDTOValidator().Validate(new StorePaymentRefundDoneDTO { RefundId = 1, GatewayRefundReference = "ADMIN-77" }).IsValid);
        }

        /// <summary>A callback needs a reference, a payment above 0, a status of 0 to 7 and a non-negative amount; every refusal is the callback text.</summary>
        [Fact]
        public void Callback_Values()
        {
            var validator = new StorePaymentCallbackDTOValidator();
            var good = new StorePaymentCallbackDTO { ProviderReference = "R", PaymentId = 41, PartnerUserId = 7, PaymentStatusId = 3, Amount = 25.50m, EventKey = "E1" };

            Assert.True(validator.Validate(good).IsValid);
            StorePaymentCallbackDTO[] bad =
            [
                new() { ProviderReference = "", PaymentId = 41 }, new() { ProviderReference = new string('r', 101), PaymentId = 41 }, new() { ProviderReference = "R", PaymentId = 0 }, new() { ProviderReference = "R", PaymentId = 41, PaymentStatusId = 8 },
                new() { ProviderReference = "R", PaymentId = 41, PaymentStatusId = -1 }, new() { ProviderReference = "R", PaymentId = 41, Amount = -1m }, new() { ProviderReference = "R", PaymentId = 41, EventKey = new string('e', 101) },
                new() { ProviderReference = "R", PaymentId = 41, FailedReason = new string('f', 501) }, new() { ProviderReference = "R", PaymentId = 41, PartnerUserId = -1 }
            ];
            Assert.All(bad, input =>
            {
                var result = validator.Validate(input);
                Assert.False(result.IsValid);
                Assert.All(Messages(result), message => Assert.Equal(StorePaymentMessages.CallbackInvalid, message));
            });
        }

        /// <summary>Placing an order accepts the payment mode 2 (online) only: members pay online.</summary>
        /// <param name="mode">The payment mode.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(0, false)]
        [InlineData(1, false)]
        [InlineData(2, true)]
        [InlineData(3, false)]
        public void PlaceOrder_PaymentMode(byte mode, bool valid)
        {
            var result = new StoreOrderPlaceDTOValidator().Validate(new StoreOrderPlaceDTO { PaymentMode = mode, IdempotencyKey = "6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11" });

            Assert.Equal(valid, result.IsValid);
            Assert.All(Messages(result), message => Assert.Equal(StorePaymentMessages.PaymentModeInvalid, message));
        }
    }

    /// <summary>
    /// Helper for the validator tests: changes a form in place and returns it, so a case reads as one expression.
    /// </summary>
    public static class StorePaymentReturnExtensions
    {
        /// <summary>Applies a change to the return and returns it.</summary>
        /// <param name="input">The return.</param>
        /// <param name="change">The change.</param>
        /// <returns>The same return.</returns>
        public static StorePaymentReturnDTO With(this StorePaymentReturnDTO input, Action<StorePaymentReturnDTO> change)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(change);
            change(input);
            return input;
        }
    }
}
