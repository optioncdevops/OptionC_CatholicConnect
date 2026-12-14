import { useCallback, useMemo, useState } from 'react'
import { BookMarked, Download, ExternalLink, Eye, FilePen } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, FileViewerModal, Icon, IconButton, Skeleton, Tabs, type TabItem } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { useCenterDocumentDownload, useCenterDocumentPreview, useCenterDocuments, useDocumentCenterSummary, useToggleSavedDocument } from '../hooks/useDocumentCenter'
import type { CenterDocument, CenterDocumentFilters, CenterFileRequest, MyDownloadRow } from '../types/DocumentCenter.types'
import {
  ALL_CATEGORIES_KEY, FILE_TYPE_OPTIONS, INITIAL_CENTER_FILTERS, MY_DOWNLOADS_TAB_KEY, MY_FORMS_TAB_KEY, SAVED_TAB_KEY, SORT_OPTIONS, documentActions, documentDetails, downloadAgainFileName,
  downloadFileName, isPortalLink, languageOptions, saveToggleLabel, toCenterDocumentQuery, toDownloadAgainRequest, toFileRequest,
} from '../utils/documentCenterUtils'
import { FillFormModal } from './partials/FillFormModal'
import { MyDownloadsTable } from './partials/MyDownloadsTable'
import { MyFormSubmissionsTable } from './partials/MyFormSubmissionsTable'
import { QuickAccessCard } from './partials/QuickAccessCard'

const PAGE_TITLE = 'Documents Center'

/** The document being previewed and the file asked for. */
interface Previewing {
  document: CenterDocument
  request: CenterFileRequest
}

/**
 * Documents Center (`/documents`, menu "My Family", feature 321, Read Only for every role): the parish's published documents. Quick Access shows the featured ones;
 * the category tabs (All Documents, each category and Saved, with counts), the search of the table and the Language, File Type and Sort filters bind a list paged on
 * the server; an empty list shows the API's message. Every row and tile has a Save toggle (the API's message as a toast). My Downloads (with the count of the last 90
 * days) lists the person's own downloads, with Download Again while the document can still be downloaded. A row shows the title, the tag and only the details the parish chose to show. Preview (View Only, View And Download) reads the file through the API and
 * shows a PDF or a picture in a dialog, with Download only for a View And Download document; Download saves the file; Open follows a Link document (a portal page
 * inside the app, an https address in a new tab). Phase DC3: Fill Form opens an Online Form document (no preview or download) in a dialog and sends its answers;
 * My Forms lists the person's own submissions; a personalised PDF shows a Personalized badge (the API serves it pre-filled).
 */
