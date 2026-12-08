import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region Filters
/** An item of a fixed list of the filters (`{ id, name }`). */
export interface TalentLookup {
  id: number
  name: string
}

/** One of the own places of a Parish Poster (`kind` 1 Diocese, 2 Deanery (vicariate), 3 Parish). */
export interface TalentOwnPlace {
  kind: number
  id: number
  name: string
}

/**
 * `Talent/GetTalentFilters` (PHASE.md JP7 section 3): `anyPlace` true for a Diocese or Organization Poster (any live place, searched through
 * `Job/GetAudiencePlaces`), false for a Parish Poster (its own three places in `ownPlaces`); the skills, employment types and workplace types to filter by.
 */
export interface TalentFilterOptions {
  anyPlace: boolean
  ownPlaces: TalentOwnPlace[]
  skills: TalentLookup[]
  employmentTypes: TalentLookup[]
  workplaceTypes: TalentLookup[]
}

/** A place as `Job/GetAudiencePlaces` sends it (`placeKind` 1 to 3; `parentName` the diocese of a deanery, "deanery, diocese" of a parish). */
export interface TalentPlaceOption {
  placeKind: number
  placeId: number
  name: string
  parentName: string | null
}

/** The query of `Job/GetAudiencePlaces`: one kind, a name search, the first page. */
export interface TalentPlaceQuery {
  placeKind: number
  search?: string
  pageNumber: number
  pageSize: number
}

/** The chosen place of the Where filter (kind, id and the name shown while another search is listed). */
export interface TalentPlaceChoice {
  kind: number
  id: number
  name: string
}

/**
 * The filters of Talent Search beside the table state: the place type of the picker (`''` none), the chosen place (null = anywhere in the reach), the
 * skills, employment types and workplace types as id texts, and the sort ("1" best match, "2" recently updated, "3" name).
 */
export interface TalentFilters {
  placeKind: string
  place: TalentPlaceChoice | null
  skillIds: string[]
  employmentTypeIds: string[]
  workplaceTypeIds: string[]
  sortBy: string
}
//#endregion

//#region Search
/**
 * The query of `Talent/SearchTalent` (`TalentQueryDTO`, D7-4): the keywords, the place (both or neither), up to 5 skills, 6 employment types and
 * 3 workplace types (each list sent as the same name repeated), the paging (page size up to 50) and `sortBy` "1" to "3".
 */
export interface TalentQuery {
  search?: string
  placeKind?: number
  placeId?: number
  skillIds?: number[]
  employmentTypeIds?: number[]
  workplaceTypeIds?: number[]
  pageNumber: number
  pageSize: number
  sortBy: string
}

/**
 * A row of Talent Search (`TalentRowResult`, D7-4): the person's account id, names, headline, the most specific home place, `reach` 1 Lives Here or
 * 2 Would Work Here, the count of chosen skills matched, up to 5 skill names (the matched first), the wanted types, the Verified badges shown, when the
 * profile was last updated (a UTC instant) and the unit's Pending invitations to the person.
 */
export interface TalentRow {
  id: number
  firstName: string
  lastName: string
  headline: string | null
  placeName: string | null
  reach: number
  matchedSkills: number
  skills: string[]
  employmentTypeNames: string[]
  workplaceTypeNames: string[]
  verifiedCount: number
  profileUpdatedAt: string | null
  invitedCount: number
}
//#endregion

//#region Profile
/** One experience of the profile (`startMonth`, `endMonth` as `yyyy-MM-dd`). */
export interface SnapshotExperience {
  title: string | null
  organization: string | null
  location: string | null
  startMonth: string | null
  endMonth: string | null
  description: string | null
}

/** One education row of the profile. */
export interface SnapshotEducation {
  school: string | null
  qualification: string | null
  field: string | null
  educationLevel: string | null
  startYear: number | null
  endYear: number | null
}

/** One certification of the profile. */
export interface SnapshotCertification {
  name: string | null
  issuer: string | null
  issuedMonth: string | null
  expiresMonth: string | null
  link: string | null
  description: string | null
}

/** One language of the profile. */
export interface SnapshotLanguage {
  name: string | null
  level: string | null
}

/** One badge the person chose to show. */
export interface SnapshotBadge {
  kind: number | null
  label: string | null
}

/** A skill of the profile (`{ name }`, the `FOR JSON PATH` shape). */
export interface SnapshotSkill {
  name: string | null
}

