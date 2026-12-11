import type { FieldOption } from '@app/components/formControls'
import { isoDatePart, monthName, monthStartIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  BadgeFormValues, CertificationFormValues, EducationFormValues, ExperienceFormValues, LanguageFormValues, ProfileBadge, ProfileBadgesFormValues, ProfileBadgesInput, ProfileCertification,
  ProfileCertificationsFormValues, ProfileCertificationsInput, ProfileEducation, ProfileEducationFormValues, ProfileEducationInput, ProfileExperience, ProfileExperiencesFormValues,
  ProfileExperiencesInput, ProfileItemView, ProfileLanguage, ProfileLanguagesFormValues, ProfileLanguagesInput, ProfileOption, ProfileSkill, ProfileSkillsFormValues, ProfileSkillsInput,
  ProfileSummaryFormValues, ProfileSummaryInput, SeekerProfile,
} from '../types/Profile.types'
import { PROFILE_FIELD_LIMITS, lastEducationYear } from '../validators/Profile.validator'

/** The route of My Profile. */
export const PROFILE_PATH = '/profile'

//#region Shared
/** The text of an optional field for the API: trimmed, `null` when empty. */
const toNullable = (value: string): string | null => emptyToUndefined(value) ?? null

/** A month of the API (`yyyy-MM-01`, or a date-time) as the date picker value (`yyyy-MM-dd`); '' when there is none. */
const toMonthValue = (value: string | null | undefined): string => isoDatePart(value)

/** A date picker value as the month the API takes (`yyyy-MM-01`), or `null` when empty. */
const toApiMonth = (value: string): string | null => emptyToUndefined(monthStartIsoDate(value)) ?? null

/** A month as the read view shows it (`Mar 2024`), '' when there is none. */
export const formatMonth = (value: string | null | undefined): string => {
  const date = isoDatePart(value)
  if (date === '') return ''
  return `${monthName(toPositiveInt(date.slice(5, 7)) ?? 0, 'short')} ${date.slice(0, 4)}`
}

/** The message of a whole-list rule (too many rows, a repeat) of a form error: its own message, else its `root` message (react-hook-form field arrays). */
export const arrayErrorMessage = (error: unknown): string | undefined => {
  if (typeof error !== 'object' || error === null) return undefined
  if ('message' in error && typeof error.message === 'string' && error.message !== '') return error.message
  if (!('root' in error) || typeof error.root !== 'object' || error.root === null || !('message' in error.root)) return undefined
  return typeof error.root.message === 'string' ? error.root.message : undefined
}

/** The word shown for an experience that has not ended. */
const CURRENT_PERIOD = 'Present'

/** The options of a lookup select. */
export const lookupOptions = (items: readonly ProfileOption[]): FieldOption[] => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The name of a lookup id, '' when it is not in the list. */
const lookupName = (items: readonly ProfileOption[], id: number | null): string => items.find((item) => item.id === id)?.name ?? ''
//#endregion

//#region Completeness
/** The Title Case label of each item the completeness can name as missing (the API's codes, D3-6). */
const MISSING_LABELS: Readonly<Record<string, string>> = Object.freeze({
  headline: 'Headline',
  about: 'About',
  experience: 'Experience',
  experiences: 'Experience',
  education: 'Education',
  skills: 'At Least 3 Skills',
  skill: 'At Least 3 Skills',
  languages: 'Language',
  language: 'Language',
  resume: 'Résumé',
  resumes: 'Résumé',
  preferences: 'Job Preferences',
  preference: 'Job Preferences',
})

/** The labels of the missing items: each code read without case, spaces or underscores (`Resume`, `resume`, `RESUME`); an unknown code is shown as sent. */
export const missingItemLabels = (codes: readonly string[]): string[] =>
  [...new Set(codes.map((code) => MISSING_LABELS[code.replace(/[^A-Za-z]/g, '').toLowerCase()] ?? code))]

/** The tone of the completeness bar: success when complete, primary while on the way, warning while low. */
export const completenessTone = (percent: number): 'success' | 'primary' | 'warning' => {
  if (percent >= 100) return 'success'
  return percent >= 50 ? 'primary' : 'warning'
}
//#endregion

//#region Summary
export const toSummaryFormValues = (profile: SeekerProfile): ProfileSummaryFormValues => ({ headline: profile.headline ?? '', about: profile.about ?? '' })

export const toSummaryInput = (v: ProfileSummaryFormValues): ProfileSummaryInput => ({ headline: toNullable(v.headline), about: toNullable(v.about) })

