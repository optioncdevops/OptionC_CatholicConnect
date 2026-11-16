import { useMemo, useState } from 'react'
import { Eye } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/form'
import { Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon, PrimaryCard } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useRegistrations } from '../../hooks/useRegistrations'
import type { RegistrationKind, RegistrationRow } from '../../types/Registration.types'
import { REGISTRATION_STATUS_OPTIONS, registrationStatus, toRegistrationQuery } from '../../utils/registrationUtils'
import { RegistrationViewDialog } from './RegistrationViewDialog'

export interface RegistrationsTableProps {
  /** 1 the Family Requests tab, 2 the Member Requests tab. */
  kind: RegistrationKind
  /** True when the signed-in role may approve and reject (Read/Write on Registrations). */
  canWrite: boolean
  pageTitle: string
}

/**
 * The Family Requests and Member Requests tabs of Registrations (legacy tabs of `registers`): the online registrations of the parish, waiting ones first by
 * default filter, paged, searched (prefix of the name or the e-mail) and sorted (`name`, `submittedAt`) on the server. View opens the registration with its people
 * and, while it waits, the Approve and Reject actions for a Read/Write role.
 */
export function RegistrationsTable({ kind, canWrite, pageTitle }: RegistrationsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>('1')
  const [viewId, setViewId] = useState<number>()
  const { data, isLoading, isFetching, error } = useRegistrations(toRegistrationQuery(state, kind, status))
  //#endregion

  //#region Handlers
  const changeStatus = (value: string | null) => { setStatus(value); setState((current) => ({ ...current, pageIndex: 0 })) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<RegistrationRow>[]>(() => [
    { id: 'name', header: kind === 1 ? 'Family Name' : 'Member Name', accessorKey: 'name' },
    ...(kind === 1 ? [{ id: 'headName', header: 'Head Of The Family', accessorFn: (row: RegistrationRow) => row.headName ?? '-', enableSorting: false }] : []),
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    { id: 'homePhone', header: kind === 1 ? 'Home Phone' : 'Mobile Number', accessorFn: (row) => row.homePhone ?? '-', enableSorting: false },
    ...(kind === 1 ? [{ id: 'memberCount', header: 'Members', accessorKey: 'memberCount', enableSorting: false }] : []),
    { id: 'submittedAt', header: 'Registration Date', accessorFn: (row) => formatDateTime(row.submittedAt) },
    {
      id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => registrationStatus(row.status).label,
      cell: ({ row }) => <Badge tone={registrationStatus(row.original.status).tone}>{registrationStatus(row.original.status).label}</Badge>,
    },
    { id: 'familyCode', header: 'Family Id', accessorFn: (row) => row.familyCode ?? '-', enableSorting: false },
    actionsColumn<RegistrationRow>((row) => [
      { key: 'view', id: kind === 1 ? 'menuItemViewFamilyRegistration' : 'menuItemViewMemberRegistration', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(row.id) } },
    ]),
  ], [kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard>
        <Grid cols={3}>
          <Select id={kind === 1 ? 'filterFamilyRegistrationStatus' : 'filterMemberRegistrationStatus'} label="Status" placeholder="Select status" options={REGISTRATION_STATUS_OPTIONS} value={status} onChange={changeStatus} />
        </Grid>
      </PrimaryCard>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={kind === 1 ? 'tblFamilyRegistrations' : 'tblMemberRegistrations'}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or email"
        exportFileName={kind === 1 ? 'family-requests' : 'member-requests'}
        emptyTitle="No Registrations Found"
        emptyDescription="Try a different search or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={viewId !== undefined}>
        <RegistrationViewDialog id={viewId} canWrite={canWrite} pageTitle={pageTitle} onClose={() => { setViewId(undefined) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
