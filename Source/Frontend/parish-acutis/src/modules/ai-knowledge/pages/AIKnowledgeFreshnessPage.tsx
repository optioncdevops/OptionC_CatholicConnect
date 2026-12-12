import { useMemo, useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAIKnowledgeFreshnessList } from '../hooks/useAIKnowledge'
import type { AIKnowledgeFreshnessItem, AIKnowledgeFreshnessQuery } from '../types/AIKnowledge.types'
import {
  AI_KNOWLEDGE_FRESHNESS_HINT, AI_KNOWLEDGE_FRESHNESS_KIND_OPTIONS, AI_KNOWLEDGE_FRESHNESS_KIND_TONES, AI_KNOWLEDGE_PATHS, AI_KNOWLEDGE_PORTAL_OPTIONS,
} from '../utils/aiKnowledgeUtils'

const PAGE_TITLE = 'Out Of Date Pages'

/**
 * The pages the Published catalog must be worked on for (`/ai-knowledge-freshness`, menu "AI Knowledge", feature 24, staff only): the menu pages it does not cover, its pages whose menu row changed and
 * its pages with too little text. Paged, sorted and filtered on the server; the column ids are the sort keys the API whitelists (`Portal`, `Kind`, `Page`, `Route`, `Reason`).
 */
export default function AIKnowledgeFreshnessPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [portal, setPortal] = useState<string | null>(null)
  const [kind, setKind] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const query: AIKnowledgeFreshnessQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    portalCode: portal ?? undefined,
    kind: toPositiveInt(kind),
  }
  const { data, isLoading, isFetching, error } = useAIKnowledgeFreshnessList(query)
  //#endregion

  //#region Handlers
  /** A filter changes: every change returns to the first page. */
  const resetPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }

  const handlePortalChange = (value: string | null) => {
    setPortal(value)
    resetPage()
  }

  const handleKindChange = (value: string | null) => {
    setKind(value)
    resetPage()
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeFreshnessItem>[]>(() => [
    { id: 'Portal', header: 'Portal', accessorFn: (row) => row.portalName },
    {
      id: 'Kind',
      header: 'Kind',
      accessorFn: (row) => row.kind,
      cell: ({ row }) => <Badge tone={AI_KNOWLEDGE_FRESHNESS_KIND_TONES[row.original.kind] ?? 'neutral'} dot>{row.original.kindName}</Badge>,
    },
    { id: 'Page', header: 'Page', accessorFn: (row) => row.pageTitle },
    { id: 'Route', header: 'Route', accessorFn: (row) => row.routePath ?? '-' },
    { id: 'Reason', header: 'Reason', accessorFn: (row) => row.reason },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnBackToAIKnowledge" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(AI_KNOWLEDGE_PATHS.list) }}>Back</Button>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Text id="txtKnowledgeFreshnessHint" tone="muted">{AI_KNOWLEDGE_FRESHNESS_HINT}</Text>
      <FilterBar>
        <Select id="filterFreshnessPortal" label="Portal" placeholder="All Portals" searchable={false} value={portal} options={[...AI_KNOWLEDGE_PORTAL_OPTIONS]} onChange={handlePortalChange} />
        <Select id="filterFreshnessKind" label="Kind" placeholder="All Kinds" searchable={false} value={kind} options={[...AI_KNOWLEDGE_FRESHNESS_KIND_OPTIONS]} onChange={handleKindChange} />
      </FilterBar>
      <DataTable
        id="tblAIKnowledgeFreshness"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => row.rowKey}
        loading={isLoading || isFetching}
        emptyTitle="No Out Of Date Pages"
        emptyDescription="Every page of the Published catalog matches the portal menu."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
