import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of My Jobs (`JobListResult`). `closingDate` is a date; `publishAt` and `createdAt` are UTC instants without `Z`. `state`: 1 Draft, 2 Scheduled, 3 Open, 4 Closed. */
export interface JobRow {
  id: number
  title: string
  hiringName: string
  employmentTypeName: string
  location: string
  /** 1 in Job Portal, 2 on the employer's website. */
  applyMethod: number
  state: number
  closingDate: string
  publishAt: string | null
  createdAt: string
  hasCover: boolean
}

/** The full job of the Edit Job and Job Details pages (`JobResult`); the rich-text parts are sanitised HTML. */
export interface JobDetail extends JobRow {
  /** 1 diocese, 2 parish, 3 school (JP11). */
  hiringKind: number
  hiringId: number
  curiaOffice: string | null
  categoryId: number
  categoryName: string
  employmentTypeId: number
  openings: number
  aboutRole: string
  responsibilities: string | null
  requiredQualifications: string | null
  preferredQualifications: string | null
  benefits: string | null
  experienceLevelId: number | null
  experienceLevelName: string | null
  educationLevelId: number | null
  educationLevelName: string | null
  workplaceTypeId: number
  workplaceTypeName: string
  salaryFrom: number | null
  salaryTo: number | null
  currencyCode: string
  /** 1 per hour, 2 per month, 3 per year. */
  salaryPer: number | null
  showSalary: boolean
  startDate: string | null
  /** The stored status: 1 Draft, 2 Published, 3 Closed by hand (`state` is what the pages show). */
  status: number
  closedAt: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  applyUrl: string | null
  /** 1 Required, 2 Optional, 3 Hidden. */
  resumeMode: number
  coverLetterMode: number
  externalClickCount: number
  descriptionFileTitle: string | null
  hasEmployerLogo: boolean
  postedByName: string
  updatedAt: string | null
  /** The job's skills from the fixed list (JP1c); a skill taken off the list since keeps `isActive` false and stays on the job until it is removed. */
  skills: JobSkill[]
  languages: string[]
  requirements: string[]
}

/** An id and a name of a lookup of the job form. */
export interface JobOption {
  id: number
  name: string
}

/** A skill of a saved job (`GetJob`): `isActive` false when the skill is no longer on the fixed list. */
export interface JobSkill extends JobOption {
  isActive: boolean
}

/** One unit the poster may hire for: the poster's own diocese, parish or school (JP11). */
export interface HiringUnit {
  hiringKind: number
  hiringId: number
  hiringName: string
  /** The location the form proposes (city and state of the unit), or null. */
  defaultLocation: string | null
}

/** The options of the job form (`JobOptionsResult`); the API answers `null` when the poster may hire for no unit. */
export interface JobOptions {
  hiringUnits: HiringUnit[]
  categories: JobOption[]
  employmentTypes: JobOption[]
  workplaceTypes: JobOption[]
  experienceLevels: JobOption[]
  educationLevels: JobOption[]
  /** The fixed list of skills (active only, sorted by name): the posters pick from it, nobody types a new name (JP1c). */
  skills: JobOption[]
}

/** The query of My Jobs (`JobQueryDTO`): paging, title-prefix search, sort and the state filter. */
export interface JobQuery extends PageQuery {
  state?: number
  /** Minutes the browser's clock is ahead of UTC, so a searched created date is the date the list shows. */
  utcOffsetMinutes: number
}

/** The JSON body of `Job/SaveJob` (`JobDTO`). Dates are `yyyy-MM-dd`; the posting unit's scope is the token's, checked by the server. */
export interface JobInput {
  hiringKind: number
  hiringId: number
  curiaOffice: string | null
  title: string
  categoryId: number
  employmentTypeId: number
  openings: number
  aboutRole: string
  responsibilities: string | null
  requiredQualifications: string | null
  preferredQualifications: string | null
  benefits: string | null
  experienceLevelId: number | null
  educationLevelId: number | null
  workplaceTypeId: number
  location: string
  salaryFrom: number | null
  salaryTo: number | null
  currencyCode: string | null
  salaryPer: number | null
  showSalary: boolean
  startDate: string | null
  closingDate: string
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  applyMethod: number
  applyUrl: string | null
  resumeMode: number
  coverLetterMode: number
  /** The ids of the chosen skills of the fixed list (unique, at most `JOB_FIELD_LIMITS.skillsMax`); an inactive skill the job already has may stay. */
  skillIds: number[]
  languages: string[]
  requirements: string[]
}

/** The JSON body of `Job/UpdateJob` (`JobUpdateDTO`). */
export interface JobUpdateInput extends JobInput {
  id: number
}

/** The JSON body of `Job/PublishJob`: `publishAt` is a UTC instant, or null to publish now. */
export interface JobPublishInput {
  id: number
  publishAt: string | null
}

/** The JSON body of `Job/ReopenJob`: the new closing date (`yyyy-MM-dd`). */
export interface JobReopenInput {
  id: number
  closingDate: string
}

