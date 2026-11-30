import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { Option } from '@app/components/form'
import type { EventPick, EventPickQuery, EventSettingDetail, EventSettingFormValues, EventSettingInput, EventSettingSwitch } from '../types/EventSetting.types'
import { eventPickLabel } from '@modules/event-context'

/** The largest page the API serves (backend rule 0.28): the picker asks for pages of at most this size. */
export const EVENT_PICK_PAGE_SIZE = 25

/** The switches of the form in the order shown (Event Basic Info comes first and is not a switch of the form). */
export const EVENT_SETTING_SWITCHES: readonly EventSettingSwitch[] = [
  { name: 'checklistEnabled', label: 'Checklist', id: 'chkChecklist' },
  { name: 'budgetEnabled', label: 'Budget', id: 'chkBudget' },
  { name: 'donationEnabled', label: 'Donation', id: 'chkDonation' },
  { name: 'inKindGiftsEnabled', label: 'In-Kind Gifts', id: 'chkInKindGifts' },
  { name: 'registrationFormEnabled', label: 'Registration Form', id: 'chkRegistrationForm' },
  { name: 'discountsEnabled', label: 'Discounts', id: 'chkDiscounts' },
  { name: 'sponsorsEnabled', label: 'Sponsors', id: 'chkSponsors' },
  { name: 'speakersEnabled', label: 'Speakers', id: 'chkSpeakers' },
  { name: 'photoGalleryEnabled', label: 'Photo Gallery', id: 'chkPhotoGallery' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The query of the picker: every event, searched by the start of the typed name, the first page, by name. */
export const toEventPickQuery = (search: string, tab: 0 | 1 = 0): EventPickQuery => ({
  tab,
  pageNumber: 1,
  pageSize: EVENT_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toEventOptions = (items: readonly EventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: String(item.id), label: eventPickLabel(item) }))

/** Fills the form from the API settings: the nine switches only. A fund-raising event shows Donation on (its Donations page is always open, as in the legacy page). */
export const toFormValues = (detail: EventSettingDetail): EventSettingFormValues => ({
  checklistEnabled: detail.checklistEnabled,
  budgetEnabled: detail.budgetEnabled,
  donationEnabled: detail.donationEnabled || detail.isFundRaising,
  inKindGiftsEnabled: detail.inKindGiftsEnabled,
  registrationFormEnabled: detail.registrationFormEnabled,
  discountsEnabled: detail.discountsEnabled,
  sponsorsEnabled: detail.sponsorsEnabled,
  speakersEnabled: detail.speakersEnabled,
  photoGalleryEnabled: detail.photoGalleryEnabled,
})

/** The body of the save from the form values. */
export const toInput = (values: EventSettingFormValues): EventSettingInput => ({ ...values })
