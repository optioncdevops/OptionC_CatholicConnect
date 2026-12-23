import type { PageQuery } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { formatDate, isoDatePart, localToUtcInstant } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, idToText, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AudienceGroup, AudienceGroupInput, AudienceGroupKind, AudienceGroupQuery, AudiencePlace, AudiencePlaceInput, AudiencePlaceQuery, AudienceView, FormQuestion, FormTemplateDetail, FormTemplateInput, FormTemplateRow, HiringUnit, JobApplicantCounts, JobApplicationForm, JobApplicationFormInput, JobAudience, JobAudienceInput, JobDetail, JobFact, JobFilters, JobFormRouteState,
  JobFormValues, JobInput, JobOption, JobOptions, JobSkill, JobPublishFormValues, JobPublishInput, JobQuery, JobReopenFormValues, JobReopenInput, JobUpdateInput, JobView, QuestionFormValues,
  QuestionOptionFormValues, QuestionView, SaveAsTemplateFormValues,
} from '../types/Job.types'
import {
  AUDIENCE_GROUP_SORT, AUDIENCE_KIND, AUDIENCE_KIND_OPTIONS, AUDIENCE_LIMITS, AUDIENCE_SCOPE, JOB_APPLY_METHOD, JOB_APPLY_METHOD_OPTIONS, JOB_FIELD_MODE_OPTIONS, JOB_PUBLISH_WHEN, JOB_SALARY_PER_OPTIONS, JOB_STATE, JOB_STATE_OPTIONS, QUESTION_KIND, QUESTION_KIND_OPTIONS,
  YES_NO_OPTION_TEXTS, hasQuestionOptions, isChoiceKind,
} from '../validators/Job.validator'

/** The routes of the jobs module: My Jobs, Add Job, Edit Job and Job Details (the id in `location.state`, rule F-22), and Applicants of the applicants module (JP5, opened by route only with the job id in state). */
export const JOB_PATHS = Object.freeze({ list: '/my-jobs', add: '/add-job', edit: '/edit-job', details: '/job-details', applicants: '/applicants' } as const)

/** The statuses of an active application (Applied, Shortlisted, Selected, Not Selected; JP4 `ApplicationStatus`): the number on View Applicants. */
const ACTIVE_APPLICATION_STATUSES: readonly number[] = Object.freeze([1, 2, 3, 4])

/** The count of a job's active applications (Withdrawn left out), '' while it is unknown. */
export const activeApplicantCountText = (counts: JobApplicantCounts | undefined): string =>
  counts ? intToText(counts.counts.filter((item) => ACTIVE_APPLICATION_STATUSES.includes(item.status)).reduce((sum, item) => sum + item.count, 0)) : ''

/** The hiring kind of a diocese: only a diocese job has a Curia office. */
const DIOCESE_KIND = 1

/** The id the edit and details screens received in `location.state` (`{ id }`), or `undefined`. */
export const jobIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The form's route state (`{ id, step, publish }`): the id as `jobIdFromState`, the step 0 when missing or out of range, publish false when missing. */
export const jobFormRouteState = (state: unknown): JobFormRouteState => {
  const id = jobIdFromState(state)
  if (typeof state !== 'object' || state === null) return { id, step: 0, publish: false }
  const step = 'step' in state && typeof state.step === 'number' && Number.isInteger(state.step) && state.step >= 0 && state.step < JOB_STEPS.length ? state.step : 0
  const publish = 'publish' in state && state.publish === true
  return { id, step, publish }
}

/** The name a job-description file is saved as when the job has no title for it. */
const DEFAULT_DESCRIPTION_FILE_NAME = 'job-description.pdf'

/** The name to save the job-description file as: the poster's file name, else `job-description.pdf`. */
export const jobDescriptionFileName = (job: Pick<JobDetail, 'descriptionFileTitle'>): string => job.descriptionFileTitle ?? DEFAULT_DESCRIPTION_FILE_NAME

//#region List
/** The filters of a new list: every state. */
export const INITIAL_JOB_FILTERS: JobFilters = Object.freeze({ state: '' })

/** The sort column the API whitelists for each sortable column of the table (`JobLimits.SortColumns`). */
const SORT_COLUMNS: Readonly<Record<string, string>> = Object.freeze({ title: 'Title', closingDate: 'ClosingDate', state: 'State', createdAt: 'CreatedAt' })

/** The query of the table: the table state and the State filter. */
export const toJobQuery = (filters: JobFilters, state: TableState): JobQuery => {
  const sort = state.sorting[0]
  return {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: emptyToUndefined(state.search),
    sortBy: sort ? SORT_COLUMNS[sort.id] : undefined,
    sortDescending: sort?.desc,
    state: toPositiveInt(filters.state),
    utcOffsetMinutes: -new Date().getTimezoneOffset(),
  }
}

/** The word of a state (`Draft`, `Scheduled`, `Open`, `Closed`), or `-`. */
export const jobStateName = (state: number): string => JOB_STATE_OPTIONS.find((option) => option.value === idToText(state))?.label ?? '-'

/** The badge tone of a state. */
export const jobStateTone = (state: number): 'neutral' | 'info' | 'success' | 'warning' => {
  if (state === JOB_STATE.open) return 'success'
  if (state === JOB_STATE.scheduled) return 'info'
  if (state === JOB_STATE.closed) return 'warning'
  return 'neutral'
}

