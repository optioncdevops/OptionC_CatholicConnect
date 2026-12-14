import { useCallback, useMemo, useState } from 'react'
import { Activity, ChartColumn, ClipboardList, EyeOff, ListChecks, Pencil, Plus, Send, Tags, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonCheckbox, Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatUtcDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteDocument, useDocumentLibraryOptions, useLibraryDocuments, useSetDocumentStatus } from '../hooks/useDocumentLibrary'
import type { LibraryDocumentFilters, LibraryDocumentRow } from '../types/DocumentLibrary.types'
import {
  INITIAL_DOCUMENT_FILTERS, YES_NO_OPTIONS, isOnlineFormDocument, isPublishedDocument, isSelectedFamiliesDocument, lookupName, lookupOptions, nextDocumentStatus,
  toLibraryDocumentQuery,
} from '../utils/documentLibraryUtils'
import { DocumentActivityModal } from './partials/DocumentActivityModal'

const PAGE_TITLE = 'Document Library'

/**
 * Document Library (menu feature 320, Administration): the parish's documents, paged, sorted and searched on the server, with the filters Category, Status, Access
 * Mode and Featured. Add Document and Edit open the form page; Publish asks first (with Notify Parishioners), Unpublish acts at once, Delete asks first; each shows
 * the API's message. View Activity lists who previewed or downloaded a document; Document Reports opens the activity and expiry reports. Only the Parish Admin and
 * the Pastor change the library (the menu gives them Read/Write and the API refuses any other role). Phase DC3: the Audience column (Selected Families as a badge),
 * a Personalized badge, the submission count of an Online Form, and its actions Edit Form Fields and View Submissions.
 */
