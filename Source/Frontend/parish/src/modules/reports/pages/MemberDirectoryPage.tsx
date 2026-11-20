import { useMemo, useState } from 'react'
import { Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDirectory } from '../hooks/useReports'
import type { DirectoryEntry, DirectoryType } from '../types/Report.types'
import { DIRECTORY_TYPE_OPTIONS, REPORT_PATHS, directoryTitle, genderText, maritalStatusText, statusText, toDirectoryFilter, toDirectoryQuery, toDirectoryType } from '../utils/reportUtils'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Member Directories'

/**
 * Member Directories (legacy `member-directories` and its six pages, feature 76; P77): one page with a directory select (Active Members, Inactive Members,
 * Religious Men, Religious Women, Clergy, Families); the columns follow the type; a family opens its members (`/directory-family`, the legacy listed any
 * parish's family by id). Paged, searched and sorted on the server (`name`, `code`, `familyName`, `position`, `registeredOn`), with Print and Export To Excel.
 */
export default function MemberDirectoryPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [type, setType] = useState<DirectoryType>(1)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useDirectory(toDirectoryQuery(type, state))
  //#endregion

  //#region Handlers
  const changeType = (value: string) => {
    setType(toDirectoryType(value))
    setState(INITIAL_TABLE_STATE)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DirectoryEntry>[]>(() => {
    const status: ColumnDef<DirectoryEntry> = { id: 'status', header: 'Status', accessorFn: (row) => statusText(row.isActive), enableSorting: false, cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{statusText(row.original.isActive)}</Badge> }
    if (type === 3 || type === 4)
      return [
        { id: 'name', header: 'Name', accessorKey: 'name' },
        { id: 'position', header: 'Position', accessorFn: (row) => row.position ?? '' },
        { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '', enableSorting: false },
        { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '', enableSorting: false },
        { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth), enableSorting: false },
      ]
    if (type === 5)
      return [
        { id: 'name', header: 'Name', accessorKey: 'name' },
        { id: 'position', header: 'Position', accessorFn: (row) => row.position ?? '' },
        { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '', enableSorting: false },
        { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '', enableSorting: false },
      ]
    if (type === 6)
      return [
        { id: 'code', header: 'Id', accessorFn: (row) => row.code ?? '' },
        { id: 'name', header: 'Family Name', accessorKey: 'name' },
        { id: 'headName', header: 'Head Of Family', accessorFn: (row) => row.headName ?? '', enableSorting: false },
        { id: 'memberCount', header: 'Total Members', accessorFn: (row) => intToText(row.memberCount), enableSorting: false },
        { id: 'mobile', header: 'Home Phone', accessorFn: (row) => row.mobile ?? '', enableSorting: false },
        { id: 'registeredOn', header: 'Registered Date', accessorFn: (row) => formatDate(row.registeredOn) },
        status,
        actionsColumn<DirectoryEntry>((row) => [
          { key: 'members', id: 'menuItemViewFamilyMembers', label: 'View Members', icon: <Icon as={Users} />, onSelect: () => { void navigate(REPORT_PATHS.directoryFamily, { state: { id: row.id } }) } },
        ]),
      ]
    return [
      { id: 'code', header: 'Id', accessorFn: (row) => row.code ?? '' },
      { id: 'name', header: 'Member Name', accessorKey: 'name' },
      { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName ?? '' },
      { id: 'gender', header: 'Gender', accessorFn: (row) => genderText(row.gender), enableSorting: false },
      { id: 'maritalStatus', header: 'Marital Status', accessorFn: (row) => maritalStatusText(row.maritalStatus), enableSorting: false },
      { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '', enableSorting: false },
      { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '', enableSorting: false },
      { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth), enableSorting: false },
      status,
    ]
  }, [type, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <FilterBar>
        <Select id="ddlDirectoryType" label="Directory" value={intToText(type)} options={[...DIRECTORY_TYPE_OPTIONS]} searchable={false} clearable={false} onChange={(value) => { changeType((value ?? '')) }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMemberDirectory"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder={type === 6 ? 'Search by family name or id' : 'Search by name'}
        toolbarActions={<ReportActions request={{ kind: 'directory', filter: toDirectoryFilter(type, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.directory} disabled={!data || data.totalCount === 0} />}
        emptyTitle={`No ${directoryTitle(type)} Found`}
        emptyDescription="Try a different directory or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