/** What a poster may do with a job in its state (the API checks the state again). */
export const jobActions = (state: number) => ({
  edit: state === JOB_STATE.draft || state === JOB_STATE.scheduled || state === JOB_STATE.open,
  publish: state === JOB_STATE.draft,
  close: state === JOB_STATE.scheduled || state === JOB_STATE.open,
  reopen: state === JOB_STATE.closed,
  remove: state === JOB_STATE.draft,
})
//#endregion

//#region Options
/** The options of a lookup select. */
export const lookupOptions = (items: readonly JobOption[]): FieldOption[] => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The mark of a skill the job has that is no longer on the fixed list (shown on its chip; it can be removed, not chosen again). */
export const INACTIVE_SKILL_MARK = 'No Longer Listed'

/** A skill of the job that is no longer on the list (`isActive` false), or one the list no longer sends. */
const isUnlistedSkill = (skill: JobSkill, listed: readonly JobOption[]): boolean => !skill.isActive || !listed.some((item) => item.id === skill.id)

/**
 * The options of the Skills multi-select: the fixed list (`GetJobOptions`), then the job's skills that are no longer listed, marked and disabled, so they
 * show as chosen and can be removed but not chosen again.
 */
export const skillOptions = (listed: readonly JobOption[], jobSkills: readonly JobSkill[] = []): FieldOption[] => [
  ...lookupOptions(listed),
  ...jobSkills.filter((skill) => isUnlistedSkill(skill, listed)).map((skill) => ({ value: idToText(skill.id), label: `${skill.name} (${INACTIVE_SKILL_MARK})`, disabled: true })),
]

/** The chosen skills with their names, in the chosen order: a name from the list, else from the job's own skills; an id found in neither is left out. */
const chosenSkills = (skillIds: readonly string[], listed: readonly JobOption[], jobSkills: readonly JobSkill[]): JobOption[] =>
  skillIds.flatMap((value) => {
    const skill = listed.find((item) => idToText(item.id) === value) ?? jobSkills.find((item) => idToText(item.id) === value)
    return skill ? [{ id: skill.id, name: skill.name }] : []
  })

/** The skill ids of the form as numbers, each once (a value that is not a positive whole number is left out). */
const toSkillIds = (values: readonly string[]): number[] =>
  [...new Set(values.flatMap((value) => {
    const id = toPositiveInt(value)
    return id === undefined ? [] : [id]
  }))]

/** The value of a hiring unit in the Hiring For select (`{kind}-{id}`). */
const hiringUnitValue = (kind: number, id: number): string => `${idToText(kind)}-${idToText(id)}`

/** The options of the Hiring For select. */
export const hiringUnitOptions = (units: readonly HiringUnit[]): FieldOption[] => units.map((unit) => ({ value: hiringUnitValue(unit.hiringKind, unit.hiringId), label: unit.hiringName }))

/** The unit a Hiring For value names, or `undefined`. */
export const findHiringUnit = (units: readonly HiringUnit[], value: string): HiringUnit | undefined =>
  units.find((unit) => hiringUnitValue(unit.hiringKind, unit.hiringId) === value)

/** True when the chosen unit is a diocese (the Curia Office field applies). */
export const isDioceseHiring = (units: readonly HiringUnit[], value: string): boolean => findHiringUnit(units, value)?.hiringKind === DIOCESE_KIND
//#endregion

//#region Form
/** A new job: the poster's own unit (the first of the list) with its location, openings left empty, apply in Job Portal, résumé required, cover letter optional, USD. */
export const emptyJob = (options: JobOptions | null | undefined): JobFormValues => {
  const unit = options?.hiringUnits[0]
  return {
    hiringUnit: unit ? hiringUnitValue(unit.hiringKind, unit.hiringId) : '',
    curiaOffice: '', title: '', categoryId: '', employmentTypeId: '', openings: '',
    aboutRole: '', responsibilities: '', requiredQualifications: '', preferredQualifications: '', benefits: '',
    experienceLevelId: '', educationLevelId: '', skillIds: [], languages: [], requirements: [],
    workplaceTypeId: '', location: unit?.defaultLocation ?? '', salaryFrom: '', salaryTo: '', currencyCode: 'USD', salaryPer: '', showSalary: true,
    startDate: '', closingDate: '', contactName: '', contactEmail: '', contactPhone: '',
    applyMethod: JOB_APPLY_METHOD.jobPortal, applyUrl: '', resumeMode: '2', coverLetterMode: '2', questions: [],
    audienceScope: AUDIENCE_SCOPE.places, audiencePlaces: [], openToMovers: false, audienceLimitGroups: false, audienceGroups: [],
  }
}

/** The text of an amount in a form field (`30000.5`), `''` when there is none. */
const amountText = (value: number | null): string => (value === null ? '' : String(value))