/** The name of the account (`First Last`). */
export const accountName = (profile: SeekerProfile): string => joinFilled([profile.account.firstName, profile.account.lastName], ' ')
//#endregion

//#region Experience
/** A new, empty experience row. */
export const emptyExperience = (): ExperienceFormValues => ({ title: '', organization: '', location: '', startMonth: '', endMonth: '', description: '' })

export const toExperiencesFormValues = (items: readonly ProfileExperience[]): ProfileExperiencesFormValues => ({
  items: items.map((item) => ({
    title: item.title,
    organization: item.organization,
    location: item.location ?? '',
    startMonth: toMonthValue(item.startMonth),
    endMonth: toMonthValue(item.endMonth),
    description: item.description ?? '',
  })),
})

export const toExperiencesInput = (v: ProfileExperiencesFormValues): ProfileExperiencesInput => ({
  items: v.items.map((item) => ({
    title: item.title.trim(),
    organization: item.organization.trim(),
    location: toNullable(item.location),
    startMonth: toApiMonth(item.startMonth) ?? '',
    endMonth: toApiMonth(item.endMonth),
    description: toNullable(item.description),
  })),
})

/** The experiences as the read view lists them: the newest list order of the API is kept. */
export const experienceViews = (items: readonly ProfileExperience[]): ProfileItemView[] =>
  items.map((item, i) => ({
    key: `${String(i + 1)}-${item.title}`,
    title: item.title,
    subtitle: joinFilled([item.organization, item.location]),
    period: `${formatMonth(item.startMonth)} - ${item.endMonth ? formatMonth(item.endMonth) : CURRENT_PERIOD}`,
    text: item.description ?? '',
  }))
//#endregion

//#region Education
/** A new, empty education row. */
export const emptyEducation = (): EducationFormValues => ({ school: '', qualification: '', field: '', educationLevelId: '', startYear: '', endYear: '' })

export const toEducationFormValues = (items: readonly ProfileEducation[]): ProfileEducationFormValues => ({
  items: items.map((item) => ({
    school: item.school,
    qualification: item.qualification ?? '',
    field: item.field ?? '',
    educationLevelId: idToText(item.educationLevelId),
    startYear: intToText(item.startYear),
    endYear: intToText(item.endYear),
  })),
})

export const toEducationInput = (v: ProfileEducationFormValues): ProfileEducationInput => ({
  items: v.items.map((item) => ({
    school: item.school.trim(),
    qualification: toNullable(item.qualification),
    field: toNullable(item.field),
    educationLevelId: toPositiveInt(item.educationLevelId) ?? null,
    startYear: toPositiveInt(item.startYear) ?? null,
    endYear: toPositiveInt(item.endYear) ?? null,
  })),
})

/** The year choices of the education selects, newest first: from `lastEducationYear()` down to `PROFILE_FIELD_LIMITS.yearMin`. */
export const educationYearOptions = (): FieldOption[] => {
  const last = lastEducationYear()
  return Array.from({ length: last - PROFILE_FIELD_LIMITS.yearMin + 1 }, (_, i) => {
    const year = intToText(last - i)
    return { value: year, label: year }
  })
}

/** The education rows as the read view lists them; the level name from the answer, else from the options. */
export const educationViews = (items: readonly ProfileEducation[], levels: readonly ProfileOption[]): ProfileItemView[] =>
  items.map((item, i) => ({
    key: `${String(i + 1)}-${item.school}`,
    title: item.school,
    subtitle: joinFilled([item.qualification, item.field, item.educationLevelName ?? lookupName(levels, item.educationLevelId)]),
    period: joinFilled([intToText(item.startYear), intToText(item.endYear)], ' - '),
    text: '',
  }))
//#endregion

//#region Certifications
/** A new, empty certification row. */
export const emptyCertification = (): CertificationFormValues => ({ name: '', issuer: '', issuedMonth: '', expiresMonth: '', link: '', description: '' })

export const toCertificationsFormValues = (items: readonly ProfileCertification[]): ProfileCertificationsFormValues => ({
  items: items.map((item) => ({
    name: item.name,
    issuer: item.issuer ?? '',
    issuedMonth: toMonthValue(item.issuedMonth),
    expiresMonth: toMonthValue(item.expiresMonth),
    link: item.link ?? '',
    description: item.description ?? '',
  })),
})

