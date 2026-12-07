//#region Inputs

/**
 * The typed details of a card or bank account, sent once to the Parish API, which stores them at MattMoney and charges the order. The card and bank numbers and the CVV
 * are never stored in the browser: they live only in the open form and in the request.
 */
export interface StorePayMethodFields {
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

/** The body of `StoreShop/PayOrder`: the order to pay and the details typed for it (the amount is the API's, never a value of the request). */
export interface StorePayOrderInput extends StorePayMethodFields {
  orderId: number
  /** One key for one press of Save: the API answers a repeat of the same key with the first answer, so a double press cannot pay twice. */
  idempotencyKey: string
}

//#endregion

//#region Form values

/** The values of the payment form, as the controls hold them (selects and numbers as text). */
export interface StorePayMethodFormValues {
  methodType: string
  holderFirstName: string
  holderLastName: string
  cardNumber: string
  expirationMonth: string
  expirationYear: string
  cvv: string
  achHolderType: string
  routingNumber: string
  accountNumber: string
}

//#endregion