/** Fills the edit form from the API answers: the job, its application form and its audience. */
export const toJobFormValues = (job: JobDetail, form: JobApplicationForm | undefined, audience: JobAudience | undefined): JobFormValues => ({
  hiringUnit: hiringUnitValue(job.hiringKind, job.hiringId),
  curiaOffice: job.curiaOffice ?? '',
  title: job.title,
  categoryId: idToText(job.categoryId),
  employmentTypeId: idToText(job.employmentTypeId),
  openings: idToText(job.openings),
  aboutRole: job.aboutRole,
  responsibilities: job.responsibilities ?? '',
  requiredQualifications: job.requiredQualifications ?? '',
  preferredQualifications: job.preferredQualifications ?? '',
  benefits: job.benefits ?? '',
  experienceLevelId: idToText(job.experienceLevelId),
  educationLevelId: idToText(job.educationLevelId),
  skillIds: job.skills.map((skill) => idToText(skill.id)),
  languages: job.languages,
  requirements: job.requirements,
  workplaceTypeId: idToText(job.workplaceTypeId),
  location: job.location,
  salaryFrom: amountText(job.salaryFrom),
  salaryTo: amountText(job.salaryTo),
  currencyCode: job.currencyCode,
  salaryPer: idToText(job.salaryPer),
  showSalary: job.showSalary,
  startDate: isoDatePart(job.startDate),
  closingDate: isoDatePart(job.closingDate),
  contactName: job.contactName ?? '',
  contactEmail: job.contactEmail ?? '',
  contactPhone: formatPhoneDisplay(job.contactPhone),
  applyMethod: idToText(job.applyMethod),
  applyUrl: job.applyUrl ?? '',
  resumeMode: idToText(job.resumeMode),
  coverLetterMode: idToText(job.coverLetterMode),
  questions: toQuestionFormValues(form?.questions ?? [], true),
  ...toAudienceFormValues(audience),
})

/** The trimmed, non-blank items of a list. */
const cleanList = (items: readonly string[]): string[] => items.map((item) => item.trim()).filter((item) => item !== '')

/** An optional rich-text part: `null` when it holds no text. */
const optionalText = (value: string): string | null => emptyToUndefined(value) ?? null

/** The JSON body of an add. The Curia office goes only with a diocese unit and the link only with an external apply (the API drops them otherwise too). */
export const toJobInput = (v: JobFormValues, units: readonly HiringUnit[]): JobInput => {
  const unit = findHiringUnit(units, v.hiringUnit)
  const external = v.applyMethod === JOB_APPLY_METHOD.externalLink
  return {
    hiringKind: unit?.hiringKind ?? 0,
    hiringId: unit?.hiringId ?? 0,
    curiaOffice: unit?.hiringKind === DIOCESE_KIND ? optionalText(v.curiaOffice) : null,
    title: v.title.trim(),
    categoryId: toPositiveInt(v.categoryId) ?? 0,
    employmentTypeId: toPositiveInt(v.employmentTypeId) ?? 0,
    openings: toPositiveInt(v.openings) ?? 0,
    aboutRole: v.aboutRole,
    responsibilities: optionalText(v.responsibilities),
    requiredQualifications: optionalText(v.requiredQualifications),
    preferredQualifications: optionalText(v.preferredQualifications),
    benefits: optionalText(v.benefits),
    experienceLevelId: toPositiveInt(v.experienceLevelId) ?? null,
    educationLevelId: toPositiveInt(v.educationLevelId) ?? null,
    workplaceTypeId: toPositiveInt(v.workplaceTypeId) ?? 0,
    location: v.location.trim(),
    salaryFrom: toNumberOrUndefined(v.salaryFrom) ?? null,
    salaryTo: toNumberOrUndefined(v.salaryTo) ?? null,
    currencyCode: optionalText(v.currencyCode),
    salaryPer: toPositiveInt(v.salaryPer) ?? null,
    showSalary: v.showSalary,
    startDate: emptyToUndefined(v.startDate) ?? null,
    closingDate: v.closingDate,
    contactName: optionalText(v.contactName),
    contactEmail: optionalText(v.contactEmail),
    contactPhone: optionalText(v.contactPhone),
    applyMethod: toPositiveInt(v.applyMethod) ?? 0,
    applyUrl: external ? optionalText(v.applyUrl) : null,
    resumeMode: toPositiveInt(v.resumeMode) ?? 0,
    coverLetterMode: toPositiveInt(v.coverLetterMode) ?? 0,
    skillIds: toSkillIds(v.skillIds),
    languages: cleanList(v.languages),
    requirements: cleanList(v.requirements),
  }
}

/** The JSON body of an update. */
export const toJobUpdateInput = (id: number, v: JobFormValues, units: readonly HiringUnit[]): JobUpdateInput => ({ ...toJobInput(v, units), id })

/** The Publish dialog's start: publish now. */
export const INITIAL_JOB_PUBLISH: JobPublishFormValues = Object.freeze({ when: JOB_PUBLISH_WHEN.now, publishAt: '' })

/** The body of a publish: `publishAt` as a UTC instant for a scheduled publish, `null` for now. */
export const toJobPublishInput = (id: number, v: JobPublishFormValues): JobPublishInput => ({
  id,
  publishAt: v.when === JOB_PUBLISH_WHEN.later ? localToUtcInstant(v.publishAt) ?? null : null,
})

/** The body of a reopen. */
export const toJobReopenInput = (id: number, v: JobReopenFormValues): JobReopenInput => ({ id, closingDate: v.closingDate })
//#endregion

//#region Application form
/** A new question of the builder: Short Text, optional, no options. */
export const emptyQuestion = (): QuestionFormValues => ({ questionId: null, kind: QUESTION_KIND.shortText, text: '', helpText: '', isRequired: false, options: [] })

/** A new option of a choice question. */
export const emptyQuestionOption = (): QuestionOptionFormValues => ({ optionId: null, text: '', isScreenOut: false })

