/** A lookup row of the profile options (`{ id, name }`): a skill, an education level, a language level. */
export interface ProfileOption {
  id: number
  name: string
}

/** One experience of the profile (`Profile/GetMyProfile`); the months are dates of the first day (`yyyy-MM-01`), `endMonth` null = current. */
export interface ProfileExperience {
  title: string
  organization: string
  location: string | null
  startMonth: string
  endMonth: string | null
  description: string | null
}

/** One education row of the profile; the level is a lookup id (`EducationLevel`), its name sent with it when the API has it. */
export interface ProfileEducation {
  school: string
  qualification: string | null
  field: string | null
  educationLevelId: number | null
  educationLevelName?: string | null
  startYear: number | null
  endYear: number | null
}

/** One certification of the profile; the months are dates of the first day (`yyyy-MM-01`) or null. */
export interface ProfileCertification {
  name: string
  issuer: string | null
  issuedMonth: string | null
  expiresMonth: string | null
  link: string | null
  description: string | null
}

/** A skill of the profile; `isActive` false = no longer on the fixed list (it may stay, as JP1c). */
export interface ProfileSkill {
  id: number
  name: string
  isActive: boolean
}

/** A language of the profile and its level (`LanguageLevel`: 1 Basic, 2 Conversational, 3 Fluent, 4 Native). */
export interface ProfileLanguage {
  name: string
  levelId: number
  levelName: string
}

/** A Verified badge read live from our records (`fn_AccountBadge`); `isShown` is the seeker's choice (hidden until shown). */
export interface ProfileBadge {
  kind: number
  sourceId: number
  label: string
  isShown: boolean
}

/** How complete the profile is: the percent and the codes of what is missing (computed when read, never stored). */
export interface ProfileCompleteness {
  percent: number
  missing: string[]
}

/** The account the profile belongs to, as Catholic Connect knows it (read only). */
export interface ProfileAccount {
  firstName: string
  lastName: string
  email: string
  dioceseName: string | null
  vicariateName: string | null
  parishName: string | null
  organizationName: string | null
  isAdult: boolean
}

/** The whole profile of the signed-in Job Seeker (`Profile/GetMyProfile`). */
export interface SeekerProfile {
  headline: string | null
  about: string | null
  experiences: ProfileExperience[]
  education: ProfileEducation[]
  certifications: ProfileCertification[]
  skills: ProfileSkill[]
  languages: ProfileLanguage[]
  badges: ProfileBadge[]
  completeness: ProfileCompleteness
  account: ProfileAccount
}

/** The lookups of the profile forms (`Profile/GetProfileOptions`): the active skills of the fixed list, the education and language levels. */
export interface ProfileOptions {
  skills: ProfileOption[]
  educationLevels: ProfileOption[]
  languageLevels: ProfileOption[]
}

//#region Inputs
/** The JSON body of `Profile/SaveProfileSummary`. */
export interface ProfileSummaryInput {
  headline: string | null
  about: string | null
}

/** The JSON body of `Profile/SaveExperiences`: the whole list. */
export interface ProfileExperiencesInput {
  items: ProfileExperience[]
}

/** One education row as `Profile/SaveEducation` takes it. */
export type ProfileEducationInputItem = Omit<ProfileEducation, 'educationLevelName'>

/** The JSON body of `Profile/SaveEducation`: the whole list. */
export interface ProfileEducationInput {
  items: ProfileEducationInputItem[]
}

/** The JSON body of `Profile/SaveCertifications`: the whole list. */
export interface ProfileCertificationsInput {
  items: ProfileCertification[]
}

/** The JSON body of `Profile/SaveSkills`: the chosen ids of the fixed list. */
export interface ProfileSkillsInput {
  skillIds: number[]
}

/** The JSON body of `Profile/SaveLanguages`: the whole list. */
export interface ProfileLanguagesInput {
  items: { name: string; levelId: number }[]
}

/** The JSON body of `Profile/SaveBadges`: the Show choice of each badge the profile answered. */
export interface ProfileBadgesInput {
  items: { kind: number; sourceId: number; isShown: boolean }[]
}
//#endregion

//#region Form values
/** The sections of My Profile that have their own Edit form. */
export type ProfileSectionKey = 'summary' | 'experience' | 'education' | 'certifications' | 'skills' | 'languages' | 'badges'

/** The Summary form. */
export interface ProfileSummaryFormValues {
  headline: string
  about: string
}

/** One row of the Experience form; the dates are `yyyy-MM-dd` of the date picker (only the month is kept), `endMonth` '' = current. */
export interface ExperienceFormValues {
  title: string
  organization: string
  location: string
  startMonth: string
  endMonth: string
  description: string
}

/** The Experience form. */
export interface ProfileExperiencesFormValues {
  items: ExperienceFormValues[]
}

/** One row of the Education form; the ids and years as select values ('' = none). */
export interface EducationFormValues {
  school: string
  qualification: string
  field: string
  educationLevelId: string
  startYear: string
  endYear: string
}

/** The Education form. */
export interface ProfileEducationFormValues {
  items: EducationFormValues[]
}

/** One row of the Certifications form; the dates as `yyyy-MM-dd` ('' = none, only the month is kept). */
export interface CertificationFormValues {
  name: string
  issuer: string
  issuedMonth: string
  expiresMonth: string
  link: string
  description: string
}

/** The Certifications form. */
export interface ProfileCertificationsFormValues {
  items: CertificationFormValues[]
}

/** The Skills form: the chosen ids as select values. */
export interface ProfileSkillsFormValues {
  skillIds: string[]
}

/** One row of the Languages form. */
export interface LanguageFormValues {
  name: string
  levelId: string
}

/** The Languages form. */
export interface ProfileLanguagesFormValues {
  items: LanguageFormValues[]
}

/** One badge of the Verified Badges form (its label shown beside the Show switch). */
export interface BadgeFormValues {
  kind: number
  sourceId: number
  label: string
  isShown: boolean
}

/** The Verified Badges form. */
export interface ProfileBadgesFormValues {
  items: BadgeFormValues[]
}
//#endregion

//#region Views
/** One row of a read-only section list: a key for React, the main line, the second line and the plain text below. */
export interface ProfileItemView {
  key: string
  title: string
  subtitle: string
  period: string
  text: string
}
//#endregion
