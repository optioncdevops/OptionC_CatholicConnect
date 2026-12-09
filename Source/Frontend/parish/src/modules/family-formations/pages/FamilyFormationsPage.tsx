import { useMemo, useState } from 'react'
import { Ban, Check, Eye, Plus, XCircle } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelFamilyFormation, useFamilyFormationList } from '../hooks/useFamilyFormations'
import type { FamilyFormationRow } from '../types/FamilyFormation.types'
import { FAMILY_FORMATION_BOXES, FAMILY_FORMATION_STATUS_FILTERS, familyFormationStatusTone, toFamilyFormationQuery, type FamilyFormationTab } from '../utils/familyFormationUtils'
import { FamilyFormationDecisionDialog } from './partials/FamilyFormationDecisionDialog'
import { FamilyFormationDetailsDialog } from './partials/FamilyFormationDetailsDialog'
import { NewFamilyFormationDialog } from './partials/NewFamilyFormationDialog'

const PAGE_TITLE = 'Family Formations'

/** The tabs of the page. */
const TABS: { key: FamilyFormationTab; id: string; label: string }[] = [
  { key: 'requests', id: 'tabFamilyFormationRequests', label: 'Requests' },
  { key: 'history', id: 'tabFamilyFormationHistory', label: 'History' },
]

/**
 * Family Formations (`/family-formations`, feature 308, phase 16 step F): two adult members of different families form a new family without duplicating
 * their records. Parish staff ask (no member consent, F23); the new family belongs to the parish of one of them (F24); the partner parish approves first
 * when needed, then the parish of the new family approves and the family is created (a leaving head whose family keeps members must be changed first,
 * F25). The Requests tab lists the requests awaiting the parish or involving it; the History tab lists the completed formations (F26). Both are paged,
 * searched and sorted on the server; the API checks the parish, the turn and the members again.
 */
export default function FamilyFormationsPage() {
  //#region Hooks
  const access = useFeatureAccess('/family-formations')
  const cancel = useCancelFamilyFormation()
  //#endregion

  //#region States
  const [tab, setTab] = useState<FamilyFormationTab>('requests')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [boxFilter, setBoxFilter] = useState('1')
  const [statusFilter, setStatusFilter] = useState('')
  const [newOpen, setNewOpen] = useState(false)
  const [target, setTarget] = useState<{ item: FamilyFormationRow; approve: boolean } | null>(null)
  const [detailsOf, setDetailsOf] = useState<FamilyFormationRow | null>(null)
  const [toCancel, setToCancel] = useState<FamilyFormationRow | null>(null)
  const { data, isLoading, isFetching, error } = useFamilyFormationList(toFamilyFormationQuery(state, tab, boxFilter, statusFilter))
  const history = tab === 'history'
  //#endregion

  //#region Handlers
  const openTab = (key: FamilyFormationTab) => {
    setTab(key)
    setState(INITIAL_TABLE_STATE)
  }

  const selectBox = (value: string | null) => {
    setBoxFilter(value ?? '1')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const selectStatus = (value: string | null) => {
    setStatusFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmCancel = () => {
    if (!toCancel) return
    cancel.mutate({ id: toCancel.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToCancel(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToCancel(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyFormationRow>[]>(() => [
    { id: 'code', header: 'Formation Ref', accessorKey: 'code' },
    { id: 'familyName', header: 'New Family', accessorFn: (row) => (row.newFamilyCode ? `${row.familyName} (${row.newFamilyCode})` : row.familyName) },
    { id: 'firstMemberName', header: 'First Member', accessorFn: (row) => `${row.firstMemberName} · ${row.firstPreviousFamilyName} · ${row.firstPreviousParishName}`, enableSorting: false },
    { id: 'secondMemberName', header: 'Second Member', accessorFn: (row) => `${row.secondMemberName} · ${row.secondPreviousFamilyName} · ${row.secondPreviousParishName}`, enableSorting: false },
    { id: 'destinationParishName', header: 'Parish Of The New Family', accessorFn: (row) => `${row.destinationParishName} (${row.destinationDioceseName})`, enableSorting: false },
    history
      ? { id: 'effectiveOn', header: 'Effective Date', accessorFn: (row) => formatDate(row.effectiveOn) }
      : { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
    { id: 'statusName', header: 'Status', accessorKey: 'statusName', cell: ({ row }) => <Badge tone={familyFormationStatusTone(row.original.status)} dot>{row.original.statusName}</Badge> },
    { id: 'approvals', header: 'Approved By', accessorFn: (row) => [row.partnerDecidedByName, row.destinationDecidedByName].filter(Boolean).join(', ') || '-', enableSorting: false },
    actionsColumn<FamilyFormationRow>((row) => [
      { key: 'details', id: 'menuItemFamilyFormationDetails', label: 'Details', icon: <Icon as={Eye} />, onSelect: () => { setDetailsOf(row) } },
      ...(access.canWrite && row.isMyTurn
        ? [
            { key: 'approve', id: 'menuItemApproveFamilyFormation', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setTarget({ item: row, approve: true }) } },
            { key: 'reject', id: 'menuItemRejectFamilyFormation', label: 'Reject', icon: <Icon as={XCircle} />, tone: 'danger' as const, onSelect: () => { setTarget({ item: row, approve: false }) } },
          ]
        : []),
      ...(access.canWrite && row.canCancel
        ? [{ key: 'cancel', id: 'menuItemCancelFamilyFormation', label: 'Cancel Request', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(row) } }]
        : []),
    ]),
  ], [access.canWrite, history])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Two adult members of different families form a new family; the parishes involved approve it."
        actions={
          <Show when={access.canWrite}>
            <Button id="btnNewFamilyFormation" startIcon={<Icon as={Plus} />} onClick={() => { setNewOpen(true) }}>New Request</Button>
          </Show>
        }
      />
      <Tabs id="tabsFamilyFormations" items={TABS} value={tab} onChange={openTab} />
      <Show when={!history}>
        <FilterBar>
          <Select id="filterFamilyFormationBox" label="Requests" value={boxFilter} options={FAMILY_FORMATION_BOXES} onChange={selectBox} clearable={false} searchable={false} />
          <Select id="filterFamilyFormationStatus" label="Filter By Status" placeholder="All statuses" value={statusFilter} options={FAMILY_FORMATION_STATUS_FILTERS} onChange={selectStatus} />
        </FilterBar>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={history ? 'tblFamilyFormationHistory' : 'tblFamilyFormations'}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={history ? 'family-formation-history' : 'family-formations'}
        emptyTitle={history ? 'No Completed Formations' : 'No Formation Requests'}
        emptyDescription={history ? 'Completed formations involving this parish appear here.' : 'Start one with New Request, or choose All Requests.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <NewFamilyFormationDialog open={newOpen} pageTitle={PAGE_TITLE} onClose={() => { setNewOpen(false) }} />
      <FamilyFormationDecisionDialog target={target} pageTitle={PAGE_TITLE} onClose={() => { setTarget(null) }} />
      <FamilyFormationDetailsDialog item={detailsOf} pageTitle={PAGE_TITLE} onClose={() => { setDetailsOf(null) }} />
      <ConfirmDialog
        id="dlgCancelFamilyFormation"
        open={toCancel !== null}
        title="Cancel Request"
        message={toCancel ? `The family formation request ${toCancel.code} for ${toCancel.familyName} will be canceled.` : ''}
        confirmLabel="Cancel Request"
        tone="danger"
        loading={cancel.isPending}
        onConfirm={confirmCancel}
        onCancel={() => { setToCancel(null) }}
      />
    </Stack>
  )
  //#endregion
}