/** The options a question gets when its kind changes: Yes and No for Yes / No, the typed options (or two empty ones) for a choice, none for the other kinds. */
export const optionsForKind = (kind: string, previousKind: string, current: readonly QuestionOptionFormValues[]): QuestionOptionFormValues[] => {
  if (kind === QUESTION_KIND.yesNo) return YES_NO_OPTION_TEXTS.map((text) => ({ optionId: null, text, isScreenOut: false }))
  if (isChoiceKind(kind)) return isChoiceKind(previousKind) ? [...current] : [emptyQuestionOption(), emptyQuestionOption()]
  return []
}

/** The builder's questions from the API's; `keepIds` false drops the ids (a template loaded into a job). */
export const toQuestionFormValues = (questions: readonly FormQuestion[], keepIds: boolean): QuestionFormValues[] =>
  questions.map((q) => ({
    questionId: keepIds ? q.id ?? null : null,
    kind: idToText(q.kind),
    text: q.text,
    helpText: q.helpText ?? '',
    isRequired: q.isRequired,
    options: q.options.map((option) => ({ optionId: keepIds ? option.id ?? null : null, text: option.text, isScreenOut: option.isScreenOut })),
  }))

/** The API's questions from the builder's: trimmed texts, help text `null` when blank, options only for the kinds that have them (Yes / No as Yes and No). */
export const toFormQuestions = (questions: readonly QuestionFormValues[], keepIds: boolean): FormQuestion[] =>
  questions.map((q) => ({
    id: keepIds ? q.questionId : null,
    kind: toPositiveInt(q.kind) ?? 0,
    text: q.text.trim(),
    helpText: optionalText(q.helpText.trim()),
    isRequired: q.isRequired,
    options: hasQuestionOptions(q.kind)
      ? q.options.map((option, i) => ({
        id: keepIds ? option.optionId : null,
        text: q.kind === QUESTION_KIND.yesNo ? YES_NO_OPTION_TEXTS[i] ?? option.text : option.text.trim(),
        isScreenOut: option.isScreenOut,
      }))
      : [],
  }))

/** True when the builder's questions are the saved ones (nothing to send). */
export const sameQuestions = (current: readonly QuestionFormValues[], saved: readonly FormQuestion[]): boolean =>
  JSON.stringify(toFormQuestions(current, true)) === JSON.stringify(toFormQuestions(toQuestionFormValues(saved, true), true))

/** The JSON body of `Job/SaveJobForm`. */
export const toJobApplicationFormInput = (jobId: number, questions: readonly QuestionFormValues[]): JobApplicationFormInput => ({ jobId, questions: toFormQuestions(questions, true) })

/** The Save As Template dialog's start. */
export const INITIAL_SAVE_AS_TEMPLATE: SaveAsTemplateFormValues = Object.freeze({ name: '' })

/** The JSON body of Save As Template: the name, the two modes of the job form and its questions without ids. */
export const toFormTemplateInput = (v: SaveAsTemplateFormValues, job: Pick<JobFormValues, 'resumeMode' | 'coverLetterMode' | 'questions'>): FormTemplateInput => ({
  name: v.name.trim(),
  resumeMode: toPositiveInt(job.resumeMode) ?? 0,
  coverLetterMode: toPositiveInt(job.coverLetterMode) ?? 0,
  questions: toFormQuestions(job.questions, false),
})

/** What a loaded template puts into the job form: its two modes and its questions without ids. */
export const fromFormTemplate = (template: FormTemplateDetail): Pick<JobFormValues, 'resumeMode' | 'coverLetterMode' | 'questions'> => ({
  resumeMode: idToText(template.resumeMode),
  coverLetterMode: idToText(template.coverLetterMode),
  questions: toQuestionFormValues(template.questions, false),
})

/** The number of templates the Load Template picker shows for a search. */
const TEMPLATE_PICKER_SIZE = 20

/** The query of the Load Template picker: the first templates by name that start with the search. */
export const toTemplatePickerQuery = (search: string): PageQuery => ({ pageNumber: 1, pageSize: TEMPLATE_PICKER_SIZE, search: emptyToUndefined(search), sortBy: 'Name', sortDescending: false })

/** The options of the Load Template picker. */
export const templatePickerOptions = (rows: readonly FormTemplateRow[]): FieldOption[] => rows.map((row) => ({ value: idToText(row.id), label: row.name }))

/** The message of a field-array error: its own, or the one react-hook-form keeps under `root` when the array also holds field errors. */
export const arrayErrorMessage = (error: unknown): string | undefined => {
  if (typeof error !== 'object' || error === null) return undefined
  if ('message' in error && typeof error.message === 'string' && error.message !== '') return error.message
  if (!('root' in error) || typeof error.root !== 'object' || error.root === null || !('message' in error.root)) return undefined
  return typeof error.root.message === 'string' ? error.root.message : undefined
}

/** The questions as the read view shows them, numbered from 1. */
export const toQuestionViews = (questions: readonly FormQuestion[]): QuestionView[] =>
  questions.map((q, i) => ({
    key: `${String(i + 1)}-${q.text}`,
    number: String(i + 1),
    kindName: optionLabel(QUESTION_KIND_OPTIONS, idToText(q.kind)),
    text: q.text,
    helpText: q.helpText ?? '',
    isRequired: q.isRequired,
    options: q.options.map((option, j) => ({ key: `${String(j + 1)}-${option.text}`, text: option.text, isScreenOut: option.isScreenOut })),
  }))
//#endregion

//#region Audience
/** The word of a place kind as the pages show it (`Diocese`, `Parish`, `School`; `Everyone` for kind 0). */
export const audienceKindName = (kind: number): string =>
  kind === AUDIENCE_KIND.everyone ? 'Everyone' : AUDIENCE_KIND_OPTIONS.find((option) => option.value === idToText(kind))?.label ?? ''

