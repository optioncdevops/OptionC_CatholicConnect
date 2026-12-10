import { z } from 'zod'

/** The column sizes of Parish.CertificateRequest and the rules of the API validators (`CertificateRequestLimits`); the API is authoritative. */
export const CERTIFICATE_REQUEST_LIMITS = Object.freeze({ purpose: 200, remarks: 500, maxItems: 10 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const CERTIFICATE_REQUEST_MESSAGES = Object.freeze({
  purposeRequired: 'Purpose Is Required.',
  purposeTooLong: 'Purpose Must Be 200 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
  itemsRequired: 'Select At Least One Certificate.',
  tooManyItems: 'A Request Can Ask For At Most 10 Certificates.',
} as const)

/** The schema of the New Request form: a preview of the API validator with the same texts. The server checks again that every entry is the member's and free. */
export const certificateRequestSchema = () =>
  z.object({
    purpose: z.string().trim().min(1, CERTIFICATE_REQUEST_MESSAGES.purposeRequired).max(CERTIFICATE_REQUEST_LIMITS.purpose, CERTIFICATE_REQUEST_MESSAGES.purposeTooLong),
    remarks: z.string().max(CERTIFICATE_REQUEST_LIMITS.remarks, CERTIFICATE_REQUEST_MESSAGES.remarksTooLong),
  })

/** The certificate rule of a new request: at least one and at most `maxItems`; the message to show, or undefined when the choice is valid. */
export const certificateItemsError = (count: number): string | undefined => {
  if (count === 0) return CERTIFICATE_REQUEST_MESSAGES.itemsRequired
  if (count > CERTIFICATE_REQUEST_LIMITS.maxItems) return CERTIFICATE_REQUEST_MESSAGES.tooManyItems
  return undefined
}
