//#region API rows

/** A saved card or bank account of the donor (`PaymentMethod/List`): only its last four digits travel, never the number. */
export interface PaymentMethod {
  paymentMethodId: number
  /** 1 Card, 2 eCheck. */
  methodType: number
  last4: string
  /** 1 American Express, 2 Discover, 3 MasterCard, 4 Visa; `null` for an eCheck. */
  cardType: number | null
  expirationMonth: number | null
  expirationYear: number | null
  /** 0 Personal, 1 Business; `null` for a card. */
  achHolderType: number | null
  holderFirstName: string
  holderLastName: string
  isPrimary: boolean
  createdAt: string | null
}

/** The answer of `PaymentMethod/Add`: the new method and whether it became the Primary one (the first of the organisation does). */
export interface PaymentMethodAdded {
  paymentMethodId: number
  isPrimary: boolean
}

//#endregion

//#region Inputs

/**
 * The typed details of a new card or bank account, sent once to the Donor API, which tokenises them with MattMoney. The card and bank numbers
 * and the CVV are never stored in the browser: they live only in the open form and in the request.
 */
export interface PaymentMethodFields {
  methodType: number
  holderFirstName: string
  holderLastName: string
  cardType: number | null
  cardNumber: string | null
  expirationMonth: number | null
  expirationYear: number | null
  cvv: string | null
  achHolderType: number | null
  routingNumber: string | null
  accountNumber: string | null
}

/** The body of `PaymentMethod/Add`: the details and the organisation the method is saved for. */
export interface PaymentMethodAddInput extends PaymentMethodFields {
  organizationId: number
}

/** The payment of a donation (`payment` of `Giving/SaveDonation` and `Giving/UpdateSchedule`): exactly one of a saved method and a new one, or neither when no payment is due. */
export interface PaymentChoice {
  paymentMethodId: number | null
  newPaymentMethod: PaymentMethodFields | null
}

//#endregion

//#region Form values

/** The values of the add form, as the controls hold them (selects and numbers as text). */
export interface PaymentMethodFormValues {
  methodType: string
  holderFirstName: string
  holderLastName: string
  cardType: string
  cardNumber: string
  expirationMonth: string
  expirationYear: string
  cvv: string
  achHolderType: string
  routingNumber: string
  accountNumber: string
}

/** What the add dialog hears back from its page: success, or the refusal (the API's message and MattMoney's reason, when it gave one). */
export type PaymentMethodSubmitResult = { saved: true } | { saved: false; message: string; failedReason: string | null }

//#endregion
