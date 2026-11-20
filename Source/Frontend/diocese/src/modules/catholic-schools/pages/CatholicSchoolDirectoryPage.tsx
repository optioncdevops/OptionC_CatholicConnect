import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Tabs } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useDirectoryContacts, useDirectorySchools } from '../hooks/useCatholicSchools'
import type { DirectoryContact, DirectoryKind } from '../types/CatholicSchool.types'
import { toSchoolSelectOptions } from '../utils/catholicSchoolUtils'
import { DIRECTORY_KINDS, isDirectoryKind } from '../validators/CatholicSchool.validator'

const PAGE_TITLE = 'Catholic School Directory'

/** The tabs of the four directory kinds. */
const KIND_TABS = DIRECTORY_KINDS.map((item) => ({ key: item.kind, id: `tab${item.label}`, label: item.label }))

/**
 * The staff, parents, students or alumni of one Catholic school from the legacy school system (legacy `/catholic-school-directory`;
 * menu "Catholic Schools" > "Catholic School Directory", feature 48). Nothing is loaded until a school is chosen. The legacy API sends a
 * school's whole directory of one kind, so the table pages and searches in the browser.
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
      <FilterBar>
        <Select id="ddlSchool" label="School" placeholder="Select school" searchable options={toSchoolSelectOptions(schools.data ?? [])} value={schoolValue} onChange={setSchoolValue} loading={schools.isLoading} />
      </FilterBar>
      <Tabs id="tabsDirectoryKind" items={KIND_TABS} value={kind} onChange={handleKindChange} />
      {schoolId === undefined ? (
        <EmptyState title="Select A School" description="Choose a school to see its directory." />
      ) : (
        <DataTable
          id="tblDirectoryContacts"
          columns={columns}
          data={contacts.data ?? []}
          getRowId={(row) => row.key}
          loading={contacts.isLoading || contacts.isFetching}
          searchPlaceholder="Search by name, phone, email or address..."
          exportFileName={`catholic-school-directory-${kind}`}
          emptyTitle="No Records Found"
          emptyDescription="The school system lists nobody of this kind at this school."
        />
      )}
    </Stack>
  )
  //#endregion
}
