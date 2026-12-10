import { useMemo, useState } from 'react'
import { Archive, Eye, MessageSquareText, Pencil, Plus, Power, Undo2, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { loadAllAIFaqs, useAIFaqList, useUpdateAIFaqStatus } from '../hooks/useAIFaq'
import type { AIFaqListQuery, AIFaqRow } from '../types/AIFaq.types'
import {
  AI_FAQ_LANGUAGE_OPTIONS, AI_FAQ_PATHS, AI_FAQ_PORTAL_OPTIONS, AI_FAQ_STATUS_OPTIONS, AI_FAQ_STATUS_TONES, AI_FAQ_YES_NO_OPTIONS, aiFaqLanguageLabel, aiFaqPageLabel, aiFaqPortalLabel,
  aiFaqStatusLabel, toFaqFilterQuery, type AIFaqFilters,
} from '../utils/aiFaqUtils'
import { AI_FAQ_STATUS } from '../validators/AIFaq.validator'

const PAGE_TITLE = 'AI FAQ'

/** The filters before the person picks any: none. */
const NO_FILTERS: AIFaqFilters = { portalCode: null, language: null, status: null, needsReview: null }

/** The status actions of a row: the menu label and icon, and the confirmation text. The API's own message is shown after the call. */
const STATUS_ACTIONS: readonly { status: number; id: string; label: string; icon: AppIconComponent; title: string; message: string; tone: 'success' | 'warning' | 'primary' }[] = Object.freeze([
  { status: AI_FAQ_STATUS.active, id: 'menuItemActivateAIFaq', label: 'Activate', icon: Power, title: 'Activate FAQ Entry', message: 'Are you sure to activate this entry? The chat will answer this question from it with no model tokens.', tone: 'success' },
  { status: AI_FAQ_STATUS.retired, id: 'menuItemRetireAIFaq', label: 'Retire', icon: Archive, title: 'Retire FAQ Entry', message: 'Are you sure to retire this entry? The chat will stop answering from it and ask the model again.', tone: 'warning' },
  { status: AI_FAQ_STATUS.draft, id: 'menuItemSetToDraftAIFaq', label: 'Set To Draft', icon: Undo2, title: 'Set FAQ Entry To Draft', message: 'Are you sure to set this entry back to draft? The chat will stop answering from it until it is activated again.', tone: 'primary' },
] as const)

/**
 * The FAQ answer store (menu "AI FAQ", feature 26, staff only): the entries the chat answers from with no model tokens, paged, sorted, searched and filtered on the server. A person with the
 * Read/Write right can add and edit an entry and activate, retire or set it back to draft; a Read Only person can only open an entry. There is no delete: an entry is retired. The Top Questions
 * button opens the list of the most asked questions, where an entry can be made from a question.
 */
export default function AIFaqListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(AI_FAQ_PATHS.list)
  const updateStatus = useUpdateAIFaqStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<AIFaqFilters>(NO_FILTERS)
  const [pending, setPending] = useState<{ row: AIFaqRow; status: number } | null>(null)
  //#endregion

  //#region Functions
  // The server data follows the table state and the filters (the query key holds the whole query).
  const query: AIFaqListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    ...toFaqFilterQuery(filters),
  }
  const { data, isLoading, isFetching, error } = useAIFaqList(query)
  const pendingAction = STATUS_ACTIONS.find((action) => action.status === pending?.status)
  //#endregion

  //#region Handlers
  /** A filter select: a cleared select shows every row; every change returns to the first page. */
  const handleFilterChange = (name: keyof AIFaqFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmStatus = async () => {
    if (!pending) return
    try {
      notify.result(PAGE_TITLE, await updateStatus.mutateAsync({ id: pending.row.id, status: pending.status }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    } finally {
      setPending(null)
    }
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIFaqRow>[]>(() => [
    { id: 'QuestionText', header: 'Question', accessorKey: 'questionText' },
    { id: 'portalCode', header: 'Portal', accessorFn: (row) => aiFaqPortalLabel(row.portalCode), enableSorting: false },
    { id: 'routePath', header: 'Page', accessorFn: (row) => aiFaqPageLabel(row.routePath), enableSorting: false },
    { id: 'language', header: 'Language', accessorFn: (row) => aiFaqLanguageLabel(row.language), enableSorting: false },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (row) => aiFaqStatusLabel(row.status),
      cell: ({ row }) => <Badge tone={AI_FAQ_STATUS_TONES[row.original.status] ?? 'neutral'} dot>{aiFaqStatusLabel(row.original.status)}</Badge>,
    },
    { id: 'HitCount', header: 'Hits', accessorFn: (row) => formatInteger(row.hitCount), meta: { align: 'right' } },
    { id: 'savedTokensTotal', header: 'Tokens Saved', accessorFn: (row) => formatInteger(row.savedTokensTotal), enableSorting: false, meta: { align: 'right' } },
    { id: 'LastHitAt', header: 'Last Used', accessorFn: (row) => formatUtcDateTime(row.lastHitAt) },
    {
      id: 'needsReview',
      header: 'Needs Review',
      accessorFn: (row) => (row.needsReview ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.needsReview ? <Badge tone="warning">Needs Review</Badge> : '-'),
      enableSorting: false,
    },
    actionsColumn<AIFaqRow>((row) => [
      access.canWrite
        ? { key: 'edit', id: 'menuItemEditAIFaq', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(AI_FAQ_PATHS.edit, { state: { id: row.id } }) } }
        : { key: 'view', id: 'menuItemViewAIFaq', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(AI_FAQ_PATHS.edit, { state: { id: row.id } }) } },
      ...(access.canWrite
        ? STATUS_ACTIONS.filter((action) => action.status !== row.status).map((action) => ({
          key: `status${String(action.status)}`,
          id: action.id,
          label: action.label,
          icon: <Icon as={action.icon} />,
          onSelect: () => { setPending({ row, status: action.status }) },
        }))
        : []),
    ], (row) => row.questionText),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnAIFaqTopQuestions" variant="outline" startIcon={<Icon as={MessageSquareText} />} onClick={() => { void navigate(AI_FAQ_PATHS.questions) }}>Top Questions</Button>
            <Show when={access.canWrite}>
              <Button id="btnAddAIFaq" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(AI_FAQ_PATHS.add) }}>Add FAQ</Button>
            </Show>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterAIFaqPortal" label="Portal" placeholder="All Portals" searchable={false} value={filters.portalCode} options={[...AI_FAQ_PORTAL_OPTIONS]} onChange={handleFilterChange('portalCode')} />
        <Select id="filterAIFaqLanguage" label="Language" placeholder="All Languages" searchable={false} value={filters.language} options={[...AI_FAQ_LANGUAGE_OPTIONS]} onChange={handleFilterChange('language')} />
        <Select id="filterAIFaqStatus" label="Status" placeholder="All Statuses" searchable={false} value={filters.status} options={[...AI_FAQ_STATUS_OPTIONS]} onChange={handleFilterChange('status')} />
        <Select id="filterAIFaqNeedsReview" label="Needs Review" placeholder="Any" searchable={false} value={filters.needsReview} options={[...AI_FAQ_YES_NO_OPTIONS]} onChange={handleFilterChange('needsReview')} />
      </FilterBar>
      <DataTable
        id="tblAIFaq"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-faq"
        emptyTitle="No FAQ Entries Found"
        emptyDescription="Try a different search or filter, or add an entry."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllAIFaqs(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgAIFaqStatus"
        open={pending !== null}
        title={pendingAction?.title ?? PAGE_TITLE}
        message={pendingAction?.message ?? ''}
        recordName={pending?.row.questionText}
        confirmLabel={pendingAction?.label}
        tone={pendingAction?.tone}
        loading={updateStatus.isPending}
        onConfirm={() => { void confirmStatus() }}
        onCancel={() => { setPending(null) }}
      />
    </Stack>
  )
  //#endregion
}
