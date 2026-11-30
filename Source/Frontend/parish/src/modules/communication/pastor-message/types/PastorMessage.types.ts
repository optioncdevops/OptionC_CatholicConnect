/** The pastor message of the parish (`PastorMessageResult`): the text and its last change (null when none was saved). */
export interface PastorMessage {
  message: string
  changedAt: string | null
}

/** The value of the form. */
export interface PastorMessageFormValues {
  message: string
}