export default function DocumentsCenterPage() {
  //#region Hooks
  const navigate = useNavigate()
  const summary = useDocumentCenterSummary()
  const { mutate: downloadFile } = useCenterDocumentDownload()
  const { mutate: toggleSave } = useToggleSavedDocument()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<CenterDocumentFilters>(INITIAL_CENTER_FILTERS)
  const [previewing, setPreviewing] = useState<Previewing>()
  const [downloadingId, setDownloadingId] = useState<number>()
  const [savingId, setSavingId] = useState<number>()
  const [fillingId, setFillingId] = useState<number>()
  const showDownloads = filters.tab === MY_DOWNLOADS_TAB_KEY
  const showForms = filters.tab === MY_FORMS_TAB_KEY
  const showDocuments = !showDownloads && !showForms
  const { data, isLoading, isFetching, error } = useCenterDocuments(toCenterDocumentQuery(filters, state), showDocuments)
  const preview = useCenterDocumentPreview(previewing?.request)
  //#endregion

  //#region Functions
  const featured = useMemo(() => summary.data?.featured ?? [], [summary.data])
  const categories = useMemo(() => summary.data?.categories ?? [], [summary.data])
  const languages = useMemo(() => languageOptions(summary.data?.languages ?? []), [summary.data])
  const categoryTabs = useMemo<TabItem[]>(() => [
    { key: ALL_CATEGORIES_KEY, id: 'tabAllDocuments', label: 'All Documents', badge: intToText(categories.reduce((sum, category) => sum + category.documentCount, 0)) },
    ...categories.map((category) => ({ key: idToText(category.id), id: `tabDocumentCategory${idToText(category.id)}`, label: category.name, badge: intToText(category.documentCount) })),
    { key: SAVED_TAB_KEY, id: 'tabSavedDocuments', label: 'Saved', badge: intToText(summary.data?.savedCount ?? 0) },
    { key: MY_DOWNLOADS_TAB_KEY, id: 'tabMyDownloads', label: 'My Downloads', badge: intToText(summary.data?.downloadCount ?? 0) },
    { key: MY_FORMS_TAB_KEY, id: 'tabMyForms', label: 'My Forms' },
  ], [categories, summary.data])
  //#endregion

  //#region Handlers
  const setFilter = (name: keyof CenterDocumentFilters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeLanguage = (value: string | null) => { setFilter('languageId', value ?? '') }

  const languageId = filters.languageId
  const showPreview = useCallback((document: CenterDocument) => { setPreviewing({ document, request: toFileRequest(document, languageId) }) }, [languageId])

  const saveDocument = useCallback((document: CenterDocument) => {
    setDownloadingId(document.id)
    const request = toFileRequest(document, languageId)
    downloadFile(request, {
      onSuccess: (file) => { saveFile(file, downloadFileName(document, request, file)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
      onSettled: () => { setDownloadingId(undefined) },
    })
  }, [downloadFile, languageId])

  const downloadAgain = useCallback((row: MyDownloadRow) => {
    setDownloadingId(row.id)
    downloadFile(toDownloadAgainRequest(row), {
      onSuccess: (file) => { saveFile(file, downloadAgainFileName(row, file)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
      onSettled: () => { setDownloadingId(undefined) },
    })
  }, [downloadFile])

  const toggleSaved = useCallback((document: CenterDocument) => {
    setSavingId(document.id)
    toggleSave({ documentId: document.id, save: !document.isSaved }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
      onSettled: () => { setSavingId(undefined) },
    })
  }, [toggleSave])

  const fillForm = useCallback((document: CenterDocument) => { setFillingId(document.id) }, [])

  const openLink = useCallback((document: CenterDocument) => {
    const link = document.linkUrl ?? ''
    if (isPortalLink(link)) void navigate(link)
    else openInNewTab(link)
  }, [navigate])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CenterDocument>[]>(() => [
    {
      id: 'title',
      header: 'Document',
      accessorKey: 'title',
      enableSorting: false,
      cell: ({ row }) => {
        const details = documentDetails(row.original)
        return (
          <Stack gap={1}>
            <Row gap={2} wrap>
              <Text weight="semibold" as="span">{row.original.title}</Text>
              <Show when={row.original.tagText}><Badge tone="gold">{row.original.tagText}</Badge></Show>
              <Show when={row.original.isPersonalised}><Badge tone="info">Personalized</Badge></Show>
            </Row>
            <Show when={row.original.description}><Text tone="muted">{row.original.description}</Text></Show>
            <Show when={details.length > 0}><Text size="xs" tone="subtle">{details.join(' · ')}</Text></Show>
          </Stack>
        )
      },
    },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    {
      id: 'save',
      header: 'Save',
      enableSorting: false,
      accessorFn: (row) => (row.isSaved ? 'Saved' : ''),
      cell: ({ row }) => (
        <IconButton
          id={`ibtnSaveDocument${idToText(row.original.id)}`}
          label={saveToggleLabel(row.original)}
          icon={<Icon as={BookMarked} />}
          tone={row.original.isSaved ? 'primary' : 'neutral'}
          size="sm"
          aria-pressed={row.original.isSaved}
          disabled={savingId === row.original.id}
          onClick={() => { toggleSaved(row.original) }}
        />
      ),
    },
    actionsColumn<CenterDocument>((row) => {
      const can = documentActions(row)
      return [
        ...(can.preview ? [{ key: 'preview', id: 'menuItemPreviewDocument', label: 'Preview', icon: <Icon as={Eye} />, onSelect: () => { showPreview(row) } }] : []),
        ...(can.download ? [{ key: 'download', id: 'menuItemDownloadDocument', label: 'Download', icon: <Icon as={Download} />, disabled: downloadingId === row.id, onSelect: () => { saveDocument(row) } }] : []),
        ...(can.open ? [{ key: 'open', id: 'menuItemOpenDocument', label: 'Open', icon: <Icon as={ExternalLink} />, onSelect: () => { openLink(row) } }] : []),
        ...(can.fill ? [{ key: 'fill', id: 'menuItemFillForm', label: 'Fill Form', icon: <Icon as={FilePen} />, onSelect: () => { fillForm(row) } }] : []),
      ]
    }),
  ], [showPreview, saveDocument, openLink, fillForm, downloadingId, savingId, toggleSaved])
  //#endregion

  //#region Render
  const previewDocument = previewing?.document
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={summary.error ?? error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error ?? error)}</Alert>
      </Show>
      <Show when={summary.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <QuickAccessCard documents={featured} downloadingId={downloadingId} savingId={savingId} onPreview={showPreview} onDownload={saveDocument} onOpen={openLink} onFill={fillForm} onToggleSave={toggleSaved} />
      <Tabs id="tabsDocumentCategories" variant="pill" wrap items={categoryTabs} value={filters.tab} onChange={(key) => { setFilter('tab', key) }} />
      <Show when={showDownloads}>
        <MyDownloadsTable pageTitle={PAGE_TITLE} downloadingId={downloadingId} onDownloadAgain={downloadAgain} />
      </Show>
      <Show when={showForms}>
        <MyFormSubmissionsTable pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={showDocuments}>
        <FilterBar>
          <Select id="filterDocumentLanguage" label="Language" placeholder="All" value={filters.languageId} onChange={changeLanguage} options={languages} />
          <Select id="filterDocumentFileType" label="File Type" placeholder="All" value={filters.fileType} onChange={(value) => { setFilter('fileType', value ?? '') }} options={FILE_TYPE_OPTIONS} searchable={false} />
          <Select id="filterDocumentSort" label="Sort By" value={filters.sortBy} onChange={(value) => { setFilter('sortBy', value ?? INITIAL_CENTER_FILTERS.sortBy) }} options={SORT_OPTIONS} searchable={false} clearable={false} />
        </FilterBar>
        <DataTable
          id="tblCenterDocuments"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          columnMenu={false}
          hidePrint
          emptyTitle="No Documents Found"
          emptyDescription={data?.statusMessage}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      <FileViewerModal
        id="dlgPreviewDocument"
        open={previewing !== undefined}
        title={previewDocument?.title ?? ''}
        file={preview.data}
        loading={preview.isLoading}
        error={preview.error ? errorMessage(preview.error) : undefined}
        onClose={() => { setPreviewing(undefined) }}
        onDownload={previewDocument && documentActions(previewDocument).download ? () => { saveDocument(previewDocument) } : undefined}
      />
      {fillingId !== undefined && <FillFormModal documentId={fillingId} pageTitle={PAGE_TITLE} onClose={() => { setFillingId(undefined) }} />}
    </Stack>
  )
  //#endregion
}
