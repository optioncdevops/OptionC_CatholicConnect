import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { PPF_STAGES, TODAY } from '@prototype'
import type {
  AcceptInput, AcceptValues, AdmissionsTab, ApplicationDetail, ApplicationFormValues, ApplicationInput, ApplicationRow, ApplicationStatus, ChecklistStatus, FormationPath, FormationStage,
} from '../types/Admissions.types'

/** The prototype's "today": decides whether an applicant is under 18. */
export const ADMISSIONS_TODAY = TODAY

export const ADMISSIONS_PATHS = { list: '/admissions', add: '/add-application', review: '/review-application' } as const

export const ADMISSIONS_TABS: readonly AdmissionsTab[] = ['All', 'New', 'Missing Items', 'Ready', 'Accepted', 'Returned']

/** Status colours shared by every module: grey new, amber waiting, blue in progress, green done, red returned. */
export const STATUS_TONE: Record<ApplicationStatus, BadgeTone> = { New: 'neutral', 'Missing Items': 'warning', Ready: 'info', Accepted: 'success', Returned: 'danger' }

export const CHECKLIST_TONE: Record<ChecklistStatus, BadgeTone> = { Received: 'success', Missing: 'warning', Waived: 'neutral' }

export const PATH_OPTIONS: FieldOption[] = (['Minor Seminary', 'College', 'Pre-Theology', 'Theology'] satisfies FormationPath[]).map((path) => ({ value: path, label: path }))

export const START_YEAR_OPTIONS: FieldOption[] = ['2026-2027', '2027-2028', '2028-2029'].map((year) => ({ value: year, label: year }))

/** The stages an accepted man can start in: Propaedeutic by default, the Minor Seminary pathway for a minor seminarian, another stage only with a reason. */
export function stageOptions(application: Pick<ApplicationDetail, 'path' | 'startingStageOther'>): FieldOption[] {
  if (application.path === 'Minor Seminary') return [{ value: 'Minor Seminary Pathway', label: 'Minor Seminary Pathway' }]
  return (application.startingStageOther ? PPF_STAGES : PPF_STAGES.slice(0, 1)).map((stage) => ({ value: stage, label: stage }))
}

export const toAcceptValues = (application: ApplicationDetail | undefined): AcceptValues => ({
  startDate: application ? `${application.startYear.slice(0, 4)}-08-16` : '', stage: application?.path === 'Minor Seminary' ? 'Minor Seminary Pathway' : 'Propaedeutic', yearLevel: '', formatorId: '',
})

export const toAcceptInput = (values: AcceptValues, formatorId: (text: string) => number | undefined): AcceptInput => ({
  startDate: values.startDate, stage: values.stage as FormationStage, yearLevel: values.yearLevel, formatorId: formatorId(values.formatorId) ?? null,
})

export const EMPTY_APPLICATION_VALUES: ApplicationFormValues = {
  firstName: '', lastName: '', dateOfBirth: '', email: '', phone: '', address: '', city: '', state: 'Ohio', parish: '', guardianName: '', guardianEmail: '', guardianPhone: '',
  sponsorId: '', sponsorContact: '', path: '', startYear: '2027-2028', education: [{ school: '', program: '', years: '' }], priorFormation: '', startingStageOther: false, startingStageReason: '',
}

export function toApplicationInput(values: ApplicationFormValues, minor: boolean, sponsorId: (text: string) => number | undefined): ApplicationInput {
  return {
    firstName: values.firstName.trim(), lastName: values.lastName.trim(), dateOfBirth: values.dateOfBirth, email: values.email.trim(), phone: values.phone.trim(), address: values.address.trim(),
    city: values.city.trim(), state: values.state.trim(), parish: values.parish.trim(), sponsorId: sponsorId(values.sponsorId) ?? 0, sponsorContact: values.sponsorContact.trim(),
    path: values.path as FormationPath, startYear: values.startYear, education: values.education.map((row) => ({ school: row.school.trim(), program: row.program.trim(), years: row.years.trim() })),
    priorFormation: values.priorFormation.trim(), startingStageOther: values.priorFormation.trim() !== '' && values.startingStageOther,
    startingStageReason: values.startingStageOther ? values.startingStageReason.trim() : '',
    guardian: minor ? { name: values.guardianName.trim(), email: values.guardianEmail.trim(), phone: values.guardianPhone.trim() } : null,
  }
}

/** The rows of a tab and the count of each tab. */
export const rowsOfTab = (rows: readonly ApplicationRow[], tab: AdmissionsTab): ApplicationRow[] => (tab === 'All' ? [...rows] : rows.filter((row) => row.status === tab))
export const countOfTab = (rows: readonly ApplicationRow[], tab: AdmissionsTab): number => rowsOfTab(rows, tab).length
