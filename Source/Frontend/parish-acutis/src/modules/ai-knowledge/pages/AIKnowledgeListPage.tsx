import { useCallback, useMemo, useState } from 'react'
import { AlertTriangle, Eye, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { AIKnowledgeFreshnessStrip } from '../components/AIKnowledgeFreshnessStrip'
import { AIKnowledgeStatusBadge } from '../components/AIKnowledgeStatusBadge'
import { useAIKnowledgeVersionList } from '../hooks/useAIKnowledge'
import type { AIKnowledgeVersion, AIKnowledgeVersionQuery } from '../types/AIKnowledge.types'
import { AI_KNOWLEDGE_PATHS, AI_KNOWLEDGE_PORTAL_OPTIONS, AI_KNOWLEDGE_STATUS_OPTIONS, aiKnowledgePortalLabel } from '../utils/aiKnowledgeUtils'
import { AIKnowledgeDraftModal } from './partials/AIKnowledgeDraftModal'

const PAGE_TITLE = 'AI Knowledge'

/** The portal the picker starts with: the first portal the catalog holds. */
const DEFAULT_PORTAL = AI_KNOWLEDGE_PORTAL_OPTIONS[0]?.value ?? 'diocese'

/** A draft that was already open when a new one was asked for: its id and the API's message. */
interface ExistingDraft {
  versionId: number
  message: string
}

/**
 * The knowledge versions of one portal (menu "AI Knowledge", feature 24, staff only): paged, sorted and filtered on the server. The column ids are the sort keys the API whitelists
 * (`VersionNumber`, `Status`, `CreatedAt`); the search matches the start of the build label. The Published version, the only one the chat reads, has the green badge. "Open" shows a version's pages,
 * glossary and changes; "Create Draft" (write right) opens a new draft of the chosen portal.
 */
export default function AIKnowledgeListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(AI_KNOWLEDGE_PATHS.list)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [portal, setPortal] = useState<string>(DEFAULT_PORTAL)
  const [status, setStatus] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)
  const [existing, setExisting] = useState<ExistingDraft | null>(null)
  //#endregion

  //#region Functions
  // The server data follows the table state and the filters (the query key holds the whole query).
  const query: AIKnowledgeVersionQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    portalCode: portal,
    status: toPositiveInt(status),
  }
  const { data, isLoading, isFetching, error } = useAIKnowledgeVersionList(query)
  //#endregion

  //#region Handlers
  const openVersion = useCallback((versionId: number) => { void navigate(AI_KNOWLEDGE_PATHS.version, { state: { versionId } }) }, [navigate])

  /** A filter changes: every change returns to the first page and clears the note about an open draft. */
  const resetPage = () => {
    setState((current) => ({ ...current, pageIndex: 0 }))
    setExisting(null)
  }

  const handlePortalChange = (value: string | null) => {
    setPortal(value ?? DEFAULT_PORTAL)
    resetPage()
  }

  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    resetPage()
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeVersion>[]>(() => [
    { id: 'VersionNumber', header: 'Version', accessorKey: 'versionNumber', meta: { align: 'right' } },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (row) => row.status,
      cell: ({ row }) => <AIKnowledgeStatusBadge status={row.original.status} />,
    },
    { id: 'buildLabel', header: 'Build Label', accessorFn: (row) => row.buildLabel ?? '-', enableSorting: false },
    { id: 'pageCount', header: 'Pages', accessorFn: (row) => row.pageCount ?? '-', enableSorting: false, meta: { align: 'right' } },
    { id: 'termCount', header: 'Terms', accessorFn: (row) => row.termCount ?? '-', enableSorting: false, meta: { align: 'right' } },
    { id: 'CreatedAt', header: 'Created', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'publishedAt', header: 'Published', accessorFn: (row) => formatUtcDateTime(row.publishedAt), enableSorting: false },
    { id: 'closedAt', header: 'Closed', accessorFn: (row) => formatUtcDateTime(row.closedAt), enableSorting: false },
    actionsColumn<AIKnowledgeVersion>((row) => [
      { key: 'open', id: 'menuItemOpenAIKnowledgeVersion', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { openVersion(row.id) } },
    ], (row) => `Version ${String(row.versionNumber)}`),
  ], [openVersion])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnViewOutOfDatePages" variant="outline" startIcon={<Icon as={AlertTriangle} />} onClick={() => { void navigate(AI_KNOWLEDGE_PATHS.freshness) }}>View Out Of Date Pages</Button>
            <Show when={access.canWrite}>
              <Button id="btnCreateAIKnowledgeDraftOpen" startIcon={<Icon as={Plus} />} onClick={() => { setCreating(true) }}>Create Draft</Button>
            </Show>
          </Row>
        }
      />
      <AIKnowledgeFreshnessStrip pageTitle={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={existing}>
        <Alert tone="warning" title={PAGE_TITLE}>
          <Row gap={3}>
            <Text as="span">{existing?.message}</Text>
            <Button id="btnOpenExistingAIKnowledgeDraft" size="sm" variant="outline" onClick={() => { if (existing) openVersion(existing.versionId) }}>Open Existing Draft</Button>
          </Row>
        </Alert>
      </Show>
      <FilterBar>
        <Select id="filterKnowledgePortal" label="Portal" placeholder="Select portal" searchable={false} clearable={false} value={portal} options={[...AI_KNOWLEDGE_PORTAL_OPTIONS]} onChange={handlePortalChange} />
        <Select id="filterKnowledgeStatus" label="Status" placeholder="All Statuses" searchable={false} value={status} options={[...AI_KNOWLEDGE_STATUS_OPTIONS]} onChange={handleStatusChange} />
      </FilterBar>
      <DataTable
        id="tblAIKnowledgeVersions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Versions Found"
        emptyDescription={access.canWrite ? `The ${aiKnowledgePortalLabel(portal)} portal has no matching version. Try another filter, or create a draft.` : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {creating ? (
        <AIKnowledgeDraftModal
          portalCode={portal}
          pageTitle={PAGE_TITLE}
          onCreated={(versionId) => { setCreating(false); openVersion(versionId) }}
          onExisting={(versionId, message) => { setCreating(false); setExisting({ versionId, message }) }}
          onClose={() => { setCreating(false) }}
        />
      ) : null}
    </Stack>
  )
  //#endregion
}
