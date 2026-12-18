import { useCallback, useMemo, useState } from 'react'
import { Building2, Eye, HandHeart, MapPin, Pencil, Plus, Trash2, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { PanelBody, TabbedPanel } from '@app/components/portal'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { SectionPanel } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteInstitution, useInstitutionList, useInstitutionOptions } from '../hooks/useInstitutions'
import type { InstitutionSummary } from '../types/Institution.types'
import { INSTITUTION_LIST_TABS, INSTITUTION_PATHS, INSTITUTIONS_TITLE, STATUS_OPTIONS, institutionListStateFrom, ownerLabel, ownerTone, relationOfTab, statusLabel, toInstitutionQuery, toLookupOptions } from '../utils/institutionUtils'

/** The icon of each list tab, by tab key. */
const TAB_ICONS: Record<string, AppIconComponent> = { owned: Building2, liesIn: MapPin, supported: HandHeart }

/**
 * Institutions (feature 100, phase IN1): the institutions of the register the parish reads, in three tabs bound on the server (`ParishRelation`): Owned (by the parish; the
 * server's tab also holds those of its mission parishes, decision IN24, which the Parish app no longer offers as owners), Lies In (located in the parish) and Supported
 * (an open supporting-parish link); each paged, sorted and searched on the server with Type and Status filters. The parish adds institutions it owns and edits or deletes only those (`canEdit`); any other row is View only. The write buttons need Read/Write on the menu; the server
 * checks the right and the owner again.
 */
export default function InstitutionListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const options = useInstitutionOptions()
  const remove = useDeleteInstitution()
  //#endregion

  //#region States
  const [initial] = useState(() => institutionListStateFrom(location.state))
  const [state, setState] = useState<TableState>(initial.table)
  const [tab, setTab] = useState<string>(initial.tab)
  const [type, setType] = useState<string | null>(initial.type)
  const [status, setStatus] = useState<string | null>(initial.status)
  const [toDelete, setToDelete] = useState<InstitutionSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useInstitutionList(toInstitutionQuery(state, relationOfTab(tab), type, status))
  //#endregion

  //#region Handlers
  // The list keeps where it was left in its own history entry (the browser's Back) and gives it to the page it opens (that page's Back and Cancel).
  const openPage = useCallback(async (path: string, id?: number) => {
    const list = { tab, type, status, table: state }
    await navigate(INSTITUTION_PATHS.list, { replace: true, state: { list } })
    await navigate(path, { state: { id, list } })
  }, [navigate, tab, type, status, state])

  const handleFilter = (set: (value: string | null) => void) => (value: string | null) => {
    set(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleTab = (key: string) => {
    setTab(key)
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
      { key: 'view', id: 'menuItemViewInstitution', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void openPage(INSTITUTION_PATHS.detail, row.id) } },
      ...(access.canWrite && row.canEdit
        ? [
            { key: 'edit', id: 'menuItemEditInstitution', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void openPage(INSTITUTION_PATHS.edit, row.id) } },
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
  ], [access.canWrite, openPage])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={INSTITUTIONS_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddInstitution" startIcon={<Icon as={Plus} />} onClick={() => { void openPage(INSTITUTION_PATHS.add) }}>Add Institution</Button>
        ) : undefined}
      />
      <SectionPanel>
        <PanelBody>
          <TabbedPanel
            id="tabsInstitutions"
            items={INSTITUTION_LIST_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key] ?? Building2} />, badge: item.key === tab && data ? <Badge tone="primary">{intToText(data.totalCount)}</Badge> : undefined }))}
            value={tab}
            onChange={handleTab}
          >
          <Show when={error}>
            <Alert tone="danger" title={INSTITUTIONS_TITLE}>{errorMessage(error)}</Alert>
          </Show>

            <DataTable
              id="tblInstitutions"
              embedded
              filters={
                <>
              <Select id="filterInstitutionType" label="Type" placeholder="All" clearable options={toLookupOptions(options.data?.types ?? [])} loading={options.isFetching} value={type} onChange={handleFilter(setType)} />
              <Select id="filterInstitutionStatus" label="Status" placeholder="All" clearable searchable={false} options={[...STATUS_OPTIONS]} value={status} onChange={handleFilter(setStatus)} />
                </>
              }
              columns={columns}
              data={data?.items ?? []}
              getRowId={(row) => String(row.id)}
              loading={isLoading || isFetching}
              exportFileName="institutions"
              emptyTitle="No Institutions Found"
              emptyDescription={access.canWrite ? 'Try a different search, or add the first institution.' : 'Try a different search.'}
              server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            />
          </TabbedPanel>
        </PanelBody>
      </SectionPanel>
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
