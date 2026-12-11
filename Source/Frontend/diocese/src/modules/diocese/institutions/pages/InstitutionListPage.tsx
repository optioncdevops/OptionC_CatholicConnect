import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteInstitution, useInstitutionList, useInstitutionOptions } from '../hooks/useInstitutions'
import type { InstitutionSummary } from '../types/Institution.types'
import { DEFAULT_STATUS, INSTITUTION_PATHS, INSTITUTIONS_TITLE, OWNER_KIND_OPTIONS, STATUS_OPTIONS, ownerLabel, ownerTone, statusLabel, toInstitutionQuery, toLookupOptions } from '../utils/institutionUtils'

/**
 * Institutions (menu 73, phase IN0, prototype page 2): every Catholic institution in the diocese, whoever owns it (decision IN6), paged, sorted and searched on the server with Owner,
 * Type and Status filters. The diocese adds its own and Independent Catholic ones (Add Institution, Import Institutions) and edits or deletes only those (`canEdit`); a parish- or
 * congregation-owned row is View only. The write buttons need Read/Write on the menu; the server checks the right and the owner again.
 */
export default function InstitutionListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const options = useInstitutionOptions()
  const remove = useDeleteInstitution()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [owner, setOwner] = useState<string | null>(null)
  const [type, setType] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(DEFAULT_STATUS)
  const [toDelete, setToDelete] = useState<InstitutionSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useInstitutionList(toInstitutionQuery(state, owner, type, status))
  //#endregion

  //#region Handlers
  const handleFilter = (set: (value: string | null) => void) => (value: string | null) => {
    set(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(INSTITUTIONS_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(INSTITUTIONS_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionSummary>[]>(() => [
    actionsColumn<InstitutionSummary>((row) => [
      { key: 'view', id: 'menuItemViewInstitution', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(INSTITUTION_PATHS.detail, { state: { id: row.id } }) } },
      ...(access.canWrite && row.canEdit
        ? [
            { key: 'edit', id: 'menuItemEditInstitution', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(INSTITUTION_PATHS.edit, { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteInstitution', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
    {
      id: 'name',
      header: 'Institution',
      accessorKey: 'name',
      cell: ({ row }) => (
        <Stack gap={0}>
          <Text weight="semibold">{row.original.name}</Text>
          <Text size="xs" tone="muted">{row.original.code ?? '-'}</Text>
        </Stack>
      ),
    },
    { id: 'type', header: 'Type', accessorKey: 'institutionTypeName' },
    {
      id: 'owner',
      header: 'Owner',
      accessorFn: (row) => ownerLabel(row.sponsorKind, row.ownerName),
      cell: ({ row }) => <Badge tone={ownerTone(row.original.sponsorKind)}>{ownerLabel(row.original.sponsorKind, row.original.ownerName)}</Badge>,
    },
    { id: 'parish', header: 'Lies In Parish', accessorFn: (row) => row.locatedInParishName ?? '-' },
    { id: 'staff', header: 'Staff', accessorKey: 'staffCount', enableSorting: false },
    { id: 'admin', header: 'Admin', accessorFn: (row) => row.adminName ?? '-', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusLabel(row.isActive, row.closedOn),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{statusLabel(row.original.isActive, row.original.closedOn)}</Badge>,
    },
  ], [access.canWrite, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={INSTITUTIONS_TITLE}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Button id="btnImportInstitutions" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} onClick={() => { void navigate(INSTITUTION_PATHS.import) }}>Import Institutions</Button>
            <Button id="btnAddInstitution" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(INSTITUTION_PATHS.add) }}>Add Institution</Button>
          </Row>
        ) : undefined}
      />
      <FilterBar>
        <Select id="filterInstitutionOwner" label="Owner" placeholder="All" clearable searchable={false} options={[...OWNER_KIND_OPTIONS]} value={owner} onChange={handleFilter(setOwner)} />
        <Select id="filterInstitutionType" label="Type" placeholder="All" clearable options={toLookupOptions(options.data?.types ?? [])} loading={options.isFetching} value={type} onChange={handleFilter(setType)} />
        <Select id="filterInstitutionStatus" label="Status" placeholder="All" clearable searchable={false} options={[...STATUS_OPTIONS]} value={status} onChange={handleFilter(setStatus)} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={INSTITUTIONS_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblInstitutions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="institutions"
        emptyTitle="No Institutions Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first institution.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteInstitution"
        open={toDelete !== null}
        title="Delete Institution"
        message="Are you sure to delete this Institution? This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
