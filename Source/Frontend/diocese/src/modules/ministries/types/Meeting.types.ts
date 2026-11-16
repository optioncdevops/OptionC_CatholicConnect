/** A meeting as the list receives it (`MeetingSummaryResult`): the counts come from the server. */
export interface MeetingSummary {
  id: number
  name: string
  venue: string | null
  attendees: number
  startsAt: string
  endsAt: string
  actionItemCount: number
  attachmentCount: number
}

/** An action item of a meeting (`MeetingActionItemResult`). */
export interface MeetingActionItem {
  rowNo: number
  item: string
  responsibleUserId: number
  responsibleName: string
  deadline: string
}

/** A PDF attachment of a meeting (`MeetingAttachmentResult`). */
export interface MeetingAttachment {
  id: number
  originalFileName: string
  sizeBytes: number
}

/** One meeting with its ministry's facts, action items and attachments (`MeetingResult`). */
export interface Meeting extends MeetingSummary {
  agenda: string | null
  proceedings: string | null
  remarks: string | null
  ministryName: string
  ministryEstablishedOn: string
  ministryIsActive: boolean
  actionItems: MeetingActionItem[]
  attachments: MeetingAttachment[]
}

/** A person who may be responsible for an action item (`MeetingPersonResult`): an active member of the ministry. */
export interface MeetingPersonOption {
  id: number
  name: string
}

/** The ministry of a meeting as the form needs it (`MeetingOwnerResult`). */
export interface MeetingOwnerInfo {
  name: string
  establishedOn: string
  isActive: boolean
}

/** The lists of the meeting form (`MeetingOptionsResult`): the ministry (`null` when it is not found) and the members matching the typed search. */
export interface MeetingOptions {
  ministry: MeetingOwnerInfo | null
  people: MeetingPersonOption[]
}

/** An action item in the body of a save (`MeetingActionItemDTO`). */
export interface MeetingActionItemInput {
  item: string
  responsibleUserId: number
  deadline: string
}

/** What the meeting form sends (`MeetingBaseDTO`); the ministry id (add) or the meeting id (update) is added by the service. The item list replaces the stored one. */
export interface MeetingInput {
  name: string
  venue: string | null
  attendees: number
  startsAt: string
  endsAt: string
  agenda: string | null
  proceedings: string | null
  remarks: string | null
  actionItems: MeetingActionItemInput[]
}

/** An action item row of the form: every value is text; `key` identifies the row in the grid. */
export interface MeetingActionItemRow {
  key: string
  item: string
  responsibleUserId: string
  responsibleName: string
  deadline: string
}

/** The values of the meeting form: the start and the end are a date and a time each, the attendees a number (`undefined` while empty), and the items a list of rows. */
export interface MeetingFormValues {
  name: string
  venue: string
  attendees?: number | undefined
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  agenda: string
  proceedings: string
  remarks: string
  actionItems: MeetingActionItemRow[]
}

/** The values of the action item dialog: the row without its key and the name the grid shows. */
export type MeetingActionItemDialogValues = Omit<MeetingActionItemRow, 'key' | 'responsibleName'>
