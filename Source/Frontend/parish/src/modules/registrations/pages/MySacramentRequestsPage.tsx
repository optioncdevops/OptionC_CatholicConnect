import { useMemo, useState } from 'react'
import { Eye } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/form'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon, PrimaryCard } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useMySacramentRequests } from '../hooks/useSacramentRequests'
import type { MySacramentRequestRow } from '../types/Registration.types'
import { REGISTER_OPTIONS, STATUS_OPTIONS, registerLabel, requestForLabel, requestStatus, toSacramentRequestQuery } from '../utils/registrationUtils'
import { MyRequestEntryDialog } from './partials/MyRequestEntryDialog'

const PAGE_TITLE = 'My Requests'

/**
 * The signed-in user's own requests for a certificate or a correction of a register entry (`/my-requests`, decision P60; the decision notification links here):
 * newest first, paged and searched (prefix of the entry id) on the server, filtered by register and status. View shows the decision and, for an approved request,
 * the entry as it stands now. No menu right is needed: the API returns the caller's own requests only.
 */
export default function MySacramentRequestsPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [kind, setKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [viewing, setViewing] = useState<MySacramentRequestRow | null>(null)
  const { data, isLoading, isFetching, error } = useMySacramentRequests(toSacramentRequestQuery(state, kind, status))
  //#endregion

  //#region Handlers
  const firstPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }
  const changeKind = (value: string | null) => { setKind(value); firstPage() }
  const changeStatus = (value: string | null) => { setStatus(value); firstPage() }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MySacramentRequestRow>[]>(() => [
    { id: 'kind', header: 'Register', accessorFn: (row) => registerLabel(row.kind), enableSorting: false },
    { id: 'entryCode', header: 'Entry Id', accessorFn: (row) => row.entryCode ?? '-', enableSorting: false },
    { id: 'personName', header: 'Name', accessorFn: (row) => row.personName ?? '-', enableSorting: false },
    { id: 'requestFor', header: 'Request For', accessorFn: (row) => requestForLabel(row.requestFor), enableSorting: false },
    { id: 'requestedAt', header: 'Requested At', accessorFn: (row) => formatDateTime(row.requestedAt) },
    {
      id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => requestStatus(row.status).label,
      cell: ({ row }) => <Badge tone={requestStatus(row.original.status).tone}>{requestStatus(row.original.status).label}</Badge>,
    },
    { id: 'decisionNote', header: 'Decision Note', accessorFn: (row) => row.decisionNote ?? '', enableSorting: false },
    {
      id: 'entryChanged', header: 'Entry Corrected', enableSorting: false, accessorFn: (row) => (row.entryChanged ? 'Yes' : ''),
      cell: ({ row }) => (row.original.entryChanged ? <Badge tone="success">Yes</Badge> : '-'),
    },
    actionsColumn<MySacramentRequestRow>((row) => [
      { key: 'view', id: 'menuItemViewMyRequest', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PrimaryCard>
        <Grid cols={3}>
          <Select id="filterMyRequestRegister" label="Register" placeholder="Select register" options={REGISTER_OPTIONS} value={kind} onChange={changeKind} />
          <Select id="filterMyRequestStatus" label="Status" placeholder="Select status" options={STATUS_OPTIONS} value={status} onChange={changeStatus} />
        </Grid>
      </PrimaryCard>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyRequests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by entry id"
        exportFileName="my-requests"
        emptyTitle="No Requests Found"
        emptyDescription="Requests you send from a register list appear here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <MyRequestEntryDialog request={viewing} onClose={() => { setViewing(null) }} />
    </Stack>
  )
  //#endregion
}
