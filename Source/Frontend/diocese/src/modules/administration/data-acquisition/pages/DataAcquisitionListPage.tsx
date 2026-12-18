import { useMemo, useState, type ReactNode } from 'react'
import { BookOpen, CalendarDays, Eye, FileText, GraduationCap, HandHeart, IdCard, Mail, Pencil, Plus, Send, ShieldCheck, Tags, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Tabs, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useDeleteSupportData, useSupportDataList } from '../hooks/useSupportData'
import type { SupportDataNodeId, SupportDataRow } from '../types/DataAcquisition.types'
import {
  CIRCULAR_CATEGORY_NODE_ID,
  CIRCULAR_ISSUER_NODE_ID,
  DATA_ACQUISITION_PATHS,
  DEFAULT_NODE,
  DESIGNATION_NODE_ID,
  EDUCATION_LEVEL_NODE_ID,
  EVENT_CATEGORY_NODE_ID,
  MINISTRIES_ROLE_NODE_ID,
  NEWSLETTER_PUBLICATION_NODE_ID,
  NEWS_CATEGORY_NODE_ID,
  PROGRAM_NODE_ID,
  SUPPORT_NODES,
  USER_ROLE_NODE_ID,
  nodeOf,
  nodeOfKey,
  toSupportDataQuery,
} from '../utils/dataAcquisitionUtils'
import { SupportDataModal } from './partials/SupportDataModal'

const PAGE_TITLE = 'Data Acquisition'

/** The icon of each list tab, by node id. */
const NODE_ICONS: Partial<Record<SupportDataNodeId, ReactNode>> = {
  [USER_ROLE_NODE_ID]: <Icon as={ShieldCheck} />,
  [DESIGNATION_NODE_ID]: <Icon as={IdCard} />,
  [EDUCATION_LEVEL_NODE_ID]: <Icon as={GraduationCap} />,
  [PROGRAM_NODE_ID]: <Icon as={BookOpen} />,
  [MINISTRIES_ROLE_NODE_ID]: <Icon as={HandHeart} />,
  [NEWS_CATEGORY_NODE_ID]: <Icon as={FileText} />,
  [EVENT_CATEGORY_NODE_ID]: <Icon as={CalendarDays} />,
  [NEWSLETTER_PUBLICATION_NODE_ID]: <Icon as={Mail} />,
  [CIRCULAR_ISSUER_NODE_ID]: <Icon as={Send} />,
  [CIRCULAR_CATEGORY_NODE_ID]: <Icon as={Tags} />,
}

/** The form the dialog is open for: an add (no id) or an edit of one row. */
interface ModalTarget {
  editId?: number
  readOnly?: boolean
}

/**
 * Data Acquisition (legacy `/data-acquisition`): the ten support lists of the Diocese portal (User Role, Designation, Education Level, Program,
 * Ministries Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category). One list is shown at a time, bound on the server
 * (rule F-14; sort keys `name` and, for Program, `educationLevel`). The tabs show the six lists the diocese edits first, then the four global lists marked Read Only.
 * User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category have Add, Edit and Delete; a global role or system category,
 * publication or issuer is read only (a writer opens it with View) and a row in use cannot be deleted (the page disables Delete from the flags the API sends, and the
 * API enforces both again). The other four lists are global and shared by every diocese: they are read only here, with no Add and no row actions.
 */
export default function DataAcquisitionListPage() {
  //#region Hooks
  const access = useFeatureAccess(DATA_ACQUISITION_PATHS.list)
  const remove = useDeleteSupportData()
  //#endregion

  //#region States
  const [nodeId, setNodeId] = useState<SupportDataNodeId>(DEFAULT_NODE.id)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<SupportDataRow | null>(null)
  //#endregion

  //#region Functions
  const node = nodeOf(nodeId)
  const isProgram = nodeId === PROGRAM_NODE_ID
  const canEdit = access.canWrite && node.editable
  const tabs = useMemo(() => SUPPORT_NODES.map((item) => ({ key: String(item.id), id: `tab${toPascalCase(item.label)}`, label: item.label, icon: NODE_ICONS[item.id], badge: item.editable ? undefined : <Badge tone="neutral">Read Only</Badge> })), [])
  const { data, isLoading, isFetching, error, refetch } = useSupportDataList(toSupportDataQuery(nodeId, state))
  //#endregion

  //#region Handlers
  const selectNode = (key: string) => {
    setNodeId(nodeOfKey(key).id)
    setState(INITIAL_TABLE_STATE)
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
  const columns = useMemo<ColumnDef<SupportDataRow>[]>(() => {
    const list: ColumnDef<SupportDataRow>[] = [{ id: 'name', header: node.label, accessorKey: 'name' }]
    if (isProgram) list.push({ id: 'educationLevel', header: 'Education Level', accessorFn: (row) => row.educationLevelName ?? '-' })
    if (node.editable) {
      list.push(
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
      )
    }
    if (node.editable) {
      list.push(actionsColumn<SupportDataRow>((row) => canEdit && !row.isSystem
        ? [
            { key: 'edit', id: 'menuItemEditSupportData', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setModal({ editId: row.id }) } },
            { key: 'delete', id: 'menuItemDeleteSupportData', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: row.inUse, onSelect: () => { setToDelete(row) } },
          ]
        : [
            { key: 'view', id: 'menuItemViewSupportData', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setModal({ editId: row.id, readOnly: true }) } },
          ], (row) => row.name))
    }
    return list
  }, [node.label, node.editable, isProgram, canEdit])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={canEdit}>
            <Button id="btnAddSupportData" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>{`Add ${node.label}`}</Button>
          </Show>
        }
      />
      <PagePanel>
        <Tabs id="navDataAcquisition" items={tabs} value={String(nodeId)} onChange={selectNode} />
        <Show when={!node.editable}>
          <Alert id="txtReadOnlyNote" tone="info">This list is shared by every diocese, so it is shown here for reference and cannot be changed.</Alert>
        </Show>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          level="secondary"
          id="tblSupportData"
          key={nodeId}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          onRowClick={node.editable ? (row) => { setModal(canEdit && !row.isSystem ? { editId: row.id } : { editId: row.id, readOnly: true }) } : undefined}
          error={error ? errorMessage(error) : undefined}
          onRetry={() => { void refetch() }}
          emptyTitle={`No ${node.label} Found`}
          emptyDescription={canEdit ? 'Try a different search, or add the first one.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </PagePanel>
      <SupportDataModal node={node} open={modal !== null} editId={modal?.editId} readOnly={modal?.readOnly} pageTitle={PAGE_TITLE} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteSupportData"
        open={toDelete !== null}
        title={`Delete ${node.label}`}
        message={`Delete this row of the ${node.label} list? This cannot be undone.`}
        recordName={toDelete?.name}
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