/** The key of a place from its kind and id (`Parish12`, `School5`): the row id of the chosen list and the value of the pickers (rule F-20). */
export const audiencePlaceKey = (place: Pick<AudiencePlace, 'placeKind' | 'placeId'>): string => `${audienceKindName(place.placeKind)}${intToText(place.placeId)}`

/** The text of a place in a picker: its name and, when it has one, its parish or diocese (`St. Mary School (St. Mary, Diocese Of X)`). */
export const audiencePlaceLabel = (place: AudiencePlace): string => (place.parentName ? `${place.name} (${place.parentName})` : place.name)

/** The placeholder of the place select for each kind. */
const AUDIENCE_PLACE_PLACEHOLDERS: Readonly<Record<number, string>> = Object.freeze({
  [AUDIENCE_KIND.diocese]: 'Select diocese', [AUDIENCE_KIND.parish]: 'Select parish', [AUDIENCE_KIND.school]: 'Select school',
})

/** The placeholder of the place select for a kind (`Select parish`). */
export const audiencePlacePlaceholder = (kind: number): string => AUDIENCE_PLACE_PLACEHOLDERS[kind] ?? ''

/** The audience fields of the job form. */
type AudienceFormValues = Pick<JobFormValues, 'audienceScope' | 'audiencePlaces' | 'openToMovers' | 'audienceLimitGroups' | 'audienceGroups'>

/**
 * The audience fields of the form from the API's answer: Everyone when it holds the Everyone row, else the places (none before the first save); Limit To Groups
 * on when the job has groups (JP8).
 */
export const toAudienceFormValues = (audience: JobAudience | undefined): AudienceFormValues => {
  const places = audience?.places ?? []
  const groups = audience?.groups ?? []
  const everyone = places.some((place) => place.placeKind === AUDIENCE_KIND.everyone)
  return {
    audienceScope: everyone ? AUDIENCE_SCOPE.everyone : AUDIENCE_SCOPE.places,
    audiencePlaces: everyone ? [] : places.map((place) => ({ ...place })),
    openToMovers: audience?.openToMovers ?? false,
    audienceLimitGroups: groups.length > 0,
    audienceGroups: groups.map((group) => ({ ...group })),
  }
}

/** The places the API takes: the Everyone row alone, or the chosen places in a fixed order (kind, then id). */
const toAudiencePlaceInputs = (scope: string, places: readonly AudiencePlace[]): AudiencePlaceInput[] =>
  scope === AUDIENCE_SCOPE.everyone
    ? [{ placeKind: AUDIENCE_KIND.everyone, placeId: 0 }]
    : places.map((place) => ({ placeKind: place.placeKind, placeId: place.placeId })).sort((a, b) => a.placeKind - b.placeKind || a.placeId - b.placeId)

/** The groups the API takes: none while Limit To Groups is off (the picks stay on screen), else the chosen groups in a fixed order (kind, then id). */
const toAudienceGroupInputs = (limit: boolean, groups: readonly AudienceGroup[]): AudienceGroupInput[] =>
  limit ? groups.map((group) => ({ groupKind: group.groupKind, groupId: group.groupId })).sort((a, b) => a.groupKind - b.groupKind || a.groupId - b.groupId) : []

/**
 * The JSON body of `Job/SaveJobAudience`; `groups` is always sent (an empty array when the job is not limited to groups: a missing list is refused by the API), and
 * `version` is the one of the audience loaded, so the API refuses the save when the job changed since (409).
 */
export const toJobAudienceInput = (loaded: JobAudience, v: AudienceFormValues): JobAudienceInput => ({
  jobId: loaded.jobId, openToMovers: v.openToMovers, places: toAudiencePlaceInputs(v.audienceScope, v.audiencePlaces),
  groups: toAudienceGroupInputs(v.audienceLimitGroups, v.audienceGroups), version: loaded.version,
})

/** True when the form's audience is the saved one (nothing to send). */
export const sameAudience = (v: AudienceFormValues, saved: JobAudience): boolean => {
  const before = toAudienceFormValues(saved)
  return v.openToMovers === before.openToMovers
    && JSON.stringify(toAudiencePlaceInputs(v.audienceScope, v.audiencePlaces)) === JSON.stringify(toAudiencePlaceInputs(before.audienceScope, before.audiencePlaces))
    && JSON.stringify(toAudienceGroupInputs(v.audienceLimitGroups, v.audienceGroups)) === JSON.stringify(toAudienceGroupInputs(before.audienceLimitGroups, before.audienceGroups))
}

/** The query of a place picker: the first places of a kind by name that start with the search, within a diocese when one is given (parishes and schools only). */
export const toAudiencePlaceQuery = (placeKind: number, search: string, dioceseId?: number): AudiencePlaceQuery => ({
  placeKind, search: emptyToUndefined(search), dioceseId: placeKind === AUDIENCE_KIND.diocese ? undefined : dioceseId, pageNumber: 1, pageSize: AUDIENCE_LIMITS.pickerSize,
})

/** The options of a place picker; a place already chosen is shown disabled. */
export const audiencePlaceOptions = (rows: readonly AudiencePlace[], chosen: readonly AudiencePlace[]): FieldOption[] => {
  const taken = new Set(chosen.map(audiencePlaceKey))
  return rows.map((row) => ({ value: audiencePlaceKey(row), label: audiencePlaceLabel(row), disabled: taken.has(audiencePlaceKey(row)) }))
}