/** The values of the Add / Edit Job form. Choices are kept as text (`''` = none); numbers are typed as text and converted when sent. */
export interface JobFormValues {
  /** `{hiringKind}-{hiringId}` of the chosen unit. */
  hiringUnit: string
  curiaOffice: string
  title: string
  categoryId: string
  employmentTypeId: string
  openings: string
  aboutRole: string
  responsibilities: string
  requiredQualifications: string
  preferredQualifications: string
  benefits: string
  experienceLevelId: string
  educationLevelId: string
  /** The ids of the chosen skills as text (the values of the multi-select); sent as numbers. */
  skillIds: string[]
  languages: string[]
  requirements: string[]
  workplaceTypeId: string
  location: string
  salaryFrom: string
  salaryTo: string
  currencyCode: string
  salaryPer: string
  showSalary: boolean
  startDate: string
  closingDate: string
  contactName: string
  contactEmail: string
  contactPhone: string
  applyMethod: string
  applyUrl: string
  resumeMode: string
  coverLetterMode: string
  /** The questions of the application form (`Job/GetJobForm`), saved with `Job/SaveJobForm` after the job; empty on the add page. */
  questions: QuestionFormValues[]
  /** Who can see the job (`Job/GetJobAudience`): `AUDIENCE_SCOPE.everyone` or `.places`; saved with `Job/SaveJobAudience` after the job. */
  audienceScope: string
  /** The chosen places with their names (empty for Everyone). */
  audiencePlaces: AudiencePlace[]
  /** Also open to people who name these places as places they would work (JP-D12). */
  openToMovers: boolean
  /** Limit To Groups (JP8): off sends no groups (`groups: []`) but keeps the picks on screen, as Everyone keeps the places. */
  audienceLimitGroups: boolean
  /** The chosen groups with their names (role kinds with `groupId` 0). */
  audienceGroups: AudienceGroup[]
}

/**
 * A place of a job's audience as the API sends it (`PlaceView`). `placeKind`: 0 Everyone, 1 Diocese, 3 Parish, 4 School; `placeId` is 0
 * for Everyone. `parentName`: the diocese of a parish, "parish, diocese" of a school, else null.
 */
export interface AudiencePlace {
  placeKind: number
  placeId: number
  name: string
  parentName: string | null
}

/**
 * A group of a job's audience as the API sends it (`GroupView`, JP8): a role kind (Clergy, Religious, Staff) has `groupId` 0, `name` the kind's name and
 * `parentName` null; a ministry body has "{kind}, {diocese}" as `parentName`, a congregation its abbreviation.
 */
export interface AudienceGroup {
  groupKind: number
  groupId: number
  name: string
  parentName: string | null
}

/** A group kind the poster may choose (`GroupKindView`, the active kinds in their order). `hasChoices`: its groups are picked from a list (ministry body, congregation); else a tick. */
export interface AudienceGroupKind {
  groupKind: number
  name: string
  hasChoices: boolean
}

/**
 * Who can see a job (`Job/GetJobAudience`). `anyPlace`: the poster may choose any diocese, parish or school (Diocese Poster); false for a Parish or School
 * Poster. `groups`: the chosen groups (JP8, none when the job is not limited to groups); `groupKinds`: the kinds the step offers (read from the API, never a constant).
 * `version`: the job's version when read, sent back unchanged with the save (a job changed since then is refused, 409).
 */
export interface JobAudience {
  jobId: number
  openToMovers: boolean
  anyPlace: boolean
  version: number
  places: AudiencePlace[]
  groups: AudienceGroup[]
  groupKinds: AudienceGroupKind[]
}

/** A place as `Job/SaveJobAudience` takes it (`Place`); Everyone is `{ placeKind: 0, placeId: 0 }`. */
export interface AudiencePlaceInput {
  placeKind: number
  placeId: number
}

/** A group as `Job/SaveJobAudience` takes it (`Group`); a role kind has `groupId` 0. */
export interface AudienceGroupInput {
  groupKind: number
  groupId: number
}

/** The JSON body of `Job/SaveJobAudience`: the whole set of places, the flag, the groups (always sent: an empty array means not limited to groups) and the version read. */
export interface JobAudienceInput {
  jobId: number
  openToMovers: boolean
  places: AudiencePlaceInput[]
  groups: AudienceGroupInput[]
  version: number
}

/** The query of `Job/GetAudiencePlaces`: one kind (1, 3 or 4), a name-prefix search and, for parishes and schools, an optional diocese; sorted by name, then id. */
export interface AudiencePlaceQuery {
  placeKind: number
  search?: string
  dioceseId?: number
  pageNumber: number
  pageSize: number
}

/** The query of `Job/GetAudienceGroups` (JP8): one kind with choices, a name-prefix search, an optional diocese; sorted by name, then id. */
export interface AudienceGroupQuery {
  groupKind: number
  search?: string
  dioceseId?: number
  pageNumber: number
  pageSize: number
  sortBy: string
}

