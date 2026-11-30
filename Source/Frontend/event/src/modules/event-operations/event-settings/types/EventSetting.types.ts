import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The nine module switches of an event (`Event.EventSetting`); "Event Basic Info" is always on and is not stored. */
export interface EventSettingFlags {
  checklistEnabled: boolean
  budgetEnabled: boolean
  donationEnabled: boolean
  inKindGiftsEnabled: boolean
  registrationFormEnabled: boolean
  discountsEnabled: boolean
  sponsorsEnabled: boolean
  speakersEnabled: boolean
  photoGalleryEnabled: boolean
}

/** The name of one switch. */
export type EventSettingFlagName = keyof EventSettingFlags

/** The settings of one event (`EventSetting/GetEventSetting`): the nine switches and what the page needs to know about the event. */
export interface EventSettingDetail extends EventSettingFlags {
  eventName: string
  /** True when the status of the event is the system status "Completed": the Discounts switch is then locked. */
  isCompleted: boolean
  isFundRaising: boolean
  modeOfEvent: number
}

/** The body of the save (`EventSetting/UpdateEventSetting`): the nine switches; the event id is in the query string. */
export type EventSettingInput = EventSettingFlags

/** The values of the settings form. */
export type EventSettingFormValues = EventSettingFlags

/** One switch of the form: its field name, its label and its control id. */
export interface EventSettingSwitch {
  name: EventSettingFlagName
  label: string
  id: string
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface EventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface EventPickQuery extends PageQuery {
  tab: 0 | 1
}