/** The places a Parish Poster can tick: the own places (school, parish, diocese) and any chosen place not among them, so it can be unticked. */
export const ownPlaceChoices = (own: readonly AudiencePlace[], chosen: readonly AudiencePlace[]): AudiencePlace[] => {
  const keys = new Set(own.map(audiencePlaceKey))
  return [...own, ...chosen.filter((place) => !keys.has(audiencePlaceKey(place)))]
}

/** The ticks of those places, labelled with their kind (`Parish: St. Mary (...)`); the value is the place key. */
export const ownPlaceOptions = (places: readonly AudiencePlace[]): FieldOption[] =>
  places.map((place) => ({ value: audiencePlaceKey(place), label: `${audienceKindName(place.placeKind)}: ${audiencePlaceLabel(place)}` }))

/** An audience as the read view shows it (Job Details from the API's answer, the Preview step from the form). */
export const toAudienceView = (v: AudienceFormValues): AudienceView => ({
  everyone: v.audienceScope === AUDIENCE_SCOPE.everyone,
  openToMovers: v.openToMovers,
  places: v.audienceScope === AUDIENCE_SCOPE.everyone
    ? []
    : v.audiencePlaces.map((place) => ({ key: audiencePlaceKey(place), kindName: audienceKindName(place.placeKind), name: place.name, parentName: place.parentName ?? '' })),
  groups: v.audienceLimitGroups ? v.audienceGroups.map(audienceGroupLabel).join(', ') : '',
})

/** The key of a group from its kind and id (`Kind1Group0`, `Kind4Group12`): the row id of the chosen list and the value of the pickers and ticks (rule F-20). */
export const audienceGroupKey = (group: Pick<AudienceGroup, 'groupKind' | 'groupId'>): string => `Kind${intToText(group.groupKind)}Group${intToText(group.groupId)}`

/** The text of a group: its name and, when it has one, its kind and diocese or its abbreviation (`Diocesan Council (Council, Diocese Of X)`). */
export const audienceGroupLabel = (group: Pick<AudienceGroup, 'name' | 'parentName'>): string => (group.parentName ? `${group.name} (${group.parentName})` : group.name)

/** The group a role kind stands for (`groupId` 0, the kind's name, no parent), as the API sends it in `groups`. */
const roleKindGroup = (kind: AudienceGroupKind): AudienceGroup => ({ groupKind: kind.groupKind, groupId: 0, name: kind.name, parentName: null })

/** True when the kind is an active kind whose groups are picked from a list (its chosen groups are listed by its picker). */
const isPickedKind = (kinds: readonly AudienceGroupKind[], groupKind: number): boolean => kinds.some((kind) => kind.groupKind === groupKind && kind.hasChoices)

/**
 * The groups the Who section ticks: every active role kind (`hasChoices` false) and every chosen group that no active kind offers (a role kind made inactive, or a
 * ministry body or congregation of a kind made inactive), so it stays ticked and can be removed (as JP2's own places).
 */
export const groupTickChoices = (kinds: readonly AudienceGroupKind[], chosen: readonly AudienceGroup[]): AudienceGroup[] => {
  const roles = kinds.filter((kind) => !kind.hasChoices).map(roleKindGroup)
  const offered = new Set([...roles.map(audienceGroupKey), ...chosen.filter((group) => isPickedKind(kinds, group.groupKind)).map(audienceGroupKey)])
  return [...roles, ...chosen.filter((group) => !offered.has(audienceGroupKey(group)))]
}

/** The ticks of those groups; the value is the group key. */
export const groupTickOptions = (groups: readonly AudienceGroup[]): FieldOption[] => groups.map((group) => ({ value: audienceGroupKey(group), label: audienceGroupLabel(group) }))

/** The chosen groups after the ticks changed: the ticked ones among the tick choices, and every group the pickers hold (in the form's order). */
export const withGroupTicks = (chosen: readonly AudienceGroup[], choices: readonly AudienceGroup[], keys: readonly string[]): AudienceGroup[] => {
  const tickKeys = new Set(choices.map(audienceGroupKey))
  const kept = chosen.filter((group) => !tickKeys.has(audienceGroupKey(group)))
  return [...kept, ...choices.filter((group) => keys.includes(audienceGroupKey(group)))]
}

/** The query of a group picker: the first groups of a kind by name that start with the search, within a diocese when one is given. */
export const toAudienceGroupQuery = (groupKind: number, search: string, dioceseId?: number): AudienceGroupQuery => ({
  groupKind, search: emptyToUndefined(search), dioceseId, pageNumber: 1, pageSize: AUDIENCE_LIMITS.pickerSize, sortBy: AUDIENCE_GROUP_SORT,
})

/** The options of a group picker; a group already chosen is shown disabled. */
export const audienceGroupOptions = (rows: readonly AudienceGroup[], chosen: readonly AudienceGroup[]): FieldOption[] => {
  const taken = new Set(chosen.map(audienceGroupKey))
  return rows.map((row) => ({ value: audienceGroupKey(row), label: audienceGroupLabel(row), disabled: taken.has(audienceGroupKey(row)) }))
}

/** The Who section is shown when the API offers a group kind, or when the job still holds groups (so they can be removed when every kind is inactive). */
export const showsGroups = (audience: JobAudience): boolean => audience.groupKinds.length > 0 || audience.groups.length > 0

/** The HTTP status of a refusal the poster can fix in the job (422; for a publish, among others, no audience or places that can no longer be chosen). */
const UNPROCESSABLE_STATUS = 422