/** The live profile of a person in reach (D7-5): the keys of the JP4 snapshot (script 723) **without** the e-mail. */
export interface TalentProfileSnapshot {
  firstName: string | null
  lastName: string | null
  dioceseName: string | null
  vicariateName: string | null
  parishName: string | null
  organizationName: string | null
  headline: string | null
  about: string | null
  experiences: SnapshotExperience[] | null
  education: SnapshotEducation[] | null
  certifications: SnapshotCertification[] | null
  skills: SnapshotSkill[] | null
  languages: SnapshotLanguage[] | null
  badges: SnapshotBadge[] | null
}

/** A Place I Would Work (`kind` 1 Diocese, 2 Deanery, 3 Parish; `parentName` as the place picker). */
export interface TalentWantedPlace {
  kind: number
  name: string
  parentName: string | null
}

/** What the person wants (D7-5). */
export interface TalentPreferences {
  employmentTypes: string[]
  workplaceTypes: string[]
  places: TalentWantedPlace[]
}

/** An invitation of the unit to the person (`status` the shown status 1 Pending to 5 Closed, as Sent Invitations; `sentAt` a UTC instant). */
export interface TalentInvitation {
  id: number
  jobId: number
  jobTitle: string
  status: number
  sentAt: string
}

/** `Talent/GetTalentProfile` (D7-5): the person in reach, the live profile without the e-mail, what they want and the unit's invitations to them. */
export interface TalentProfile {
  id: number
  reach: number
  profileUpdatedAt: string | null
  profile: TalentProfileSnapshot | null
  preferences: TalentPreferences | null
  invitations: TalentInvitation[]
}
//#endregion

//#region Invite
/** The query of `Talent/GetInviteJobs` (`InviteJobQueryDTO`): the person, a title search and the paging (page size up to 50). */
export interface InviteJobQuery {
  seekerId: number
  search?: string
  pageNumber: number
  pageSize: number
}

/** An Open job of the unit in the invite form: `canInvite` and `reason` 0 can invite, 1 already invited, 2 already applied, 3 cannot see this job,
 * 4 shown only to chosen groups (JP8). */
export interface InviteJob {
  jobId: number
  title: string
  hiringName: string
  closingDate: string | null
  canInvite: boolean
  reason: number
}

/** `Talent/GetInviteJobs`: the person's name and one page of the unit's Open jobs (title A to Z). */
export interface InviteJobsAnswer {
  seekerName: string
  page: PagedResult<InviteJob>
}

/** `InvitationDTO` (D7-6): the person, the job and the optional note (up to 500 characters, plain text). */
export interface InvitationInput {
  seekerId: number
  jobId: number
  message: string | null
}

/** The Invite To Apply form: the job id as text and the note. */
export interface InviteFormValues {
  jobId: string
  message: string
}

/** The `{ id }` answer of an insert (201). */
export interface NewIdAnswer {
  id: number
}
//#endregion

//#region Sent
/**
 * The query of `Talent/GetSentInvitations` (`SentInvitationQueryDTO`, D7-12): the job (none = all), the shown status 1 to 5 (none = all), the name
 * search, the paging (page size up to 50) and `sortBy` "1" newest, "2" oldest, "3" name.
 */
export interface SentInvitationQuery {
  jobId?: number
  status?: number
  search?: string
  pageNumber: number
  pageSize: number
  sortBy: string
}

/** A row of Sent Invitations (`SentInvitationResult`, D7-12): `status` 1 Pending, 2 Applied, 3 Not Interested, 4 Withdrawn, 5 Closed; times are UTC instants. */
export interface SentInvitationRow {
  id: number
  jobId: number
  jobTitle: string
  seekerId: number
  seekerName: string
  sentAt: string
  sentByName: string | null
  status: number
  answeredAt: string | null
  canWithdraw: boolean
}

/** The filters of Sent Invitations beside the table state: the job and status as id texts (`''` all) and the sort. */
export interface SentInvitationFilters {
  jobId: string
  status: string
  sortBy: string
}

/** A job of the unit as the job picker lists it (`Job/GetMyJobs` rows). */
export interface TalentJobOption {
  id: number
  title: string
}

/** The query of the job picker: a title search over the unit's jobs. */
export type TalentJobQuery = PageQuery
//#endregion
