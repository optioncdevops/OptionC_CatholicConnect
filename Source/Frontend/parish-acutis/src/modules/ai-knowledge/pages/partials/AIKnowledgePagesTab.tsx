import { useCallback, useMemo, useState } from 'react'
import { Eye, Filter, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useAIKnowledgePageList } from '../../hooks/useAIKnowledge'
import type { AIKnowledgePageQuery, AIKnowledgePageRow } from '../../types/AIKnowledge.types'
import { AI_KNOWLEDGE_PATHS, aiKnowledgeKindLabel } from '../../utils/aiKnowledgeUtils'

export interface AIKnowledgePagesTabProps {
  versionId: number
  pageTitle: string
}

/** The module whose pages are shown. */
interface ParentFilter {
  id: number
  title: string
}

/**
 * The Pages section: the modules and pages of one version, paged, sorted and searched on the server. The column ids are the sort keys the API whitelists (`Title`, `Route`, `Code`, `SortOrder`); the
 * search matches the start of a title, or the start of a route when it begins with "/". "View Pages" on a module shows only its pages.
 */
export function AIKnowledgePagesTab({ versionId, pageTitle }: AIKnowledgePagesTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [parent, setParent] = useState<ParentFilter | null>(null)
  //#endregion

  //#region Functions
  const query: AIKnowledgePageQuery = {
    versionId,
    parentId: parent?.id,
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useAIKnowledgePageList(query)
  //#endregion

  //#region Handlers
  /** Shows the pages of one module, or every page again; either returns to the first page. */
  const changeParent = useCallback((next: ParentFilter | null) => {
    setParent(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }, [])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgePageRow>[]>(() => [
    { id: 'Title', header: 'Title', accessorKey: 'titleEn' },
    { id: 'titleEs', header: 'Spanish Title', accessorKey: 'titleEs', enableSorting: false },
    { id: 'Route', header: 'Route', accessorFn: (row) => row.routePath ?? '-' },
    { id: 'Code', header: 'Code', accessorKey: 'code' },
    {
      id: 'kind',
      header: 'Kind',
      accessorFn: (row) => aiKnowledgeKindLabel(row.kind),
      cell: ({ row }) => <Badge tone={row.original.kind === 0 ? 'info' : 'neutral'}>{aiKnowledgeKindLabel(row.original.kind)}</Badge>,
      enableSorting: false,
    },
    { id: 'SortOrder', header: 'Sort Order', accessorKey: 'sortOrder', meta: { align: 'right' } },
    { id: 'packTokenEstimate', header: 'Pack Tokens', accessorFn: (row) => row.packTokenEstimate ?? '-', enableSorting: false, meta: { align: 'right' } },
    actionsColumn<AIKnowledgePageRow>((row) => [
      { key: 'open', id: 'menuItemOpenAIKnowledgePage', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { void navigate(AI_KNOWLEDGE_PATHS.page, { state: { versionId, pageCode: row.code } }) } },
      ...(row.kind === 0
        ? [{ key: 'children', id: 'menuItemViewAIKnowledgeModulePages', label: 'View Pages', icon: <Icon as={Filter} />, onSelect: () => { changeParent({ id: row.id, title: row.titleEn }) } }]
        : []),
    ], (row) => row.titleEn),
  ], [navigate, versionId, changeParent])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={parent}>
        <FilterBar>
          <FilterAction>
            <Badge tone="info">{`Module: ${parent?.title ?? ''}`}</Badge>
            <Button id="btnShowAllAIKnowledgePages" size="sm" variant="outline" startIcon={<Icon as={X} />} onClick={() => { changeParent(null) }}>Show All Pages</Button>
          </FilterAction>
        </FilterBar>
      </Show>
      <DataTable
        id="tblAIKnowledgePages"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Pages Found"
        emptyDescription="Try a different search. A search that starts with / matches the route."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
