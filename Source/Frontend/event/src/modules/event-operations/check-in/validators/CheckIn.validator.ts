/** The size of Event.Attendee.AttendeeCode (`AT` + 10 characters); the API validator is authoritative. */
export const CHECK_IN_FIELD_LIMITS = Object.freeze({ attendeeCode: 12 } as const)

/** The texts of the scan box rules: the same as the API validator (`CheckInDTOValidator`). */
export const CHECK_IN_MESSAGES = Object.freeze({
  codeRequired: 'Attendee code is required.',
  codeInvalid: 'Attendee code must be 1 to 12 letters or digits.',
} as const)

/** The Check-In Status filter: the values of the select (text), in the order shown. */
export const CHECK_IN_STATUS = Object.freeze({ all: 'all', checkedIn: 'checkedIn', notCheckedIn: 'notCheckedIn' } as const)

const CODE_PATTERN = /^[A-Za-z0-9]+$/

/** The message of a refused scan box value, or `undefined` when the code may be sent. */
export const validateAttendeeCode = (code: string): string | undefined => {
  const value = code.trim()
  if (value.length === 0) return CHECK_IN_MESSAGES.codeRequired
  if (value.length > CHECK_IN_FIELD_LIMITS.attendeeCode || !CODE_PATTERN.test(value)) return CHECK_IN_MESSAGES.codeInvalid
  return undefined
}
