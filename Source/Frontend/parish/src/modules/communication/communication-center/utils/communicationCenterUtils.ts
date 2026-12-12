import type { FieldOption } from '@app/components/formControls'
import { isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import type {
  BulletinIssue, CommunicationPreferences, CommunicationTab, MessageRecipientPreset, MessageRecipientRow, NewMessageFormValues, PastorLetter, PrayerRequestFormValues, PrayerRequestInput, PrayerVisibility,
  QuietHoursFormValues,
} from '../types/CommunicationCenter.types'

/** The tabs of the page, in order. */
export const COMMUNICATION_TABS: readonly { key: CommunicationTab; label: string }[] = [
  { key: 'messages', label: 'Messages' },
  { key: 'notifications', label: 'Notifications' },
  { key: 'alerts', label: 'SMS, Email And Notifications' },
  { key: 'pastor', label: 'Pastor And Bulletin' },
  { key: 'prayer', label: 'Prayer Requests' },
  { key: 'newsletters', label: 'Newsletters' },
]

/** The page size of the card lists of the page (newest first). */
export const COMMUNICATION_PAGE_SIZE = 50

/** The notification filter choices. */
export const NOTIFICATION_FILTERS: readonly { key: 'all' | 'unread'; label: string }[] = [{ key: 'all', label: 'All' }, { key: 'unread', label: 'Unread' }]

/** The categories of a prayer request. */
export const PRAYER_CATEGORY_OPTIONS: readonly FieldOption[] = ['Healing', 'Repose Of The Soul', 'Family', 'Thanksgiving', 'Guidance', 'Other'].map((name) => ({ value: name, label: name }))

/** Who may see a prayer request, with the number the API stores (1 to 4, Parish.PrayerRequest.Visibility). */
const VISIBILITY_NUMBER: Record<PrayerVisibility, number> = { all: 1, wall: 2, chain: 3, clergy: 4 }

/** Who may see a prayer request. */
export const PRAYER_VISIBILITY_OPTIONS: readonly FieldOption[] = [
  { value: 'all', label: 'All (Prayer Wall, Prayer Chain And Clergy)' },
  { value: 'wall', label: 'Parish Prayer Wall', description: 'Shown on the prayer wall with your name until the Valid Until date.' },
  { value: 'chain', label: 'Prayer Chain Only', description: 'Shared privately with the parish prayer chain.' },
  { value: 'clergy', label: 'Clergy Only', description: 'Seen only by the parish clergy.' },
]

/** The label of a stored visibility number. */
export const prayerVisibilityLabel = (visibility: number) => {
  const key = (Object.keys(VISIBILITY_NUMBER) as PrayerVisibility[]).find((name) => VISIBILITY_NUMBER[name] === visibility)
  return PRAYER_VISIBILITY_OPTIONS.find((option) => option.value === key)?.label ?? ''
}

/** The text of a prayer request: "For {pray for}: {intention}", or the intention alone. */
export const prayerText = (row: { prayFor: string | null; intention: string }) => (row.prayFor ? `For ${row.prayFor}: ${row.intention}` : row.intention)

/** True while a request is still valid today. */
export const isStillValid = (validUntil: string) => isoDatePart(validUntil) >= todayIsoDate()

/** The empty New Message form. */
export const EMPTY_NEW_MESSAGE: NewMessageFormValues = { to: 'office', subject: '', message: '' }

/** The To value of the parish office. */
export const OFFICE_RECIPIENT = 'office'

/** The To options of a new message: the parish office first, then the pastor, associate and assistant pastors of the parish. */
export const messageRecipientOptions = (priests: readonly MessageRecipientRow[]) => [
  { value: OFFICE_RECIPIENT, label: 'Parish Office' },
  ...priests.map((p) => ({ value: String(p.userId), label: `${p.name} (${p.roleName})` })),
]

/** The To option of a person chosen on another page (the Community Directory): that person only. */
export const presetRecipientOptions = (preset: MessageRecipientPreset) => [{ value: String(preset.userId), label: preset.name }]

/** The empty New Message form, addressed to the chosen person when there is one, else to the parish office. */
export const newMessageDefaults = (preset: MessageRecipientPreset | null): NewMessageFormValues => (preset ? { ...EMPTY_NEW_MESSAGE, to: String(preset.userId) } : EMPTY_NEW_MESSAGE)

/** The recipient sent to the API: null for the parish office, else the priest's user id. */
export const toRecipientUserId = (to: string): number | null => (to === OFFICE_RECIPIENT ? null : Number(to))

/** The empty prayer request form: shown on the prayer wall, valid for 30 days from today. */
export const emptyPrayerRequest = (): PrayerRequestFormValues => ({ prayFor: '', category: 'Healing', intention: '', visibility: 'wall', validUntil: shiftIsoDate(todayIsoDate(), 0, 30), includeAtMass: false, priestContact: false })

/** The body of a prayer request save. */
export const toPrayerRequestInput = (values: PrayerRequestFormValues): PrayerRequestInput => ({
  prayFor: values.prayFor.trim() === '' ? null : values.prayFor.trim(),
  category: values.category,
  intention: values.intention.trim(),
  visibility: VISIBILITY_NUMBER[values.visibility],
  validUntil: values.validUntil,
  includeAtMass: values.includeAtMass,
  priestContact: values.priestContact,
})

/** The quiet hours form values of the stored preferences (blank when none). */
export const toQuietHoursFormValues = (preferences: CommunicationPreferences): QuietHoursFormValues => ({ quietFrom: preferences.quietFrom ?? '', quietUntil: preferences.quietUntil ?? '' })

/** The body of a preferences save: the switches, the categories and the quiet hours (null when blank). */
export const toPreferencesInput = (preferences: CommunicationPreferences, quiet: QuietHoursFormValues): CommunicationPreferences => ({
  ...preferences,
  quietFrom: quiet.quietFrom === '' ? null : quiet.quietFrom,
  quietUntil: quiet.quietUntil === '' ? null : quiet.quietUntil,
})

/** A tab label with its unread count ("Messages (2)"). */
export const tabLabel = (label: string, count: number | undefined) => (count ? `${label} (${String(count)})` : label)

/** The pastor letters shown on the Pastor And Bulletin tab (sample content, owner decision 2026-12-09: the Parish API has no pastor letters yet). */
export const SAMPLE_PASTOR_LETTERS: readonly PastorLetter[] = [
  {
    id: 'l1', title: 'Lighting The Second Candle', summary: 'An Advent invitation to family prayer, extra confession times, and thanks for the Giving Tree.', sentOn: '2026-12-06', paragraphs: [
      'Dear friends in Christ,',
      'As we light the second candle of Advent, I invite every family to set aside a few quiet minutes each evening for prayer around the table.',
      'Our parish penance service is this Thursday at 7:00 PM, and there will be extra confession times on December 21, 22 and 23 from 6:00 to 7:30 PM.',
      'With gratitude and prayers,',
    ],
  },
  {
    id: 'l2', title: 'Christ The King And A Word Of Thanks', summary: 'Reflections at the close of the liturgical year and an update on the parish hall roof.', sentOn: '2026-11-22', paragraphs: [
      'Dear parishioners,',
      "As we close the Church's year with the Solemnity of Christ the King, I want to thank you for a year of faith, generosity and service.",
      'In Christ the King,',
    ],
  },
]

/** The bulletin issues shown on the Pastor And Bulletin tab (sample content: the Parish API has no bulletin yet). */
export const SAMPLE_BULLETINS: readonly BulletinIssue[] = [
  { id: 'b1', title: 'Second Sunday Of Advent', publishedOn: '2026-12-06', inside: ["Pastor's corner: lighting the second candle", 'Holy Day Mass times: Immaculate Conception', 'Penance service Thursday 7:00 PM', 'Christmas Mass schedule'] },
  { id: 'b2', title: 'First Sunday Of Advent', publishedOn: '2026-11-29', inside: [] },
  { id: 'b3', title: 'Christ The King', publishedOn: '2026-11-22', inside: [] },
]