/** True when a call was refused with 422 (the Publish dialog then offers the Who Can See It step: a missing audience, or places or groups (-11, JP8) that can no longer be chosen). */
export const isUnprocessable = (error: unknown): boolean => error instanceof ApiError && error.status === UNPROCESSABLE_STATUS
//#endregion

//#region Steps
/** One step of the Add / Edit Job form: its title and the fields it holds (the Next button checks them; a refused save opens the step of the first error). */
export interface JobStep {
  key: string
  label: string
  fields: readonly (keyof JobFormValues)[]
}

/** The steps of the job form, in order. */
export const JOB_STEPS: readonly JobStep[] = Object.freeze([
  { key: 'basics', label: 'Basics', fields: ['hiringUnit', 'curiaOffice', 'title', 'categoryId', 'employmentTypeId', 'openings'] },
  { key: 'description', label: 'Description', fields: ['aboutRole', 'responsibilities', 'requiredQualifications', 'preferredQualifications', 'benefits'] },
  { key: 'requirements', label: 'Requirements', fields: ['experienceLevelId', 'educationLevelId', 'skillIds', 'languages', 'requirements'] },
  { key: 'place-pay', label: 'Place And Pay', fields: ['workplaceTypeId', 'location', 'salaryFrom', 'salaryTo', 'currencyCode', 'salaryPer', 'showSalary'] },
  { key: 'dates-contact', label: 'Dates And Contact', fields: ['startDate', 'closingDate', 'contactName', 'contactEmail', 'contactPhone'] },
  { key: 'apply', label: 'How To Apply', fields: ['applyMethod', 'applyUrl', 'resumeMode', 'coverLetterMode', 'questions'] },
  { key: 'audience', label: 'Who Can See It', fields: ['audienceScope', 'audiencePlaces', 'openToMovers', 'audienceLimitGroups', 'audienceGroups'] },
  { key: 'files', label: 'Files', fields: [] },
  { key: 'preview', label: 'Preview', fields: [] },
])

/** The index of a step by its key (`audience`), for a link that opens the form on that step; 0 when the key is unknown. */
export const jobStepIndex = (key: string): number => Math.max(JOB_STEPS.findIndex((step) => step.key === key), 0)

/** The labels of the steps, for the `Stepper`. */
export const JOB_STEP_LABELS: readonly string[] = JOB_STEPS.map((step) => step.label)

/** The steps the step bar ticks: a step before the current one none of whose fields is invalid (a skipped step with an empty required field stays unticked). */
export const completedJobSteps = (current: number, invalid: readonly string[]): boolean[] =>
  JOB_STEPS.map((step, index) => index < current && !step.fields.some((field) => invalid.includes(field)))

/** The index of the first step that holds one of the invalid fields, or `undefined`. */
export const firstStepWithError = (invalid: readonly string[]): number | undefined => {
  const index = JOB_STEPS.findIndex((step) => step.fields.some((field) => invalid.includes(field)))
  return index < 0 ? undefined : index
}
//#endregion

//#region View
/** The name of an option by its value, or `''`. */
const optionLabel = (options: readonly FieldOption[], value: string): string => options.find((option) => option.value === value)?.label ?? ''

/** The name of a lookup by its id text, or `''`. */
const lookupName = (items: readonly JobOption[] | undefined, value: string): string => items?.find((item) => idToText(item.id) === value)?.name ?? ''

/** The salary as one line (`USD 30,000.00 - 40,000.00 Per Year`), or `''` when no amount is given. */
const salaryText = (from: number | undefined, to: number | undefined, currency: string, per: string): string => {
  const amounts = [from, to].filter((value): value is number => value !== undefined).map((value) => formatAmount(value))
  if (amounts.length === 0) return ''
  const period = optionLabel(JOB_SALARY_PER_OPTIONS, per)
  return [currency.trim(), amounts.join(' - '), period ? `Per ${period}` : ''].filter((part) => part !== '').join(' ')
}

/** The date of a `yyyy-MM-dd` (or API date-time) text as `18 Nov 2026`, `''` when there is none. */
const dateText = (value: string | null): string => {
  const part = isoDatePart(value)
  return part === '' ? '' : formatDate(part)
}

/** A saved job as the read view shows it. */
export const toJobViewFromDetail = (job: JobDetail): JobView => ({
  title: job.title,
  hiringName: job.hiringName,
  curiaOffice: job.curiaOffice ?? '',
  categoryName: job.categoryName,
  employmentTypeName: job.employmentTypeName,
  openings: idToText(job.openings),
  workplaceTypeName: job.workplaceTypeName,
  location: job.location,
  salary: salaryText(job.salaryFrom ?? undefined, job.salaryTo ?? undefined, job.currencyCode, idToText(job.salaryPer)),
  showSalary: job.showSalary,
  experienceLevelName: job.experienceLevelName ?? '',
  educationLevelName: job.educationLevelName ?? '',
  startDate: dateText(job.startDate),
  closingDate: dateText(job.closingDate),
  aboutRole: job.aboutRole,
  responsibilities: job.responsibilities ?? '',
  requiredQualifications: job.requiredQualifications ?? '',
  preferredQualifications: job.preferredQualifications ?? '',
  benefits: job.benefits ?? '',
  skills: job.skills.map((skill) => ({ id: skill.id, name: skill.name })),
  languages: job.languages,
  requirements: job.requirements,
  contactName: job.contactName ?? '',
  contactEmail: job.contactEmail ?? '',
  contactPhone: formatPhoneDisplay(job.contactPhone),
  howToApply: optionLabel(JOB_APPLY_METHOD_OPTIONS, idToText(job.applyMethod)),
  applyUrl: job.applyUrl ?? '',
  resumeMode: optionLabel(JOB_FIELD_MODE_OPTIONS, idToText(job.resumeMode)),
  coverLetterMode: optionLabel(JOB_FIELD_MODE_OPTIONS, idToText(job.coverLetterMode)),
})

