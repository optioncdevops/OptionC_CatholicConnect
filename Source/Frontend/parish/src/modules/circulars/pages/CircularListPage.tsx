import { useMemo, useState } from 'react'
import { Ban, Eye, Pencil, Plus, RotateCcw, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, MoreFilters, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { CircularStatusBadges } from '../components/CircularStatusBadges'
import { CircularStatusDialog, type CircularStatusTarget } from '../components/CircularStatusDialog'
import { useCircularList, useCircularOptions, useDeleteCircular } from '../hooks/useCircular'
import type { CircularFilters, CircularRow } from '../types/Circular.types'
import {
  CIRCULARS_PATH, INITIAL_CIRCULAR_FILTERS, clearMoreCircularFilters, countMoreCircularFilters, circularAcknowledgmentState, circularStatusName, circularYearOptions, isPublishedCircular, isWithdrawnCircular, lookupOptions, toCircularQuery,
} from '../utils/circularUtils'
import { CIRCULAR_FEATURED_OPTIONS, CIRCULAR_SOURCE_OPTIONS, CIRCULAR_STATUS_OPTIONS } from '../validators/Circular.validator'

const PAGE_TITLE = 'Circulars'

/** The select filters of the grid (the Pending Acknowledgment switch is kept apart). */
type CircularSelectFilter = Exclude<keyof CircularFilters, 'pendingAcknowledgment'>

/**
 * Circulars (`/circulars`, menu feature Circulars under Communication 17): the parish's own circulars (every status for a Read/Write role, the live ones of the user's
 * role otherwise) and the live diocese circulars aimed at this parish and the user's role, shown read only with a "Diocese" badge; paged, searched (prefix of the
 * number or the title) and sorted on the server (`issueDate`, latest first by default, `number`, `title`, `status`), with the Source, Category, Issued By, Year,
 * Status, Language and Featured filters and the Pending Acknowledgment switch. The Acknowledgment column shows this parish's state of a diocese circular that requires
 * it. View opens the circular (its Open Circular saves the file, its Acknowledge acknowledges it); Edit, Withdraw / Republish and Delete only where the API says `isEditable`.
 */
export default function CircularListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CIRCULARS_PATH)
  const options = useCircularOptions()
  const remove = useDeleteCircular()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<CircularFilters>(INITIAL_CIRCULAR_FILTERS)
  const [toDelete, setToDelete] = useState<CircularRow | null>(null)
  const [toToggle, setToToggle] = useState<CircularStatusTarget | null>(null)
  const { data, isLoading, isFetching, error } = useCircularList(toCircularQuery(filters, state))
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const issuers = useMemo(() => lookupOptions(options.data?.issuers ?? []), [options.data])
  const languages = useMemo(() => lookupOptions(options.data?.languages ?? []), [options.data])
  const years = useMemo(() => circularYearOptions(), [])
  //#endregion

  //#region Handlers
  const changeFilter = (key: CircularSelectFilter) => (value: string | null) => {
    setFilters((current) => ({ ...current, [key]: value ?? (key === 'source' ? INITIAL_CIRCULAR_FILTERS.source : '') }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const clearMoreFilters = () => {
    setFilters(clearMoreCircularFilters)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changePending = (checked: boolean) => {
    setFilters((current) => ({ ...current, pendingAcknowledgment: checked }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CircularRow>[]>(() => [
    { id: 'number', header: 'Number', accessorKey: 'circularNumber' },
    {
      id: 'title',
      header: 'Title',
      accessorKey: 'title',
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text as="span">{row.original.title}</Text>
          <Show when={row.original.isDiocese}><Badge tone="info">Diocese</Badge></Show>
        </Row>
      ),
    },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'issuedBy', header: 'Issued By', accessorKey: 'issuedByName', enableSorting: false },
    { id: 'issueDate', header: 'Issue Date', accessorFn: (row) => formatDate(row.issueDate) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => circularStatusName(row.status),
      cell: ({ row }) => <CircularStatusBadges status={row.original.status} isSuperseded={row.original.isSuperseded} showStatus={row.original.isEditable} />,
    },
    {
      id: 'acknowledgment',
      header: 'Acknowledgment',
      accessorFn: (row) => circularAcknowledgmentState(row)?.label ?? '-',
      cell: ({ row }) => {
        const ack = circularAcknowledgmentState(row.original)
        return ack ? <Badge tone={ack.tone} dot>{ack.label}</Badge> : <Text as="span" tone="muted">-</Text>
      },
      enableSorting: false,
    },
    actionsColumn<CircularRow>((row) => [
      { key: 'view', id: 'menuItemViewCircular', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/view-circular', { state: { id: row.id } }) } },
      ...(access.canWrite && row.isEditable
        ? [
            { key: 'edit', id: 'menuItemEditCircular', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-circular', { state: { id: row.id } }) } },
            ...(isPublishedCircular(row.status) || isWithdrawnCircular(row.status)
              ? [{
                  key: 'status',
                  id: isWithdrawnCircular(row.status) ? 'menuItemRepublishCircular' : 'menuItemWithdrawCircular',
                  label: isWithdrawnCircular(row.status) ? 'Republish' : 'Withdraw',
                  icon: <Icon as={isWithdrawnCircular(row.status) ? RotateCcw : Ban} />,
                  onSelect: () => { setToToggle({ id: row.id, title: row.title, status: row.status }) },
                }]
              : []),
            { key: 'delete', id: 'menuItemDeleteCircular', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ], (row) => row.title),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddCircular" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-circular') }}>Add Circular</Button>
          </Show>
        }
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCircularSource" label="Source" value={filters.source} onChange={changeFilter('source')} options={CIRCULAR_SOURCE_OPTIONS} clearable={false} searchable={false} />
        <Select id="filterCircularStatus" label="Status" placeholder="All" value={filters.status} onChange={changeFilter('status')} options={CIRCULAR_STATUS_OPTIONS} searchable={false} />
        <FilterAction>
          <CommonSwitch name="chkCircularPendingAcknowledgment" label="Pending Acknowledgment" checked={filters.pendingAcknowledgment} onCheckedChange={changePending} />
        </FilterAction>
        <MoreFilters id="btnMoreCircularFilters" activeCount={countMoreCircularFilters(filters)} onClear={clearMoreFilters}>
          <Select id="filterCircularCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={changeFilter('categoryId')} options={categories} />
          <Select id="filterCircularIssuedBy" label="Issued By" placeholder="All" value={filters.issuedById} onChange={changeFilter('issuedById')} options={issuers} />
          <Select id="filterCircularYear" label="Year" placeholder="All" value={filters.year} onChange={changeFilter('year')} options={years} searchable={false} />
          <Select id="filterCircularLanguage" label="Language" placeholder="All" value={filters.languageId} onChange={changeFilter('languageId')} options={languages} />
          <Select id="filterCircularFeatured" label="Featured" placeholder="All" value={filters.featured} onChange={changeFilter('featured')} options={CIRCULAR_FEATURED_OPTIONS} searchable={false} />
        </MoreFilters>
      </FilterBar>
      <DataTable
        id="tblCirculars"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/view-circular', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="circulars"
        emptyTitle="No Circulars Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first circular.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <CircularStatusDialog target={toToggle} pageTitle={PAGE_TITLE} onClose={() => { setToToggle(null) }} />
      <ConfirmDialog
        id="dlgDeleteCircular"
        open={toDelete !== null}
        title="Delete Circular"
        message={toDelete ? `${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
