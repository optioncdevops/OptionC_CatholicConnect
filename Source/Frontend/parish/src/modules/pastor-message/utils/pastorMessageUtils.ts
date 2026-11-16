import type { PastorMessage, PastorMessageFormValues } from '../types/PastorMessage.types'

/** Fills the form from the API row (an empty message when none was saved). */
export const toPastorMessageFormValues = (message: PastorMessage | undefined): PastorMessageFormValues => ({ message: message?.message ?? '' })