/** The form values as the read view shows them (the Preview step), with the names of the chosen options. */
export const toJobViewFromForm = (v: JobFormValues, options: JobOptions | null | undefined, jobSkills: readonly JobSkill[] = []): JobView => {
  const units = options?.hiringUnits ?? []
  const external = v.applyMethod === JOB_APPLY_METHOD.externalLink
  return {
    title: v.title.trim(),
    hiringName: findHiringUnit(units, v.hiringUnit)?.hiringName ?? '',
    curiaOffice: isDioceseHiring(units, v.hiringUnit) ? v.curiaOffice.trim() : '',
    categoryName: lookupName(options?.categories, v.categoryId),
    employmentTypeName: lookupName(options?.employmentTypes, v.employmentTypeId),
    openings: v.openings.trim(),
    workplaceTypeName: lookupName(options?.workplaceTypes, v.workplaceTypeId),
    location: v.location.trim(),
    salary: salaryText(toNumberOrUndefined(v.salaryFrom), toNumberOrUndefined(v.salaryTo), v.currencyCode, v.salaryPer),
    showSalary: v.showSalary,
    experienceLevelName: lookupName(options?.experienceLevels, v.experienceLevelId),
    educationLevelName: lookupName(options?.educationLevels, v.educationLevelId),
    startDate: dateText(v.startDate),
    closingDate: dateText(v.closingDate),
    aboutRole: v.aboutRole,
    responsibilities: v.responsibilities,
    requiredQualifications: v.requiredQualifications,
    preferredQualifications: v.preferredQualifications,
    benefits: v.benefits,
    skills: chosenSkills(v.skillIds, options?.skills ?? [], jobSkills),
    languages: cleanList(v.languages),
    requirements: cleanList(v.requirements),
    contactName: v.contactName.trim(),
    contactEmail: v.contactEmail.trim(),
    contactPhone: v.contactPhone.trim(),
    howToApply: optionLabel(JOB_APPLY_METHOD_OPTIONS, v.applyMethod),
    applyUrl: external ? v.applyUrl.trim() : '',
    resumeMode: optionLabel(JOB_FIELD_MODE_OPTIONS, v.resumeMode),
    coverLetterMode: optionLabel(JOB_FIELD_MODE_OPTIONS, v.coverLetterMode),
  }
}

/** The facts of the Overview card: hiring unit, office, category, type, openings, workplace, location, salary (marked when hidden from seekers), levels and dates. */
export const jobOverviewFacts = (view: JobView): JobFact[] => [
  { key: 'hiringFor', label: 'Hiring For', value: view.hiringName },
  ...(view.curiaOffice ? [{ key: 'curiaOffice', label: 'Curia Office', value: view.curiaOffice }] : []),
  { key: 'category', label: 'Category', value: view.categoryName },
  { key: 'employmentType', label: 'Employment Type', value: view.employmentTypeName },
  { key: 'openings', label: 'Openings', value: view.openings },
  { key: 'workplaceType', label: 'Workplace Type', value: view.workplaceTypeName },
  { key: 'location', label: 'Location', value: view.location },
  { key: 'salary', label: view.showSalary ? 'Salary' : 'Salary (Hidden From Seekers)', value: view.salary },
  { key: 'experienceLevel', label: 'Experience Level', value: view.experienceLevelName },
  { key: 'educationLevel', label: 'Education Level', value: view.educationLevelName },
  { key: 'startDate', label: 'Work Start Date', value: view.startDate },
  { key: 'closingDate', label: 'Closing Date', value: view.closingDate },
]

/** The facts of the How To Apply card. */
export const jobApplyFacts = (view: JobView): JobFact[] => [
  { key: 'howToApply', label: 'How To Apply', value: view.howToApply },
  ...(view.applyUrl ? [{ key: 'applyUrl', label: 'Application Link', value: view.applyUrl }] : []),
  { key: 'resume', label: 'Résumé', value: view.resumeMode },
  { key: 'coverLetter', label: 'Cover Letter', value: view.coverLetterMode },
  { key: 'contactName', label: 'Contact Name', value: view.contactName },
  { key: 'contactEmail', label: 'Contact Email', value: view.contactEmail },
  { key: 'contactPhone', label: 'Contact Phone', value: view.contactPhone },
]

/** The rich-text parts of the description that hold text (About The Role always). */
export const jobDescriptionParts = (view: JobView): JobFact[] => [
  { key: 'aboutRole', label: 'About The Role', value: view.aboutRole },
  { key: 'responsibilities', label: 'Responsibilities', value: view.responsibilities },
  { key: 'requiredQualifications', label: 'Required Qualifications', value: view.requiredQualifications },
  { key: 'preferredQualifications', label: 'Preferred Qualifications', value: view.preferredQualifications },
  { key: 'benefits', label: 'Benefits', value: view.benefits },
].filter((part) => part.key === 'aboutRole' || part.value.trim() !== '')
//#endregion