export const toCertificationsInput = (v: ProfileCertificationsFormValues): ProfileCertificationsInput => ({
  items: v.items.map((item) => ({
    name: item.name.trim(),
    issuer: toNullable(item.issuer),
    issuedMonth: toApiMonth(item.issuedMonth),
    expiresMonth: toApiMonth(item.expiresMonth),
    link: toNullable(item.link),
    description: toNullable(item.description),
  })),
})

/** The certifications as the read view lists them (`Issued Mar 2024, Expires Mar 2027`). */
export const certificationViews = (items: readonly ProfileCertification[]): ProfileItemView[] =>
  items.map((item, i) => ({
    key: `${String(i + 1)}-${item.name}`,
    title: item.name,
    subtitle: joinFilled([item.issuer, item.link]),
    period: joinFilled([item.issuedMonth ? `Issued ${formatMonth(item.issuedMonth)}` : '', item.expiresMonth ? `Expires ${formatMonth(item.expiresMonth)}` : '']),
    text: item.description ?? '',
  }))
//#endregion

//#region Skills
/** The mark of a skill of the profile that is no longer on the fixed list (shown on its chip; it can be removed, not chosen again). */
export const INACTIVE_SKILL_MARK = 'No Longer Listed'

/** A skill of the profile that is no longer on the list (`isActive` false), or one the list no longer sends. */
const isUnlistedSkill = (skill: ProfileSkill, listed: readonly ProfileOption[]): boolean => !skill.isActive || !listed.some((item) => item.id === skill.id)

/**
 * The options of the Skills multi-select: the fixed list (`GetProfileOptions`), then the profile's skills that are no longer listed, marked and disabled, so
 * they show as chosen and can be removed but not chosen again.
 */
export const skillOptions = (listed: readonly ProfileOption[], own: readonly ProfileSkill[]): FieldOption[] => [
  ...lookupOptions(listed),
  ...own.filter((skill) => isUnlistedSkill(skill, listed)).map((skill) => ({ value: idToText(skill.id), label: `${skill.name} (${INACTIVE_SKILL_MARK})`, disabled: true })),
]

/** The name of a skill chip in the read view, marked when it is no longer listed. */
export const skillLabel = (skill: ProfileSkill): string => (skill.isActive ? skill.name : `${skill.name} (${INACTIVE_SKILL_MARK})`)

export const toSkillsFormValues = (skills: readonly ProfileSkill[]): ProfileSkillsFormValues => ({ skillIds: skills.map((skill) => idToText(skill.id)) })

/** The skill ids of the form as numbers, each once (a value that is not a positive whole number is left out). */
export const toSkillsInput = (v: ProfileSkillsFormValues): ProfileSkillsInput => ({
  skillIds: [...new Set(v.skillIds.flatMap((value) => {
    const id = toPositiveInt(value)
    return id === undefined ? [] : [id]
  }))],
})
//#endregion

//#region Languages
/** A new, empty language row. */
export const emptyLanguage = (): LanguageFormValues => ({ name: '', levelId: '' })

export const toLanguagesFormValues = (items: readonly ProfileLanguage[]): ProfileLanguagesFormValues => ({
  items: items.map((item) => ({ name: item.name, levelId: idToText(item.levelId) })),
})

export const toLanguagesInput = (v: ProfileLanguagesFormValues): ProfileLanguagesInput => ({
  items: v.items.map((item) => ({ name: item.name.trim(), levelId: toPositiveInt(item.levelId) ?? 0 })),
})

/** A language as the read view shows it (`French: Fluent`). */
export const languageLabel = (language: ProfileLanguage, levels: readonly ProfileOption[]): string =>
  joinFilled([language.name, language.levelName || lookupName(levels, language.levelId)], ': ')
//#endregion

//#region Badges
/** The key of a badge (`Badge2Source15`: kind and source id), the stem of its control ids (rule F-20). */
export const badgeKey = (badge: Pick<ProfileBadge, 'kind' | 'sourceId'>): string => `Badge${intToText(badge.kind)}Source${intToText(badge.sourceId)}`

export const toBadgesFormValues = (badges: readonly ProfileBadge[]): ProfileBadgesFormValues => ({
  items: badges.map((badge): BadgeFormValues => ({ kind: badge.kind, sourceId: badge.sourceId, label: badge.label, isShown: badge.isShown })),
})

export const toBadgesInput = (v: ProfileBadgesFormValues): ProfileBadgesInput => ({
  items: v.items.map((item) => ({ kind: item.kind, sourceId: item.sourceId, isShown: item.isShown })),
})
//#endregion
