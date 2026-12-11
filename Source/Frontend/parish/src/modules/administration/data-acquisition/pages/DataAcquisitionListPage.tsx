import { useMemo, useState, type ReactNode } from 'react'
import { BookOpen, Briefcase, GraduationCap, Megaphone, MessageSquareText, Music, Pencil, Plus, ShieldCheck, Tag, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useDeleteSupportData, useStudyLevelOptions, useSupportDataList } from '../hooks/useSupportData'
import type { SupportDataNodeId, SupportDataRow } from '../types/DataAcquisition.types'
import { DEFAULT_NODE, PROGRAM_NODE_ID, nodeOf, nodeOfKey, toSupportDataQuery, visibleNodes } from '../utils/dataAcquisitionUtils'
import { SupportDataModal } from './partials/SupportDataModal'

const PAGE_TITLE = 'Data Acquisition'

/** The icon at the end of each list button, by node id (Song Category, User Role, Study Level, Program, Occupation, Blogs & Forums Category, Blogs & Forums Tag, Newsletter Category). */
const NODE_ICONS: Record<number, ReactNode> = {
  1: <Icon as={Music} />, 2: <Icon as={ShieldCheck} />, 3: <Icon as={GraduationCap} />, 4: <Icon as={BookOpen} />, 5: <Icon as={Briefcase} />,
  6: <Icon as={MessageSquareText} />, 7: <Icon as={Tag} />, 8: <Icon as={Megaphone} />,
}

/** The form the dialog is open for: an add (no id) or an edit of one row. */
interface ModalTarget {
  editId?: number
}

/**
 * Data Acquisition (legacy `/data-acquisition`): the seven support lists of the parish (Song Category, User Role, Study Level, Program, Occupation,
 * Blogs & Forums Category and Tag). One list is shown at a time, bound on the server (rule F-14): the sort keys the API whitelists are `name` and,
 * for the Program list, `studyLevel`. A global role cannot be edited or deleted, and a row in use cannot be deleted; the page disables the actions
 * from the flags the API sends, and the API enforces both again. The Song Category and Blogs & Forums tabs follow the role's menu, as the legacy
 * tree did.
 */
export default function DataAcquisitionListPage() {
  //#region Hooks
  const access = useFeatureAccess('/data-acquisition')
  const menu = useSession((session) => session.menu)
  const remove = useDeleteSupportData()
  //#endregion

  //#region States
  const nodes = useMemo(() => visibleNodes(menu), [menu])
  const [nodeId, setNodeId] = useState<SupportDataNodeId>(nodes[0]?.id ?? DEFAULT_NODE.id)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [studyLevelFilter, setStudyLevelFilter] = useState<string | null>(null)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<SupportDataRow | null>(null)
  //#endregion

  //#region Functions
  const node = nodeOf(nodeId)
  const isProgram = nodeId === PROGRAM_NODE_ID
  const tabs = useMemo(() => nodes.map((item) => ({ key: String(item.id), id: `tab${toPascalCase(item.label)}`, label: item.label, icon: NODE_ICONS[item.id] })), [nodes])
  const studyLevels = useStudyLevelOptions(isProgram)
  const { data, isLoading, isFetching, error } = useSupportDataList(toSupportDataQuery(nodeId, state, studyLevelFilter))
  //#endregion

  //#region Handlers
  const selectNode = (key: string) => {
    setNodeId(nodeOfKey(key).id)
    setState(INITIAL_TABLE_STATE)
    setStudyLevelFilter(null)
  }

  const selectStudyLevelFilter = (value: string | null) => {
    setStudyLevelFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ supportDataId: nodeId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SupportDataRow>[]>(() => [
    { id: 'name', header: node.label, accessorKey: 'name' },
    ...(isProgram ? [{ id: 'studyLevel', header: 'Study Level', accessorFn: (row: SupportDataRow) => row.studyLevelName ?? '-' }] : []),
    {
      id: 'system',
      header: 'System',
      enableSorting: false,
      accessorFn: (row) => (row.isSystem ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isSystem ? <Badge tone="info">System</Badge> : '-'),
    },
    {
      id: 'inUse',
      header: 'In Use',
      enableSorting: false,
      accessorFn: (row) => (row.inUse ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.inUse ? <Badge tone="warning">In Use</Badge> : '-'),
    },
    ...(access.canWrite
      ? [actionsColumn<SupportDataRow>((row) => [
          { key: 'edit', id: 'menuItemEditSupportData', label: 'Edit', icon: <Icon as={Pencil} />, disabled: row.isSystem, onSelect: () => { setModal({ editId: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteSupportData', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: row.isSystem || row.inUse, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [node.label, isProgram, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSupportData" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>{`Add ${node.label}`}</Button>
          </Show>
        }
      />
      <PagePanel>
        <ButtonNavbar id="navDataAcquisition" ariaLabel="Choose List" items={tabs} value={String(nodeId)} onChange={selectNode} />
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={isProgram}>
          <FilterBar>
            <Select
              id="filterStudyLevel"
              label="Filter By Study Level"
              placeholder="All study levels"
              value={studyLevelFilter}
              loading={studyLevels.isLoading}
              options={(studyLevels.data ?? []).map((level) => ({ value: String(level.id), label: level.name }))}
              onChange={selectStudyLevelFilter}
            />
          </FilterBar>
        </Show>
        <DataTable
          level="secondary"
          id="tblSupportData"
          key={nodeId}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          emptyTitle={`No ${node.label} Found`}
          emptyDescription={access.canWrite ? 'Try a different search, or add the first one.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </PagePanel>
      <SupportDataModal node={node} open={modal !== null} editId={modal?.editId} pageTitle={PAGE_TITLE} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteSupportData"
        open={toDelete !== null}
        title={`Delete ${node.label}`}
        message={`Are you sure to delete this ${node.label}? This cannot be undone.`}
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
