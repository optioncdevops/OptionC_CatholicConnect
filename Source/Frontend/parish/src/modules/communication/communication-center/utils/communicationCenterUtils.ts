import type { FieldOption } from '@app/components/formControls'
import { isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import type {
  CommunicationPreferences, CommunicationTab, MessageRecipientPreset, MessageRecipientRow, NewMessageFormValues, PastorPostFormValues, PastorPostInput, PrayerRequestFormValues, PrayerRequestInput, PrayerVisibility,
  QuietHoursFormValues,
} from '../types/CommunicationCenter.types'

/** The tabs of the page, in order. */
export const COMMUNICATION_TABS: readonly { key: CommunicationTab; label: string; path: string }[] = [
  { key: 'messages', label: 'Messages', path: 'messages' },
  { key: 'notifications', label: 'Notifications', path: 'notifications' },
  { key: 'alerts', label: 'SMS, Email And Notifications', path: 'sms-email-notifications' },
  { key: 'pastor', label: 'Pastor And Bulletin', path: 'pastor-bulletin' },
  { key: 'prayer', label: 'Prayer Requests', path: 'prayer-requests' },
  { key: 'newsletters', label: 'Newsletters', path: 'newsletters' },
]

/** The page's address; each tab adds its `path` (`/communication-center/prayer-requests`). */
export const COMMUNICATION_CENTER_PATH = '/communication-center'

/** The tab of an address segment; an unknown or missing segment is the Messages tab. */
export const tabFromPath = (segment: string | undefined): CommunicationTab =>
  COMMUNICATION_TABS.find((t) => t.path === segment)?.key ?? 'messages'

/** The address of a tab. */
export const tabPath = (tab: CommunicationTab): string =>
  `${COMMUNICATION_CENTER_PATH}/${COMMUNICATION_TABS.find((t) => t.key === tab)?.path ?? 'messages'}`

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

/** The empty Publish form of the Pastor And Bulletin tab. */
export const EMPTY_PASTOR_POST: PastorPostFormValues = { postType: '1', title: '', summary: '', body: '' }

/** The kinds a post can be published as. */
export const PASTOR_POST_TYPE_OPTIONS: readonly FieldOption[] = [{ value: '1', label: 'Pastor Letter' }, { value: '2', label: 'Parish Bulletin' }]

/** The body of a pastor post save. */
export const toPastorPostInput = (values: PastorPostFormValues): PastorPostInput => ({
  postType: values.postType === '2' ? 2 : 1,
  title: values.title.trim(),
  summary: values.summary.trim() === '' ? null : values.summary.trim(),
  body: values.body.trim(),
})

/** The paragraphs of a post's text (split by blank lines). */
export const postParagraphs = (body: string) => body.split(/\r?\n\s*\r?\n/).map((p) => p.trim()).filter((p) => p !== '')