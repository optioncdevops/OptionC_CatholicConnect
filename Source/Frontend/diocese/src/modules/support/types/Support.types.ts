/**
 * Types of the Support page. The message goes to the legacy OptionC Diocese API through the Diocese API's forwarder
 * (`/diocese/api/v1/Legacy/SecureMessage/SendMessage`; Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md, section 22).
 */

/** The form values: what the person writes. */
export interface SupportMessageFormValues {
  subject: string
  message: string
}

/**
 * The body of the legacy send: the subject and the text only. The sender (name, e-mail, phone) is never typed: the fixed legacy API takes it
 * from the signed-in user, sends to the support address and copies the user's own e-mail, so the page cannot address anybody else.
 */
export interface SupportMessageInput {
  subject: string
  message: string
}
