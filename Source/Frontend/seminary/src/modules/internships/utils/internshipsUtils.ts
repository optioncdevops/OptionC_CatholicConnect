import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import type {
  InternshipSite, InternshipsTab, NewSiteInput, PlacementDetail, PlacementFormValues, PlacementInput, PlacementRow, PlacementStatus, SupervisorChannel, SupervisorEvaluation,
} from '../types/Internships.types'

export const INTERNSHIPS_PATHS = { list: '/internships', details: '/placement-details' } as const

export const PLACEMENT_STEPS: readonly PlacementStatus[] = ['Proposed', 'Sponsor Approved', 'Running', 'Final Submitted', 'Reviewed']

export const INTERNSHIPS_TABS: readonly InternshipsTab[] = ['All', ...PLACEMENT_STEPS]

/** Status colours shared by every module: grey new, amber waiting, blue in progress, green done. */
export const PLACEMENT_TONE: Record<PlacementStatus, BadgeTone> = { Proposed: 'neutral', 'Sponsor Approved': 'warning', Running: 'info', 'Final Submitted': 'primary', Reviewed: 'success' }

export const EVALUATION_TONE: Record<SupervisorEvaluation['status'], BadgeTone> = { 'Not Sent': 'neutral', Sent: 'warning', Submitted: 'success', Attached: 'success' }

export const CHANNEL_OPTIONS: FieldOption[] = (['Parish Portal', 'Emailed Link', 'External Upload'] satisfies SupervisorChannel[]).map((channel) => ({ value: channel, label: channel }))

export const TERM_OPTIONS: FieldOption[] = ['Fall 2026', 'January Term 2027', 'Spring 2027', 'Summer 2027', 'Summer CPE 2027', 'Pastoral Year 2027-2028'].map((term) => ({ value: term, label: term }))

export const SITE_TYPE_OPTIONS: FieldOption[] = ['Parish', 'Hospital', 'School', 'Prison', 'Other'].map((type) => ({ value: type, label: type }))

export const siteOptions = (sites: readonly InternshipSite[]): FieldOption[] => sites.map((site) => ({ value: String(site.id), label: site.name, description: site.type }))

/** The channel a site suggests: its supervisor's Parish Portal when the site uses it, otherwise an e-mailed link. */
export const channelOfSite = (site: InternshipSite): SupervisorChannel => (site.usesParishPortal ? 'Parish Portal' : 'Emailed Link')

export const EMPTY_PLACEMENT_VALUES: PlacementFormValues = {
  seminarianId: '', siteId: '', supervisorName: '', supervisorEmail: '', supervisorPhone: '', channel: '', term: '', start: '', end: '', weeklyTarget: undefined, totalTarget: undefined, goals: '',
}

export const toPlacementFormValues = (placement: PlacementDetail | null): PlacementFormValues => (placement ? {
  seminarianId: String(placement.seminarianId), siteId: String(placement.siteId), supervisorName: placement.supervisorName, supervisorEmail: placement.supervisorEmail,
  supervisorPhone: placement.supervisorPhone, channel: placement.channel, term: placement.term, start: placement.start, end: placement.end, weeklyTarget: placement.weeklyTarget,
  totalTarget: placement.totalTarget, goals: placement.goals,
} : EMPTY_PLACEMENT_VALUES)

export const toPlacementInput = (values: PlacementFormValues, toId: (text: string) => number | undefined): PlacementInput => ({
  seminarianId: toId(values.seminarianId) ?? 0, siteId: toId(values.siteId) ?? 0, supervisorName: values.supervisorName.trim(), supervisorEmail: values.supervisorEmail.trim(),
  supervisorPhone: values.supervisorPhone.trim(), channel: values.channel as SupervisorChannel, term: values.term, start: values.start, end: values.end,
  weeklyTarget: values.weeklyTarget ?? 0, totalTarget: values.totalTarget ?? 0, goals: values.goals.trim(),
})

export const toNewSiteInput = (values: { name: string; type: string; address: string }): NewSiteInput =>
  ({ name: values.name.trim(), type: values.type as NewSiteInput['type'], address: values.address.trim() })

/** The rows of a tab and the count of each tab. */
export const rowsOfTab = (rows: readonly PlacementRow[], tab: InternshipsTab): PlacementRow[] => (tab === 'All' ? [...rows] : rows.filter((row) => row.status === tab))
export const countOfTab = (rows: readonly PlacementRow[], tab: InternshipsTab): number => rowsOfTab(rows, tab).length

/** The stepper position of a status (Reviewed is the last step). */
export const stepOf = (status: PlacementStatus): number => PLACEMENT_STEPS.indexOf(status)
