import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useSacramentApplications } from '../../hooks/useSacramentApplications'
import type { SacramentApplicationRow } from '../../types/Registration.types'
import {
  SACRAMENT_APPLICATION_KIND_OPTIONS, SACRAMENT_APPLICATION_STATUS_OPTIONS, sacramentApplicationKindLabel, sacramentApplicationStatus, toSacramentApplicationQuery,
} from '../../utils/registrationUtils'
import { SacramentApplicationDecisionDialog } from './SacramentApplicationDecisionDialog'
import type { SacramentDecision } from './SacramentDecisionDialog'

export interface SacramentApplicationsTableProps {
  /** True when the signed-in role may approve and reject (Read/Write on New Registrations). */
  canWrite: boolean
  pageTitle: string
}

/**
 * The Sacrament Applications tab of New Registrations (script 902): the applications of the Heads of Family for Baptism, First Holy Communion or Confirmation
 * of a family member, newest first, paged and searched on the server, filtered by sacrament and status (the pending ones by default). A Read/Write role approves or rejects a pending
 * application; the head is told the decision in a notification. Recorded shows whether the sacrament is in a register by now.
 */
export function SacramentApplicationsTable({ canWrite, pageTitle }: SacramentApplicationsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [kind, setKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>('1')
  const [toDecide, setToDecide] = useState<{ application: SacramentApplicationRow; decision: SacramentDecision } | null>(null)
  const { data, isLoading, isFetching, error } = useSacramentApplications(toSacramentApplicationQuery(state, kind, status))
  //#endregion

  //#region Handlers
  const firstPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }
  const changeKind = (value: string | null) => { setKind(value); firstPage() }
  const changeStatus = (value: string | null) => { setStatus(value); firstPage() }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SacramentApplicationRow>[]>(() => [
    { id: 'kind', header: 'Sacrament', accessorFn: (row) => sacramentApplicationKindLabel(row.kind), enableSorting: false },
    { id: 'memberName', header: 'Member', accessorKey: 'memberName', enableSorting: false },
    { id: 'familyName', header: 'Family', accessorFn: (row) => (row.familyCode ? `${row.familyName} (${row.familyCode})` : row.familyName), enableSorting: false },
    { id: 'preferredDate', header: 'Preferred Date', accessorFn: (row) => formatDate(row.preferredDate), enableSorting: false },
    { id: 'notes', header: 'Notes', accessorFn: (row) => row.notes ?? '', enableSorting: false },
    { id: 'requestedByName', header: 'Applied By', accessorFn: (row) => row.requestedByName ?? '-', enableSorting: false },
    { id: 'requestedAt', header: 'Applied On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
    {
      id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => sacramentApplicationStatus(row.status).label,
      cell: ({ row }) => <Badge tone={sacramentApplicationStatus(row.original.status).tone}>{sacramentApplicationStatus(row.original.status).label}</Badge>,
    },
    { id: 'isReceived', header: 'Recorded', accessorFn: (row) => (row.isReceived ? 'Yes' : 'No'), enableSorting: false },
    { id: 'decisionNote', header: 'Decision Note', accessorFn: (row) => row.decisionNote ?? '', enableSorting: false },
    actionsColumn<SacramentApplicationRow>((row) => (canWrite && row.status === 1
      ? [
        { key: 'approve', id: 'menuItemApproveSacramentApplication', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setToDecide({ application: row, decision: 'approve' }) } },
        { key: 'reject', id: 'menuItemRejectSacramentApplication', label: 'Reject', icon: <Icon as={X} />, tone: 'danger' as const, onSelect: () => { setToDecide({ application: row, decision: 'reject' }) } },
      ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        embedded
        id="tblSacramentApplications"
        filters={
          <>
          <Select id="filterSacramentApplicationKind" label="Sacrament" placeholder="Select sacrament" options={SACRAMENT_APPLICATION_KIND_OPTIONS} value={kind} onChange={changeKind} />
          <Select id="filterSacramentApplicationStatus" label="Status" placeholder="Select status" options={SACRAMENT_APPLICATION_STATUS_OPTIONS} value={status} onChange={changeStatus} />
          </>
        }
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="sacrament-applications"
        emptyTitle="No Applications Found"
        emptyDescription="Try a different search, sacrament or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SacramentApplicationDecisionDialog application={toDecide?.application ?? null} decision={toDecide?.decision ?? 'approve'} pageTitle={pageTitle} onClose={() => { setToDecide(null) }} />
    </Stack>
  )
  //#endregion
}