export default function DocumentLibraryListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/document-library')
  const options = useDocumentLibraryOptions()
  const remove = useDeleteDocument()
  const { mutate: changeStatus, isPending: isChangingStatus } = useSetDocumentStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<LibraryDocumentFilters>(INITIAL_DOCUMENT_FILTERS)
  const [toDelete, setToDelete] = useState<LibraryDocumentRow | null>(null)
  const [toPublish, setToPublish] = useState<LibraryDocumentRow | null>(null)
  const [notifyParishioners, setNotifyParishioners] = useState(false)
  const [activityOf, setActivityOf] = useState<LibraryDocumentRow | null>(null)
  const { data, isLoading, isFetching, error } = useLibraryDocuments(toLibraryDocumentQuery(filters, state))
  //#endregion

  //#region Handlers
  const changeFilter = (name: keyof LibraryDocumentFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [name]: value ?? '' }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const toggleStatus = useCallback((row: LibraryDocumentRow, withNotification?: boolean) => {
    changeStatus({ id: row.id, status: nextDocumentStatus(row.status), notifyParishioners: withNotification }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToPublish(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToPublish(null) },
    })
  }, [changeStatus])

  const askPublish = useCallback((row: LibraryDocumentRow) => {
    setNotifyParishioners(false)
    setToPublish(row)
  }, [])

  const confirmPublish = () => {
    if (toPublish) toggleStatus(toPublish, notifyParishioners)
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
  const accessModes = options.data?.accessModes
  const statuses = options.data?.statuses
  const audiences = options.data?.audiences
  const columns = useMemo<ColumnDef<LibraryDocumentRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'accessMode', header: 'Access Mode', accessorFn: (row) => lookupName(accessModes, row.accessMode) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => lookupName(statuses, row.status),
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Badge tone={isPublishedDocument(row.original.status) ? 'success' : 'neutral'}>{lookupName(statuses, row.original.status)}</Badge>
          <Show when={row.original.isFeatured}><Badge tone="gold">Featured</Badge></Show>
          <Show when={row.original.isPersonalised}><Badge tone="info">Personalized</Badge></Show>
        </Row>
      ),
    },
    {
      id: 'audience',
      header: 'Audience',
      enableSorting: false,
      accessorFn: (row) => lookupName(audiences, row.audience),
      cell: ({ row }) => (isSelectedFamiliesDocument(row.original.audience)
        ? <Badge tone="primary">{lookupName(audiences, row.original.audience)}</Badge>
        : <Text as="span">{lookupName(audiences, row.original.audience)}</Text>),
    },
    { id: 'languages', header: 'Languages', accessorFn: (row) => row.languages ?? '-', enableSorting: false },
    { id: 'files', header: 'Files', accessorFn: (row) => intToText(row.fileCount), enableSorting: false, meta: { align: 'right' } },
    { id: 'publishFrom', header: 'Publish From', accessorFn: (row) => formatDate(row.publishFrom) },
    { id: 'expireOn', header: 'Expire On', accessorFn: (row) => formatDate(row.expireOn), enableSorting: false },
    { id: 'views', header: 'Views', accessorFn: (row) => intToText(row.viewCount), enableSorting: false, meta: { align: 'right' } },
    { id: 'downloads', header: 'Downloads', accessorFn: (row) => intToText(row.downloadCount), enableSorting: false, meta: { align: 'right' } },
    { id: 'submissions', header: 'Submissions', accessorFn: (row) => (isOnlineFormDocument(row.accessMode) ? intToText(row.submissionCount) : '-'), enableSorting: false, meta: { align: 'right' } },
    { id: 'updatedAt', header: 'Updated On', accessorFn: (row) => formatUtcDate(row.updatedAt) },
    actionsColumn<LibraryDocumentRow>((row) => [
      { key: 'activity', id: 'menuItemViewDocumentActivity', label: 'View Activity', icon: <Icon as={Activity} />, onSelect: () => { setActivityOf(row) } },
      ...(access.canWrite && isOnlineFormDocument(row.accessMode)
        ? [
            { key: 'formFields', id: 'menuItemEditFormFields', label: 'Edit Form Fields', icon: <Icon as={ListChecks} />, onSelect: () => { void navigate('/document-form-builder', { state: { id: row.id } }) } },
            {
              key: 'submissions',
              id: 'menuItemViewSubmissions',
              label: `View Submissions (${intToText(row.submissionCount)})`,
              icon: <Icon as={ClipboardList} />,
              onSelect: () => { void navigate('/document-form-submissions', { state: { id: row.id } }) },
            },
          ]
        : []),
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditDocument', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-library-document', { state: { id: row.id } }) } },
            isPublishedDocument(row.status)
              ? { key: 'unpublish', id: 'menuItemUnpublishDocument', label: 'Unpublish', icon: <Icon as={EyeOff} />, onSelect: () => { toggleStatus(row) } }
              : { key: 'publish', id: 'menuItemPublishDocument', label: 'Publish', icon: <Icon as={Send} />, onSelect: () => { askPublish(row) } },
            { key: 'delete', id: 'menuItemDeleteDocument', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite, accessModes, statuses, audiences, toggleStatus, askPublish])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnDocumentReports" variant="outline" startIcon={<Icon as={ChartColumn} />} onClick={() => { void navigate('/document-reports') }}>Document Reports</Button>
            <Show when={access.canWrite}>
              <Button id="btnManageCategories" variant="outline" startIcon={<Icon as={Tags} />} onClick={() => { void navigate('/document-categories') }}>Manage Categories</Button>
              <Button id="btnAddDocument" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-library-document') }}>Add Document</Button>
            </Show>
          </Row>
        }
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar fill>
        <Select id="filterDocumentCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={changeFilter('categoryId')} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterDocumentStatus" label="Status" placeholder="All" value={filters.status} onChange={changeFilter('status')} options={lookupOptions(statuses ?? [])} searchable={false} />
        <Select id="filterDocumentAccessMode" label="Access Mode" placeholder="All" value={filters.accessMode} onChange={changeFilter('accessMode')} options={lookupOptions(accessModes ?? [])} searchable={false} />
        <Select id="filterDocumentFeatured" label="Featured" placeholder="All" value={filters.featured} onChange={changeFilter('featured')} options={YES_NO_OPTIONS} searchable={false} />
      </FilterBar>
      <DataTable
        id="tblLibraryDocuments"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={access.canWrite ? (row) => { void navigate('/edit-library-document', { state: { id: row.id } }) } : undefined}
        loading={isLoading || isFetching || isChangingStatus}
        exportFileName="document-library"
        emptyTitle="No Documents Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first document.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteDocument"
        open={toDelete !== null}
        title="Delete Document"
        message="Are you sure to delete this Document? Its files are removed too. This cannot be undone."
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <ConfirmDialog
        id="dlgPublishDocument"
        open={toPublish !== null}
        title="Publish Document"
        message={
          <Stack gap={3}>
            <Text as="span">Are you sure to publish this Document? Parishioners see it in the Documents Center from its Publish From day.</Text>
            <CommonCheckbox name="chkPublishNotifyParishioners" label="Notify Parishioners" checked={notifyParishioners} onCheckedChange={setNotifyParishioners} disabled={isChangingStatus} />
          </Stack>
        }
        recordName={toPublish?.title}
        confirmLabel="Publish"
        tone="primary"
        loading={isChangingStatus}
        onConfirm={confirmPublish}
        onCancel={() => { setToPublish(null) }}
      />
      {activityOf && <DocumentActivityModal document={activityOf} pageTitle={PAGE_TITLE} onClose={() => { setActivityOf(null) }} />}
    </Stack>
  )
  //#endregion
}
