import { z } from 'zod'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { hasRichText } from '@app/utilities/hasRichText'
import { toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'

/** The limits of `JobLimits` (Job Portal API, `Infrastructure/Constants/JobLimits.cs`, the columns of script 691); the API validator is authoritative. */
export const JOB_FIELD_LIMITS = Object.freeze({
  title: 150,
  curiaOffice: 150,
  richText: 20000,
  location: 200,
  openingsMax: 999,
  /** The digits of the largest number of openings (999). */
  openingsDigits: 3,
  salaryMax: 99_999_999.99,
  /** The characters of the largest salary (`99999999.99`). */
  salaryLength: 11,
  currencyCode: 3,
  contactName: 100,
  contactEmail: 255,
  contactPhone: 20,
  applyUrl: 500,
  /** The most skills of a job, each chosen once from the fixed list (`JobLimits.SkillsMax`, JP1c). */
  skillsMax: 20,
  languagesMax: 10,
  language: 50,
  requirementsMax: 20,
  requirement: 300,
  fileName: 150,
} as const)

/** The file rules of the API (JP-D21; the API also checks the bytes): the cover photo a JPEG, PNG or WebP of at most 2 MB, the job description a PDF of at most 5 MB. */
export const JOB_FILE_LIMITS = Object.freeze({
  cover: { maxSizeMb: 2, extensions: ['jpg', 'jpeg', 'png', 'webp'] },
  description: { maxSizeMb: 5, extensions: ['pdf'] },
} as const)

/**
 * The help texts of the form that state a limit, built from `JOB_FIELD_LIMITS` and `JOB_FILE_LIMITS` so a changed limit changes the text too (body text,
 * sentence case).
 */
export const JOB_HINTS = Object.freeze({
  richText: `Each part holds at most ${String(JOB_FIELD_LIMITS.richText)} characters including formatting.`,
  skills: `Search the list and choose up to ${String(JOB_FIELD_LIMITS.skillsMax)} skills.`,
  languages: `Press Enter to add a language (at most ${String(JOB_FIELD_LIMITS.languagesMax)}, each at most ${String(JOB_FIELD_LIMITS.language)} characters).`,
  requirements: `Press Enter to add a requirement (at most ${String(JOB_FIELD_LIMITS.requirementsMax)}, each at most ${String(JOB_FIELD_LIMITS.requirement)} characters).`,
  cover: `A JPEG, PNG or WebP image of at most ${String(JOB_FILE_LIMITS.cover.maxSizeMb)} MB, shown at the top of the job.`,
  description: `A PDF of at most ${String(JOB_FILE_LIMITS.description.maxSizeMb)} MB that seekers can download.`,
} as const)

/** The shown states of a job (`JobState`): 1 Draft, 2 Scheduled, 3 Open, 4 Closed. */
export const JOB_STATE = Object.freeze({ draft: 1, scheduled: 2, open: 3, closed: 4 } as const)

/** The State filter and the state names. */
export const JOB_STATE_OPTIONS = Object.freeze([
  { value: '1', label: 'Draft' },
  { value: '2', label: 'Scheduled' },
  { value: '3', label: 'Open' },
  { value: '4', label: 'Closed' },
] as const)

/** How people apply (`ApplyMethod`): 1 in Job Portal, 2 on the employer's website. */
export const JOB_APPLY_METHOD = Object.freeze({ jobPortal: '1', externalLink: '2' } as const)

/** The How To Apply choices. */
export const JOB_APPLY_METHOD_OPTIONS = Object.freeze([
  { value: JOB_APPLY_METHOD.jobPortal, label: 'In Job Portal' },
  { value: JOB_APPLY_METHOD.externalLink, label: 'External Link' },
] as const)

/** The mode of a part of the application form (résumé, cover letter): 1 Required, 2 Optional, 3 Hidden. */
export const JOB_FIELD_MODE_OPTIONS = Object.freeze([
  { value: '1', label: 'Required' },
  { value: '2', label: 'Optional' },
  { value: '3', label: 'Hidden' },
] as const)

/** The salary period (`SalaryPer` of `JobDTO`): 1 per hour, 2 per month, 3 per year. */
export const JOB_SALARY_PER_OPTIONS = Object.freeze([
  { value: '1', label: 'Hour' },
  { value: '2', label: 'Month' },
  { value: '3', label: 'Year' },
] as const)

/** The Publish choices: now, or at a chosen date and time (a scheduled job). */
export const JOB_PUBLISH_WHEN = Object.freeze({ now: 'now', later: 'later' } as const)

export const JOB_PUBLISH_WHEN_OPTIONS = Object.freeze([
  { value: JOB_PUBLISH_WHEN.now, label: 'Now' },
  { value: JOB_PUBLISH_WHEN.later, label: 'On A Chosen Date And Time' },
] as const)

/** The texts of the form and file rules: the texts of `JobPortalMessageCatalog`, copied exactly (sentence case, backend rule 0.27); `openingsRequired` and `publishAtRequired` have no server text. */
export const JOB_MESSAGES = Object.freeze({
  hiringUnitRequired: 'Choose who you are hiring for.',
  titleRequired: 'Job title is required and must be at most 150 characters.',
  curiaOfficeTooLong: 'Curia office must be at most 150 characters.',
  categoryRequired: 'Category is required.',
  employmentTypeRequired: 'Employment type is required.',
  saveRefused: 'The job was not saved. Fix the fields marked in red.',
  openingsRequired: 'Number of openings is required.',
  openingsInvalid: 'Number of openings must be between 1 and 999.',
  aboutRoleRequired: 'About the role is required.',
  richTextTooLong: 'Each description part must be at most 20,000 characters including formatting.',
  workplaceTypeRequired: 'Workplace type is required.',
  locationRequired: 'Location is required and must be at most 200 characters.',
  salaryInvalid: 'Salary must be between 0 and 99,999,999.99.',
  salaryRangeInvalid: 'The highest salary must not be lower than the lowest salary.',
  currencyInvalid: 'Currency must be a three-letter code such as USD.',
  salaryPerRequired: 'Choose whether the salary is per hour, month or year.',
  closingDateRequired: 'Closing date is required and must be today or later.',
  contactNameTooLong: 'Contact name must be at most 100 characters.',
  contactEmailInvalid: 'Contact e-mail is not a valid e-mail address.',
  contactPhoneInvalid: 'Contact phone must be a 10-digit US number such as (555) 123-4567.',
  applyMethodInvalid: 'Choose how people apply.',
  applyUrlInvalid: 'The application link must be an https address of at most 500 characters.',
  formModeInvalid: 'Choose Required, Optional or Hidden.',
  skillsInvalid: `Choose at most ${String(JOB_FIELD_LIMITS.skillsMax)} skills from the list, each once.`,
  languagesInvalid: 'Add at most 10 languages of at most 50 characters each, without repeats.',
  requirementsInvalid: 'Add at most 20 requirements of at most 300 characters each.',
  imageInvalid: 'The image must be a JPEG, PNG or WebP file of at most 2 MB.',
  pdfInvalid: 'The file must be a PDF of at most 5 MB.',
  fileNameTooLong: 'The file name must be at most 150 characters.',
  publishAtRequired: 'Publish date and time is required.',
} as const)

/** An amount with at most eight whole digits and two decimals (the `decimal(18,2)` column capped at 99,999,999.99). */
const SALARY = /^\d{1,8}(\.\d{1,2})?$/

/** A whole number of 1 to 3 digits. */
const OPENINGS = /^\d{1,3}$/

/** Three capital letters (`JobLimits.CurrencyPattern`). */
const CURRENCY = /^[A-Z]{3}$/

/** A US phone number of ten digits, with or without the country code 1 (`JobLimits.ContactPhonePattern`). */
const CONTACT_PHONE = /^(\+?1[-. ]?)?\(?\d{3}\)?[-. ]?\d{3}[-. ]?\d{4}$/

/** An absolute https address (the API checks the same with `Uri` and the https scheme). */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#][^\s]*$/i

/** A choice of a select: present (`''` is none). */
const chosen = (message: string) => z.string().min(1, message)

/** A choice that must be one of the options. */
const oneOf = (options: readonly { value: string }[], message: string) => z.string().refine((value) => options.some((option) => option.value === value), message)

/** An optional rich-text part of the description. */
const richText = z.string().max(JOB_FIELD_LIMITS.richText, JOB_MESSAGES.richTextTooLong)

/** True when the list holds no blank item, no item longer than `max` and (when `unique`) no repeat, ignoring case. */
const listOk = (items: string[], max: number, unique: boolean): boolean =>
  items.every((item) => item.trim().length > 0 && item.trim().length <= max) && (!unique || new Set(items.map((item) => item.trim().toLowerCase())).size === items.length)

/** True when every skill value is the id of a record (a positive whole number) and none is chosen twice. */
const skillIdsOk = (items: string[]): boolean => items.every((item) => toPositiveInt(item) !== undefined) && new Set(items).size === items.length

/** A closing date: present and today or later (the API allows the earliest time zone, so it accepts a little more). */
const closingDate = z.string().refine((value) => value !== '' && value >= todayIsoDate(), JOB_MESSAGES.closingDateRequired)

/** An optional salary: empty, or an amount from 0 to 99,999,999.99. */
const salary = z.string().trim().refine((value) => value === '' || (SALARY.test(value) && (toNumberOrUndefined(value) ?? -1) <= JOB_FIELD_LIMITS.salaryMax), JOB_MESSAGES.salaryInvalid)

//#region Application form
/** The limits of `FormLimits` (Job Portal API, phase JP1b design section 2); the API validator and the SQL procedure are authoritative. */
export const QUESTION_LIMITS = Object.freeze({
  questionsMax: 20,
  optionsMin: 2,
  optionsMax: 20,
  text: 300,
  helpText: 500,
  option: 150,
  templateName: 100,
} as const)

/** The kinds of a question (`QuestionKind`), as select values. */
export const QUESTION_KIND = Object.freeze({
  shortText: '1', longText: '2', yesNo: '3', singleChoice: '4', multipleChoice: '5', number: '6', date: '7', file: '8', link: '9',
} as const)

/** The Kind choices of a question. */
export const QUESTION_KIND_OPTIONS = Object.freeze([
  { value: QUESTION_KIND.shortText, label: 'Short Text' },
  { value: QUESTION_KIND.longText, label: 'Long Text' },
  { value: QUESTION_KIND.yesNo, label: 'Yes / No' },
  { value: QUESTION_KIND.singleChoice, label: 'Single Choice' },
  { value: QUESTION_KIND.multipleChoice, label: 'Multiple Choice' },
  { value: QUESTION_KIND.number, label: 'Number' },
  { value: QUESTION_KIND.date, label: 'Date' },
  { value: QUESTION_KIND.file, label: 'File' },
  { value: QUESTION_KIND.link, label: 'Link' },
] as const)

/** The two options of a Yes / No question, in this order (the server stores these texts). */
export const YES_NO_OPTION_TEXTS = Object.freeze(['Yes', 'No'] as const)

/** True when the poster writes the options of a question of this kind (Single Choice, Multiple Choice). */
export const isChoiceKind = (kind: string): boolean => kind === QUESTION_KIND.singleChoice || kind === QUESTION_KIND.multipleChoice

/** True when a question of this kind has options (Yes / No, Single Choice, Multiple Choice). */
export const hasQuestionOptions = (kind: string): boolean => kind === QUESTION_KIND.yesNo || isChoiceKind(kind)

/** The help texts of the question builder that state a limit, built from `QUESTION_LIMITS` (body text, sentence case). */
export const QUESTION_HINTS = Object.freeze({
  questions: `Seekers answer these questions when they apply in Job Portal: at most ${String(QUESTION_LIMITS.questionsMax)} questions, in the order shown.`,
  text: `At most ${String(QUESTION_LIMITS.text)} characters.`,
  helpText: `At most ${String(QUESTION_LIMITS.helpText)} characters, shown under the question.`,
  options: `${String(QUESTION_LIMITS.optionsMin)} to ${String(QUESTION_LIMITS.optionsMax)} options of at most ${String(QUESTION_LIMITS.option)} characters each. Tick Screen Out on an answer that does not qualify: the application is still sent, marked Not qualified.`,
  yesNo: 'Tick Screen Out on the answer that does not qualify: the application is still sent, marked Not qualified.',
  templateName: `At most ${String(QUESTION_LIMITS.templateName)} characters, unique among your templates.`,
} as const)

/** The texts of the question rules: the texts of `JobPortalMessageCatalog`, copied exactly (sentence case, backend rule 0.27); `lockedNewRequired` is its `FormLocked`. */
export const QUESTION_MESSAGES = Object.freeze({
  tooManyQuestions: `A form can have at most ${String(QUESTION_LIMITS.questionsMax)} questions.`,
  kindInvalid: 'Choose a question type from the list.',
  textRequired: `Question text is required and must be at most ${String(QUESTION_LIMITS.text)} characters.`,
  helpTextTooLong: `Help text must be at most ${String(QUESTION_LIMITS.helpText)} characters.`,
  optionsCount: `A choice question needs ${String(QUESTION_LIMITS.optionsMin)} to ${String(QUESTION_LIMITS.optionsMax)} options.`,
  optionTextRequired: `Each option text is required and must be at most ${String(QUESTION_LIMITS.option)} characters.`,
  optionsNotUnique: 'Option texts must be unique within a question.',
  yesNoOptions: 'A Yes / No question has exactly two options, Yes and No.',
  allScreenOut: 'At least one option of a question must not screen out the applicant.',
  lockedNewRequired: 'This form is locked because people have applied. Existing questions cannot be changed or removed, and new questions must be optional.',
  templateNameRequired: `Template name is required and must be at most ${String(QUESTION_LIMITS.templateName)} characters.`,
} as const)

/** One option in the builder (its text is checked by the question, which knows the kind). */
const questionOptionSchema = z.object({ optionId: z.number().nullable(), text: z.string(), isScreenOut: z.boolean() })

/** The shape of a question in the builder, unchecked. */
const questionValues = z.object({
  questionId: z.number().nullable(), kind: z.string(), text: z.string(), helpText: z.string(), isRequired: z.boolean(), options: z.array(questionOptionSchema),
})

/** One question: kind, text, help text, and the option rules of its kind. */
const questionSchema = z
  .object({
    questionId: z.number().nullable(),
    kind: oneOf(QUESTION_KIND_OPTIONS, QUESTION_MESSAGES.kindInvalid),
    text: z.string().trim().min(1, QUESTION_MESSAGES.textRequired).max(QUESTION_LIMITS.text, QUESTION_MESSAGES.textRequired),
    helpText: z.string().trim().max(QUESTION_LIMITS.helpText, QUESTION_MESSAGES.helpTextTooLong),
    isRequired: z.boolean(),
    options: z.array(questionOptionSchema),
  })
  .superRefine((q, ctx) => {
    if (!hasQuestionOptions(q.kind)) return
    const texts = q.options.map((option) => option.text.trim())
    if (q.kind === QUESTION_KIND.yesNo) {
      if (texts.length !== YES_NO_OPTION_TEXTS.length || texts.some((text, i) => text !== YES_NO_OPTION_TEXTS[i])) ctx.addIssue({ code: 'custom', path: ['options'], message: QUESTION_MESSAGES.yesNoOptions })
    } else {
      if (texts.length < QUESTION_LIMITS.optionsMin || texts.length > QUESTION_LIMITS.optionsMax) ctx.addIssue({ code: 'custom', path: ['options'], message: QUESTION_MESSAGES.optionsCount })
      texts.forEach((text, i) => {
        if (text.length === 0 || text.length > QUESTION_LIMITS.option) ctx.addIssue({ code: 'custom', path: ['options', i, 'text'], message: QUESTION_MESSAGES.optionTextRequired })
      })
      const filled = texts.filter((text) => text !== '').map((text) => text.toLowerCase())
      if (new Set(filled).size !== filled.length) ctx.addIssue({ code: 'custom', path: ['options'], message: QUESTION_MESSAGES.optionsNotUnique })
    }
    if (q.options.length > 0 && q.options.every((option) => option.isScreenOut)) ctx.addIssue({ code: 'custom', path: ['options'], message: QUESTION_MESSAGES.allScreenOut })
  })

/**
 * The questions of a form: at most `questionsMax`, each valid. When the form is locked (an application arrived), a question added now must be optional; that
 * the existing questions are unchanged the builder ensures (they are read only) and the API checks (answer -7).
 */
export const questionsSchema = (locked: boolean) =>
  z.array(questionSchema).max(QUESTION_LIMITS.questionsMax, QUESTION_MESSAGES.tooManyQuestions).superRefine((questions, ctx) => {
    if (!locked) return
    questions.forEach((q, i) => {
      if (q.questionId === null && q.isRequired) ctx.addIssue({ code: 'custom', path: [i, 'isRequired'], message: QUESTION_MESSAGES.lockedNewRequired })
    })
  })

/** The schema of the Save As Template dialog. */
export const saveAsTemplateSchema = z.object({
  name: z.string().trim().min(1, QUESTION_MESSAGES.templateNameRequired).max(QUESTION_LIMITS.templateName, QUESTION_MESSAGES.templateNameRequired),
})
//#endregion

//#region Audience
/** The limits of `AudienceLimits` (Job Portal API, phase JP2 design section 2, JP8 D8-15); the API validator and the SQL procedure are authoritative. */
export const AUDIENCE_LIMITS = Object.freeze({
  placesMax: 50,
  /** The places or groups a picker shows for one search (the first page, sorted by name; the API takes at most 50 for groups). */
  pickerSize: 20,
  /** The most groups of a job, in all kinds (`AudienceLimits.GroupsMax`, JP8). */
  groupsMax: 20,
} as const)

/** The one sort column of `Job/GetAudienceGroups` (JP8 D8-15). */
export const AUDIENCE_GROUP_SORT = 'Name'

/** The kinds of an audience place (`AudienceKind`, JP11): 0 Everyone, 1 Diocese, 3 Parish, 4 School (2 is retired). */
export const AUDIENCE_KIND = Object.freeze({ everyone: 0, diocese: 1, parish: 3, school: 4 } as const)

/** The Who Can See It choice of the form: everyone in the ecosystem, or the chosen places. */
export const AUDIENCE_SCOPE = Object.freeze({ everyone: 'everyone', places: 'places' } as const)

/** The Who Can See It choices. */
export const AUDIENCE_SCOPE_OPTIONS = Object.freeze([
  { value: AUDIENCE_SCOPE.everyone, label: 'Everyone' },
  { value: AUDIENCE_SCOPE.places, label: 'Chosen Places' },
] as const)

/** The kinds a poster can choose a place of, as select values. */
export const AUDIENCE_KIND_OPTIONS = Object.freeze([
  { value: String(AUDIENCE_KIND.diocese), label: 'Diocese' },
  { value: String(AUDIENCE_KIND.parish), label: 'Parish' },
  { value: String(AUDIENCE_KIND.school), label: 'School' },
] as const)

/** The help texts of the Who Can See It step that state a limit, built from `AUDIENCE_LIMITS` (body text, sentence case). */
export const AUDIENCE_HINTS = Object.freeze({
  places: `Only people of these places see the job: at most ${String(AUDIENCE_LIMITS.placesMax)} dioceses, parishes or schools.`,
  ownPlaces: 'Only people of the ticked places see the job: your school, your parish or your diocese.',
  openToMovers: 'Also shows the job to seekers who name one of these places as a place they would like to work (seekers can name such places in a later release).',
  /** The Who section (JP8 D8-16). */
  groups: 'Only people who can see this job by its places and also belong to at least one chosen group will see it.',
  /** The group pickers: the limit in all kinds. */
  groupsMax: `At most ${String(AUDIENCE_LIMITS.groupsMax)} groups in all.`,
} as const)

/**
 * The texts of the audience rules: the same texts as `JobPortalMessageCatalog` (sentence case, backend rule 0.27). `everyoneExclusive` is kept by construction in
 * the form: with Everyone the places are kept on screen but only the Everyone row is sent (`toJobAudienceInput`).
 */
export const AUDIENCE_MESSAGES = Object.freeze({
  scopeInvalid: 'Choose Everyone or chosen places.',
  tooManyPlaces: `A job can be shown to at most ${String(AUDIENCE_LIMITS.placesMax)} places.`,
  everyoneExclusive: 'Everyone cannot be combined with chosen places.',
  placeInvalid: 'Choose a diocese, parish or school from the list.',
  placesNotUnique: 'Each place can be chosen only once.',
  /** JP8 (`AudienceTooManyGroups`, `AudienceGroupsNotUnique`, `AudienceGroupInvalid`): the API's texts. */
  tooManyGroups: `Choose at most ${String(AUDIENCE_LIMITS.groupsMax)} groups.`,
  groupsNotUnique: 'Each group can be chosen only once.',
  groupInvalid: 'Some groups cannot be chosen for this job.',
  /** Written by the UI (the API treats an empty list as "not limited"): Limit To Groups on with no group chosen. */
  groupsRequired: 'Choose at least one group, or turn off Limit To Groups.',
} as const)

/** True when the kind is one a poster can choose a place of (Diocese, Parish, School). */
const isPlaceKind = (kind: number): boolean => kind === AUDIENCE_KIND.diocese || kind === AUDIENCE_KIND.parish || kind === AUDIENCE_KIND.school

/** One chosen place (its name travels with it for the list and the Preview). */
const audiencePlaceSchema = z.object({ placeKind: z.number(), placeId: z.number(), name: z.string(), parentName: z.string().nullable() })

/** One chosen group (its name travels with it for the list and the Preview); a role kind has `groupId` 0. */
const audienceGroupSchema = z.object({ groupKind: z.number(), groupId: z.number(), name: z.string(), parentName: z.string().nullable() })

/** The audience fields of the job form: Everyone or at most `placesMax` distinct places, never both; the flag; at most `groupsMax` distinct groups (JP8). */
const audienceFields = {
  audienceScope: oneOf(AUDIENCE_SCOPE_OPTIONS, AUDIENCE_MESSAGES.scopeInvalid),
  audiencePlaces: z
    .array(audiencePlaceSchema)
    .max(AUDIENCE_LIMITS.placesMax, AUDIENCE_MESSAGES.tooManyPlaces)
    .refine((places) => places.every((place) => isPlaceKind(place.placeKind) && Number.isInteger(place.placeId) && place.placeId > 0), AUDIENCE_MESSAGES.placeInvalid)
    .refine((places) => new Set(places.map((place) => `${String(place.placeKind)}-${String(place.placeId)}`)).size === places.length, AUDIENCE_MESSAGES.placesNotUnique),
  openToMovers: z.boolean(),
  audienceLimitGroups: z.boolean(),
  audienceGroups: z
    .array(audienceGroupSchema)
    .max(AUDIENCE_LIMITS.groupsMax, AUDIENCE_MESSAGES.tooManyGroups)
    .refine((groups) => groups.every((group) => Number.isInteger(group.groupKind) && group.groupKind > 0 && Number.isInteger(group.groupId) && group.groupId >= 0), AUDIENCE_MESSAGES.groupInvalid)
    .refine((groups) => new Set(groups.map((group) => `${String(group.groupKind)}-${String(group.groupId)}`)).size === groups.length, AUDIENCE_MESSAGES.groupsNotUnique),
}
//#endregion

/** The fields of the job form: a preview of `JobDTOValidator` with the same texts. */
const jobFields = z
  .object({
    hiringUnit: chosen(JOB_MESSAGES.hiringUnitRequired),
    curiaOffice: z.string().trim().max(JOB_FIELD_LIMITS.curiaOffice, JOB_MESSAGES.curiaOfficeTooLong),
    title: z.string().trim().min(1, JOB_MESSAGES.titleRequired).max(JOB_FIELD_LIMITS.title, JOB_MESSAGES.titleRequired),
    categoryId: chosen(JOB_MESSAGES.categoryRequired),
    employmentTypeId: chosen(JOB_MESSAGES.employmentTypeRequired),
    openings: z.string().trim().min(1, JOB_MESSAGES.openingsRequired).refine((value) => OPENINGS.test(value) && (toNumberOrUndefined(value) ?? 0) >= 1, JOB_MESSAGES.openingsInvalid),
    aboutRole: z.string().refine((value) => hasRichText(value), JOB_MESSAGES.aboutRoleRequired).pipe(richText),
    responsibilities: richText,
    requiredQualifications: richText,
    preferredQualifications: richText,
    benefits: richText,
    experienceLevelId: z.string(),
    educationLevelId: z.string(),
    skillIds: z.array(z.string()).refine((items) => items.length <= JOB_FIELD_LIMITS.skillsMax && skillIdsOk(items), JOB_MESSAGES.skillsInvalid),
    languages: z.array(z.string()).refine((items) => items.length <= JOB_FIELD_LIMITS.languagesMax && listOk(items, JOB_FIELD_LIMITS.language, true), JOB_MESSAGES.languagesInvalid),
    requirements: z.array(z.string()).refine((items) => items.length <= JOB_FIELD_LIMITS.requirementsMax && listOk(items, JOB_FIELD_LIMITS.requirement, false), JOB_MESSAGES.requirementsInvalid),
    workplaceTypeId: chosen(JOB_MESSAGES.workplaceTypeRequired),
    location: z.string().trim().min(1, JOB_MESSAGES.locationRequired).max(JOB_FIELD_LIMITS.location, JOB_MESSAGES.locationRequired),
    salaryFrom: salary,
    salaryTo: salary,
    currencyCode: z.string().trim().refine((value) => value === '' || CURRENCY.test(value), JOB_MESSAGES.currencyInvalid),
    salaryPer: z.string(),
    showSalary: z.boolean(),
    startDate: z.string(),
    closingDate,
    contactName: z.string().trim().max(JOB_FIELD_LIMITS.contactName, JOB_MESSAGES.contactNameTooLong),
    contactEmail: z.string().trim().refine((value) => value === '' || (value.length <= JOB_FIELD_LIMITS.contactEmail && z.email().safeParse(value).success), JOB_MESSAGES.contactEmailInvalid),
    contactPhone: z.string().trim().refine((value) => value === '' || (value.length <= JOB_FIELD_LIMITS.contactPhone && CONTACT_PHONE.test(value)), JOB_MESSAGES.contactPhoneInvalid),
    applyMethod: oneOf(JOB_APPLY_METHOD_OPTIONS, JOB_MESSAGES.applyMethodInvalid),
    applyUrl: z.string().trim(),
    resumeMode: oneOf(JOB_FIELD_MODE_OPTIONS, JOB_MESSAGES.formModeInvalid),
    coverLetterMode: oneOf(JOB_FIELD_MODE_OPTIONS, JOB_MESSAGES.formModeInvalid),
  })

/**
 * The schema of the job form: a preview of `JobDTOValidator` with the same texts, and of the application form (`SaveJobForm`). `formLocked`: the job's form
 * is locked (`isLocked` of `GetJobForm`); `checkQuestions`: people apply in Job Portal (the builder is shown, and the form is saved, only then). The questions
 * are a field of their own, so their rules run even while another field is invalid. The audience fields preview `SaveJobAudience` (Everyone alone, or at most
 * `AUDIENCE_LIMITS.placesMax` distinct places; with Everyone the places stay on screen but only the Everyone row is sent) and, since JP8, at most
 * `AUDIENCE_LIMITS.groupsMax` distinct groups, at least one while Limit To Groups is on (off: the picks stay on screen, no group is sent).
 */
export const jobSchema = (formLocked: boolean, checkQuestions: boolean) =>
  jobFields.extend({ questions: checkQuestions ? questionsSchema(formLocked) : z.array(questionValues), ...audienceFields }).superRefine((v, ctx) => {
    const from = toNumberOrUndefined(v.salaryFrom)
    const to = toNumberOrUndefined(v.salaryTo)
    if (from !== undefined && to !== undefined && to < from) ctx.addIssue({ code: 'custom', path: ['salaryTo'], message: JOB_MESSAGES.salaryRangeInvalid })
    if ((v.salaryFrom !== '' || v.salaryTo !== '') && v.salaryPer === '') ctx.addIssue({ code: 'custom', path: ['salaryPer'], message: JOB_MESSAGES.salaryPerRequired })
    const needsUrl = v.applyMethod === JOB_APPLY_METHOD.externalLink || v.applyUrl !== ''
    if (needsUrl && !(v.applyUrl.length <= JOB_FIELD_LIMITS.applyUrl && HTTPS_ADDRESS.test(v.applyUrl))) ctx.addIssue({ code: 'custom', path: ['applyUrl'], message: JOB_MESSAGES.applyUrlInvalid })
    if (v.audienceLimitGroups && v.audienceGroups.length === 0) ctx.addIssue({ code: 'custom', path: ['audienceGroups'], message: AUDIENCE_MESSAGES.groupsRequired })
  })

/** The fields of the job form that break a rule of `jobSchema` now (the first part of each issue's path), so the step bar ticks only a step without one. */
export const invalidJobFields = (values: unknown, formLocked: boolean, checkQuestions: boolean): string[] => {
  const result = jobSchema(formLocked, checkQuestions).safeParse(values)
  return result.success ? [] : result.error.issues.map((issue) => String(issue.path[0] ?? ''))
}

/** The schema of the Publish dialog: a date and time is needed only for a scheduled publish (the API publishes now when it is in the past). */
export const jobPublishSchema = z
  .object({ when: z.string(), publishAt: z.string() })
  .superRefine((v, ctx) => {
    if (v.when === JOB_PUBLISH_WHEN.later && v.publishAt === '') ctx.addIssue({ code: 'custom', path: ['publishAt'], message: JOB_MESSAGES.publishAtRequired })
  })

/** The schema of the Reopen dialog: a new closing date, today or later. */
export const jobReopenSchema = z.object({ closingDate })

/** The extension of a file name in lower case (`cover.PNG` gives `png`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem of a file against a rule (type, size, name length), or `undefined` when it may be sent. */
const checkFile = (file: File, rule: { maxSizeMb: number; extensions: readonly string[] }, invalid: string): string | undefined => {
  if (!rule.extensions.includes(extensionOf(file.name))) return invalid
  if (file.size === 0 || file.size > megabytesToBytes(rule.maxSizeMb)) return invalid
  if (file.name.length > JOB_FIELD_LIMITS.fileName) return JOB_MESSAGES.fileNameTooLong
  return undefined
}

/** The problem of a chosen cover photo (JPEG, PNG or WebP of at most 2 MB), or `undefined`. The server checks the bytes again. */
export const validateJobCover = (file: File): string | undefined => checkFile(file, JOB_FILE_LIMITS.cover, JOB_MESSAGES.imageInvalid)

/** The problem of a chosen job-description file (PDF of at most 5 MB), or `undefined`. The server checks the bytes again. */
export const validateJobDescriptionFile = (file: File): string | undefined => checkFile(file, JOB_FILE_LIMITS.description, JOB_MESSAGES.pdfInvalid)
