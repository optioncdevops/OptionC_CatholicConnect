import { useMemo, useState, type ReactNode } from 'react'
import { GraduationCap, Landmark, UserRound, Users } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, ButtonNavbar, EmptyState, Icon } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useDirectoryContacts, useDirectorySchools } from '../hooks/useCatholicSchools'
import type { DirectoryContact, DirectoryKind } from '../types/CatholicSchool.types'
import { toSchoolSelectOptions } from '../utils/catholicSchoolUtils'
import { DIRECTORY_KINDS, isDirectoryKind } from '../validators/CatholicSchool.validator'

const PAGE_TITLE = 'Catholic School Directory'

/** The icon of each directory kind (chosen here, in code). */
const KIND_ICONS: Record<DirectoryKind, ReactNode> = {
  'school-staff': <Icon as={UserRound} />,
  parents: <Icon as={Users} />,
  students: <Icon as={GraduationCap} />,
  'school-alumni': <Icon as={Landmark} />,
}

/** The buttons of the four directory kinds. */
const KIND_TABS = DIRECTORY_KINDS.map((item) => ({ key: item.kind, id: `tab${item.label}`, label: item.label, icon: KIND_ICONS[item.kind] }))

/**
 * The staff, parents, students or alumni of one Catholic school from the legacy school system (legacy `/catholic-school-directory`;
 * menu "Catholic Schools" > "Catholic School Directory", feature 48). One page panel: the school select, then the four kind tabs, then the
 * table. Nothing is loaded until a school is chosen. Every school and kind is its own query and gets a fresh table, so the search, page and
 * sort of one tab never hide the rows of the next. The legacy API sends a school's whole directory of one kind, so the table pages and
 * searches in the browser.
 */
export default function CatholicSchoolDirectoryPage() {
  //#region Hooks
  const schools = useDirectorySchools()
  //#endregion

  //#region States
  const [schoolValue, setSchoolValue] = useState<string | null>(null)
  const [kind, setKind] = useState<DirectoryKind>('school-staff')
  //#endregion

  //#region Functions
  const schoolId = toPositiveInt(schoolValue)
  const contacts = useDirectoryContacts(schoolId, kind)
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string) => {
    if (isDirectoryKind(value)) setKind(value)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryContact>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'role', header: 'Role', accessorKey: 'role' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'address', header: 'Address', accessorKey: 'address', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  const error = schools.error ?? contacts.error
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PagePanel>
        <FilterBar>
          <Select id="ddlSchool" label="School" placeholder="Select school" searchable options={toSchoolSelectOptions(schools.data ?? [])} value={schoolValue} onChange={setSchoolValue} loading={schools.isLoading} />
        </FilterBar>
        <ButtonNavbar id="navDirectoryKind" ariaLabel="Choose Directory Kind" items={KIND_TABS} value={kind} onChange={handleKindChange} />
        <Stack gap={4}>
          {schoolId === undefined ? (
            <EmptyState title="Select A School" description="Choose a school to see its directory." />
          ) : (
            <DataTable
              key={`${String(schoolId)}-${kind}`}
              id="tblDirectoryContacts"
              level="secondary"
              columns={columns}
              data={contacts.data ?? []}
              getRowId={(row) => row.key}
              loading={contacts.isLoading || contacts.isFetching}
              exportFileName={`catholic-school-directory-${kind}`}
              emptyTitle="No Records Found"
              emptyDescription="The school system lists nobody of this kind at this school."
            />
          )}
        </Stack>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
