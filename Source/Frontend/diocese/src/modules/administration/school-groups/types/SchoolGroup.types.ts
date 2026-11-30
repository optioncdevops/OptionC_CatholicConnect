/**
 * Types of the School Group pages. The data comes from the legacy OptionC Diocese API through the Diocese API's forwarder; inside
 * `resultData` the legacy API sends its XML turned into JSON (PascalCase, every value text, a one-item list as the item itself; see
 * Doc/Migration/OptionCDioceseApi/Inventory/D_directory_groups_dashboard.md). The `Legacy*` types describe that answer.
 */

/** One legacy group of the list. */
export interface LegacySchoolGroup {
  ID: string
  Name?: string
  SchoolCount?: string
}

/** The legacy `SchoolGroup/GetSchoolGroupListPage` answer (`null` or `[]` when the diocese has no group). */
export interface LegacySchoolGroupList {
  SchoolGroups?: { SchoolGroup?: LegacySchoolGroup | LegacySchoolGroup[] }
}

/** One legacy option of the school or member lists (`Display` is missing for a school without a city or a user without a name). */
export interface LegacySelectOption {
  Value?: string
  Display?: string
  IsSelected?: string
}

/** The legacy `SchoolGroup/GetSchoolGroupDetailsPage` answer: the group (missing for a new group or one of another diocese) and the two option lists. */
export interface LegacySchoolGroupDetails {
  SchoolGroup?: { ID?: string; Name?: string }
  Schools?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
  Members?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
}

/** A group as the list shows it. */
export interface SchoolGroup {
  id: number
  name: string
  schoolCount: number
}

/** An option of the school or member select. */
export interface SchoolGroupOption {
  value: string
  label: string
}

/** The form values: the name and the chosen school and member (site login) ids as text. */
export interface SchoolGroupFormValues {
  name: string
  schools: string[]
  members: string[]
}

/** The add and edit page: the group's own values (empty for a new one), the options, and whether the group was found. */
export interface SchoolGroupDetails {
  found: boolean
  values: SchoolGroupFormValues
  schoolOptions: SchoolGroupOption[]
  memberOptions: SchoolGroupOption[]
}

/** The body of a legacy save (`SaveSchoolGroupRequest`): the ids travel as text. */
export interface SchoolGroupInput {
  schoolGroupId: number
  name: string
  schools: string[]
  members: string[]
}