/** A place as the Who Can See It view shows it. */
export interface AudiencePlaceView {
  key: string
  kindName: string
  name: string
  parentName: string
}

/** Who can see a job as the read view shows it (Job Details, Preview). */
export interface AudienceView {
  everyone: boolean
  openToMovers: boolean
  places: AudiencePlaceView[]
  /** The chosen groups as one line (`Clergy, Sisters Of Mercy (RSM)`); '' when the job is not limited to groups. */
  groups: string
}

/** An answer option of a question as the API sends and takes it; `id` is null (or left out) for a new option. */
export interface FormQuestionOption {
  id?: number | null
  text: string
  isScreenOut: boolean
}

/**
 * A question of an application form as the API sends and takes it (`Question` of the contract). `kind`: 1 Short Text, 2 Long Text, 3 Yes / No, 4 Single
 * Choice, 5 Multiple Choice, 6 Number, 7 Date, 8 File, 9 Link; only 3, 4 and 5 have options. The array order is the order.
 */
export interface FormQuestion {
  id?: number | null
  kind: number
  text: string
  helpText?: string | null
  isRequired: boolean
  options: FormQuestionOption[]
}

/** The application form of a job (`Job/GetJobForm`): locked once the first application arrived (existing questions stay as they are). */
export interface JobApplicationForm {
  jobId: number
  isLocked: boolean
  questions: FormQuestion[]
}

/** The JSON body of `Job/SaveJobForm`: the whole set, ids of existing questions and options sent back. */
export interface JobApplicationFormInput {
  jobId: number
  questions: FormQuestion[]
}

/** One row of the poster's form templates (`FormTemplate/GetFormTemplates`): the picker of Load Template. */
export interface FormTemplateRow {
  id: number
  name: string
  questionCount: number
  updatedAt: string
}

/** One form template (`FormTemplate/GetFormTemplate`): the two modes and the questions (their ids are the template's own). */
export interface FormTemplateDetail {
  id: number
  name: string
  resumeMode: number
  coverLetterMode: number
  questions: FormQuestion[]
}

/** The JSON body of `FormTemplate/SaveFormTemplate` (Save As Template): the questions without ids. */
export interface FormTemplateInput {
  name: string
  resumeMode: number
  coverLetterMode: number
  questions: FormQuestion[]
}

/** An option of a question in the builder (`optionId` null for a new option). */
export interface QuestionOptionFormValues {
  optionId: number | null
  text: string
  isScreenOut: boolean
}

/** A question in the builder: the kind as text (a select value), `questionId` null for a new question. */
export interface QuestionFormValues {
  questionId: number | null
  kind: string
  text: string
  helpText: string
  isRequired: boolean
  options: QuestionOptionFormValues[]
}

/** The values of the Save As Template dialog. */
export interface SaveAsTemplateFormValues {
  name: string
}

/** A question as the read view shows it (Job Details, Preview). */
export interface QuestionView {
  key: string
  number: string
  kindName: string
  text: string
  helpText: string
  isRequired: boolean
  options: { key: string; text: string; isScreenOut: boolean }[]
}

/** What the job form reads from `location.state`: the job (edit), and after the first save of a new job the step to show and whether Publish was asked for. */
export interface JobFormRouteState {
  id: number | undefined
  step: number
  publish: boolean
}

/** The values of the Publish dialog: now, or at a chosen local date and time (`yyyy-MM-ddTHH:mm`). */
export interface JobPublishFormValues {
  when: string
  publishAt: string
}

/** The values of the Reopen dialog. */
export interface JobReopenFormValues {
  closingDate: string
}

/** The filters of My Jobs beside the table state ('' = every state). */
export interface JobFilters {
  state: string
}

/** A job as the read view shows it: built from a saved job (Job Details) or from the form values (the Preview step). Texts are display text, `-` free. */
export interface JobView {
  title: string
  hiringName: string
  curiaOffice: string
  categoryName: string
  employmentTypeName: string
  openings: string
  workplaceTypeName: string
  location: string
  salary: string
  showSalary: boolean
  experienceLevelName: string
  educationLevelName: string
  startDate: string
  closingDate: string
  aboutRole: string
  responsibilities: string
  requiredQualifications: string
  preferredQualifications: string
  benefits: string
  /** The names of the skills (ids from the records, for the keys). */
  skills: JobOption[]
  languages: string[]
  requirements: string[]
  contactName: string
  contactEmail: string
  contactPhone: string
  howToApply: string
  applyUrl: string
  resumeMode: string
  coverLetterMode: string
}

/** A fact of the read view: a label and its display text. */
export interface JobFact {
  key: string
  label: string
  value: string
}

/** `Applicant/GetApplicantCounts` as Job Details reads it (JP5 D5-3): the count of the job's applications per status (1 Applied to 5 Withdrawn). */
export interface JobApplicantCounts {
  jobId: number
  openings: number
  counts: { status: number; count: number }[]
}
