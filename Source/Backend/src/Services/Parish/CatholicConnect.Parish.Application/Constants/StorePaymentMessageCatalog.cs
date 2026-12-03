namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// User-facing messages of the online card payment of the Virtual Store (Phase D), returned in ResultArgs.StatusMessage and shown unchanged by the frontend. Title Case, a complete
    /// sentence each, never a technical text, a provider text or a value of a payment.
    /// </summary>
    public static class StorePaymentMessages
    {
        /// <summary>Online payment is not enabled or the parish cannot take payment (refusal -47).</summary>
        public const string NotEnabled = "Online Payment Is Not Available At The Moment.";

        /// <summary>The order is not paid or awaits payment (refusal -48).</summary>
        public const string NotPaid = "This Order Has Not Been Paid Yet.";

        /// <summary>The order is not awaiting payment, is expired, or a payment is being confirmed (refusal -49).</summary>
        public const string NotAwaitingPayment = "This Order Is Not Waiting For A Payment Right Now.";

        /// <summary>The amount does not match the stored amount (refusal -50).</summary>
        public const string AmountMismatch = "The Payment Amount Does Not Match The Order.";

        /// <summary>The refund is above what is left of the payment (refusal -51).</summary>
        public const string RefundTooHigh = "The Refund Is More Than What Is Left Of The Payment.";

        /// <summary>The refund method is not allowed for a sale paid online (refusal -52).</summary>
        public const string RefundMethodNotAllowed = "This Sale Was Paid Online, So It Can Only Be Refunded To The Card.";

        /// <summary>The payment provider is not available (refusal -53, answered 503).</summary>
        public const string ProviderUnavailable = "The Payment Provider Is Not Available. Please Try Again Later.";

        /// <summary>The server has no passphrase for the merchant keys, so the account cannot be saved or used (answered 503).</summary>
        public const string NotConfigured = "Online Payment Is Not Set Up On This Server.";

        /// <summary>The hosted payment page was opened.</summary>
        public const string PaymentStarted = "Payment Started Successfully.";

        /// <summary>The webhook named a status the store does not act on.</summary>
        public const string WebhookIgnored = "Payment Status Ignored.";

        /// <summary>The webhook named a payment the store does not know (yet): the provider tries again.</summary>
        public const string WebhookNotKnownYet = "Payment Is Not Known Yet.";

        /// <summary>The payment was taken and the order is paid.</summary>
        public const string PaymentCompleted = "Payment Completed Successfully.";

        /// <summary>A bank debit was accepted; the order is paid when the bank confirms it.</summary>
        public const string PaymentProcessing = "Payment Is Being Processed.";

        /// <summary>The parish has no usable keys or does not take the chosen method.</summary>
        public const string ParishNotReady = "Online Payment Is Not Available For This Parish.";

        /// <summary>The text used when MattMoney gives no reason for a refusal (its own statusMessage is shown when it gives one, contract v3).</summary>
        public const string DeclinedReason = "Declined By The Payment Provider.";

        /// <summary>The method is not Card or eCheck.</summary>
        public const string MethodInvalid = "Choose Card Or ECheck.";

        /// <summary>The holder first name is missing.</summary>
        public const string HolderFirstNameRequired = "First Name Is Required.";

        /// <summary>The holder last name is missing.</summary>
        public const string HolderLastNameRequired = "Last Name Is Required.";

        /// <summary>The holder name has a character that is not allowed or is too long.</summary>
        public const string HolderNameInvalid = "Enter A Valid Name Of Up To 32 Letters.";

        /// <summary>The card type is not one of the four.</summary>
        public const string CardTypeInvalid = "Choose A Valid Card Type.";

        /// <summary>The card number is not valid.</summary>
        public const string CardNumberInvalid = "Enter A Valid Card Number.";

        /// <summary>The card number does not belong to the card type.</summary>
        public const string CardNumberTypeMismatch = "The Card Number Does Not Match The Card Type.";

        /// <summary>The card expiry is not valid.</summary>
        public const string CardExpiryInvalid = "Enter A Valid Expiry Month And Year.";

        /// <summary>The card has expired.</summary>
        public const string CardExpired = "The Card Has Expired.";

        /// <summary>The security code is not valid.</summary>
        public const string CvvInvalid = "Enter A Valid Security Code.";

        /// <summary>The holder type of the bank account is not valid.</summary>
        public const string AchHolderTypeInvalid = "Choose Personal Or Business.";

        /// <summary>The routing number is not valid.</summary>
        public const string RoutingNumberInvalid = "Enter A Valid 9 Digit Routing Number.";

        /// <summary>The bank account number is not valid.</summary>
        public const string BankAccountNumberInvalid = "Enter A Valid Bank Account Number.";

        /// <summary>The return of the provider was read.</summary>
        public const string ReturnChecked = "Payment Status Retrieved Successfully.";

        /// <summary>The return is not valid: its signature, its age, its member or its amount do not hold.</summary>
        public const string ReturnInvalid = "The Payment Return Is Not Valid.";

        /// <summary>The refund was requested.</summary>
        public const string RefundRequested = "Refund Requested Successfully.";

        /// <summary>The refund was sent to the provider again and is done.</summary>
        public const string RefundSent = "Refund Sent Successfully.";

        /// <summary>The refund was marked done.</summary>
        public const string RefundMarkedDone = "Refund Marked As Done Successfully.";

        /// <summary>The refund could not be sent: the provider declined it or is not available; it stays for a manual refund.</summary>
        public const string RefundSendFailed = "The Refund Could Not Be Sent. Refund It In The Payment Provider Admin And Mark It Done.";

        /// <summary>The refund is not in a state that can be sent again.</summary>
        public const string RefundNotRetryable = "Only A Failed Refund Can Be Sent Again.";

        /// <summary>The user may not refund: the refund needs the right on the returns feature too.</summary>
        public const string RefundNotAllowed = "You Do Not Have Permission To Refund Payments.";

        /// <summary>The signature of the callback is missing or wrong.</summary>
        public const string SignatureInvalid = "The Signature Is Not Valid.";

        /// <summary>The callback is not JSON.</summary>
        public const string MediaTypeInvalid = "The Request Must Be JSON.";

        /// <summary>The callback was received and applied.</summary>
        public const string CallbackApplied = "Callback Applied Successfully.";

        /// <summary>The callback was already received.</summary>
        public const string CallbackAlreadyReceived = "Callback Already Received.";

        /// <summary>The callback was received and needs no change.</summary>
        public const string CallbackIgnored = "Callback Received.";

        /// <summary>The callback is refused (another reference or amount).</summary>
        public const string CallbackRefused = "The Callback Is Not Accepted.";

        /// <summary>The payment is not found.</summary>
        public const string PaymentNotFound = "Payment Not Found.";

        /// <summary>The payment order identifier is not valid.</summary>
        public const string OrderInvalid = "Order Is Not Valid.";

        /// <summary>The submission key is required.</summary>
        public const string KeyRequired = "A Submission Key Is Required.";

        /// <summary>The submission key is too long.</summary>
        public const string KeyTooLong = "The Submission Key Is Too Long.";

        /// <summary>The payment hold is out of range.</summary>
        public const string HoldInvalid = "The Payment Hold Must Be Between 5 And 240 Minutes.";

        /// <summary>The provider organisation is required.</summary>
        public const string OrganizationInvalid = "The Provider Organization Is Not Valid.";

        /// <summary>The merchant key is too long.</summary>
        public const string OrgKeyTooLong = "The Merchant Key Is Too Long.";

        /// <summary>Validation: the Application Key is too long.</summary>
        public const string AppKeyTooLong = "Application Key Must Be At Most 64 Characters.";

        /// <summary>MattMoney's health check did not accept the Organization Key.</summary>
        public const string OrgKeyNotAccepted = "The Organization Key Was Not Accepted By MattMoney.";

        /// <summary>The MattMoney organization id is already used by another parish.</summary>
        public const string ProviderIdTaken = "The Payment Provider Id Belongs To Another Parish.";

        /// <summary>The attempt filter is out of range.</summary>
        public const string StatusInvalid = "The Payment Status Is Not Valid.";

        /// <summary>The attempt identifier is not valid.</summary>
        public const string AttemptInvalid = "Payment Is Not Valid.";

        /// <summary>The refund identifier is not valid.</summary>
        public const string RefundInvalid = "Refund Is Not Valid.";

        /// <summary>The refund needs an order or a return, not both and not neither.</summary>
        public const string RefundTargetInvalid = "A Refund Needs Either A Cancelled Order Or A Return.";

        /// <summary>The refund amount is out of range.</summary>
        public const string RefundAmountInvalid = "The Refund Amount Is Not Valid.";

        /// <summary>The refund reason is required.</summary>
        public const string RefundReasonRequired = "A Reason Is Required For A Refund.";

        /// <summary>The refund reason is too long.</summary>
        public const string RefundReasonTooLong = "The Refund Reason Is Too Long.";

        /// <summary>The refund reference is required.</summary>
        public const string RefundReferenceRequired = "The Refund Reference Is Required.";

        /// <summary>The refund reference is too long.</summary>
        public const string RefundReferenceTooLong = "The Refund Reference Is Too Long.";

        /// <summary>The payment mode is not the online payment: members pay online only.</summary>
        public const string PaymentModeInvalid = "The Payment Option Is Not Valid.";

        /// <summary>The payment settings ask for payment at hand-over: members pay online only.</summary>
        public const string PayAtHandoverNotAvailable = "Payment At Hand-Over Is Not Available. Members Pay Online Only.";

        /// <summary>A callback value is not valid.</summary>
        public const string CallbackInvalid = "The Callback Values Are Not Valid.";

        /// <summary>A return value is not valid.</summary>
        public const string ReturnValuesInvalid = "The Payment Return Values Are Not Valid.";

        /// <summary>The date range is not valid.</summary>
        public const string DateRangeInvalid = "The Date Range Is Not Valid.";
    }

    /// <summary>
    /// Log templates of the online payment: ids and codes only, never a name, e-mail, address, phone, token, page address, key, signature, raw body or processor text.
    /// </summary>
    public static class StorePaymentLogMessages
    {
        /// <summary>The call to MattMoney failed with an HTTP error (never carries a key, a token or a card or bank number).</summary>
        public const string MattMoneyCallFailed = "The MattMoney call {Operation} failed with HTTP status {StatusCode}.";

        /// <summary>The parish has no usable keys or does not take the method. {ParishId} is the parish.</summary>
        public const string MattMoneyKeyMissing = "The parish {ParishId} has no usable MattMoney keys for the payment";

        /// <summary>MattMoney refused a call. {Operation} is the call, {ParishId} the parish, {ResultCode} its code, {ResultDetail} its text (no card or key data).</summary>
        public const string MattMoneyRefused = "MattMoney refused {Operation} for parish {ParishId} with status code {ResultCode}: {ResultDetail}";

        /// <summary>The webhook named a reference the store does not know. {Reference} is MattMoney's transaction reference.</summary>
        public const string WebhookUnknown = "A payment webhook named the unknown reference {Reference}";

        /// <summary>MattMoney's fuzeID of an approved sale could not be written; the payment itself was applied. {AttemptId} is the attempt.</summary>
        public const string FuzeIdNotRecorded = "The Virtual Store could not record the MattMoney fuzeID of attempt {AttemptId}";

        /// <summary>The webhook did not carry the Organization Key of the payment's parish. {Reference} is the reference.</summary>
        public const string WebhookKeyRefused = "A payment webhook for reference {Reference} was refused: the organization key does not match";

        /// <summary>The webhook failed to apply. {Reference} is the reference.</summary>
        public const string WebhookFailed = "Error while applying a payment webhook for reference {Reference}";

        /// <summary>Log text: a payment read failed.</summary>
        public const string GetPaymentFailed = "Error while reading the Virtual Store payments of parish {ParishId}";

        /// <summary>Log text: a payment change failed.</summary>
        public const string SavePaymentFailed = "Error while changing the Virtual Store payment of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the start of a payment failed after the attempt was created. {AttemptId} is the attempt, {Status} the outcome of the provider.</summary>
        public const string StartPaymentProviderFailed = "The payment provider could not open the checkout of attempt {AttemptId} with outcome {Status}";

        /// <summary>Log text: the signature of a callback was not valid (the body and the signature are never logged).</summary>
        public const string CallbackSignatureRefused = "A payment callback was refused: the signature is not valid";

        /// <summary>Log text: a callback failed to apply.</summary>
        public const string CallbackFailed = "Error while applying a payment callback for attempt {AttemptId}";

        /// <summary>Log text: a callback was for an unknown payment (nothing is stored). {AttemptId} is the payment id of the body.</summary>
        public const string CallbackUnknownPayment = "A payment callback named the unknown payment {AttemptId}";

        /// <summary>Log text: a callback was refused (another reference or an amount that is not the stored one). {AttemptId} is the attempt, {Result} the code.</summary>
        public const string CallbackRefusedByRule = "A payment callback for attempt {AttemptId} was refused with code {Result}";

        /// <summary>Log text: a callback created an automatic refund. {RefundId} is the refund, {AttemptId} the attempt.</summary>
        public const string CallbackRefundCreated = "A payment callback for attempt {AttemptId} created the refund {RefundId}";

        /// <summary>Log text: the notification of a payment could not be written; the callback itself was applied.</summary>
        public const string PaymentNotifyFailed = "The Virtual Store could not write the payment notification of attempt {AttemptId}";

        /// <summary>Log text: a refund could not be sent or recorded. {RefundId} is the refund.</summary>
        public const string SendRefundFailed = "Error while sending the refund {RefundId}";

        /// <summary>Log text: the refund call ended without a final answer and will be tried again. {RefundId} is the refund, {Outcome} the gateway outcome.</summary>
        public const string RefundNotFinal = "The refund {RefundId} got the gateway outcome {Outcome}";

        /// <summary>Log text: the payment job failed; the next tick tries again.</summary>
        public const string PaymentJobFailed = "The Virtual Store payment job failed";

        /// <summary>Log text: the payment job expired attempts. {Count} is the number.</summary>
        public const string PaymentAttemptsExpired = "The Virtual Store payment job expired {Count} payment attempts";
    }

    /// <summary>
    /// Titles and texts of the notifications about an online payment (the notification of a member: no card data, no gateway reference).
    /// </summary>
    public static class StorePaymentNotificationContents
    {
        /// <summary>The title of the notification of a paid order.</summary>
        public const string PaidTitle = "Payment Received";

        /// <summary>The text of the notification of a paid order: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat PaidText = System.Text.CompositeFormat.Parse("Your Payment For Order {0} Was Received. Thank You.");

        /// <summary>The title of the notification of a payment that arrived after the order expired.</summary>
        public const string LatePaidTitle = "Payment Received After Expiry";

        /// <summary>The text of the notification of a payment after the order was gone: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat LatePaidText = System.Text.CompositeFormat.Parse("Your Payment For Order {0} Arrived After The Order Was Closed. It Will Be Refunded To Your Card.");

        /// <summary>The title of the notification of a double payment.</summary>
        public const string DoublePaidTitle = "Duplicate Payment";

        /// <summary>The text of the notification of a double payment: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat DoublePaidText = System.Text.CompositeFormat.Parse("Order {0} Was Paid Twice. The Second Payment Will Be Refunded To Your Card.");
    }
}
