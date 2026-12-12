import { useCallback, useMemo, useState } from 'react'
import { ArrowLeft, Ban, Eye, MessageSquareText, Pencil, Plus, Undo2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { loadAllAIQuestions, useAIQuestionList, useDismissAIQuestion, usePromoteAIQuestion } from '../hooks/useAIFaq'
import type { AIQuestionListQuery, AIQuestionRow } from '../types/AIFaq.types'
import {
  AI_FAQ_LANGUAGE_OPTIONS, AI_FAQ_PATHS, AI_FAQ_PORTAL_OPTIONS, aiFaqLanguageLabel, aiFaqPageLabel, aiFaqPortalLabel, toQuestionFilterQuery, type AIQuestionFilters,
} from '../utils/aiFaqUtils'
import { AIQuestionAnswerModal } from './partials/AIQuestionAnswerModal'

const PAGE_TITLE = 'Top Questions'

/** The list starts with the questions asked most; the column id is the sort key the API whitelists. */
const INITIAL_QUESTION_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'AskCount', desc: true }] }

/** The filters before the person picks any: every question that is not dismissed. */
const NO_FILTERS: AIQuestionFilters = { portalCode: null, language: null, notPromoted: false, includeDismissed: false }

/**
 * The most asked questions of the chat (the second screen of the menu "AI FAQ", feature 26, staff only), paged and sorted on the server, most asked first. A person with the Read/Write right can make a
 * FAQ entry from a question (it opens in the edit form as a Draft) and dismiss a question or bring it back; anyone can read the sample answer. The right is the one of the AI FAQ page.
 */
export default function AIQuestionListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(AI_FAQ_PATHS.list)
  const { mutateAsync: promoteQuestion } = usePromoteAIQuestion()
  const { mutateAsync: dismissQuestion } = useDismissAIQuestion()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_QUESTION_STATE)
  const [filters, setFilters] = useState<AIQuestionFilters>(NO_FILTERS)
  const [viewingId, setViewingId] = useState<number | null>(null)
  //#endregion

  //#region Functions
  // The server data follows the table state and the filters (the query key holds the whole query).
  const query: AIQuestionListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    ...toQuestionFilterQuery(filters),
  }
  const { data, isLoading, isFetching, error } = useAIQuestionList(query)
  //#endregion

  //#region Handlers
  /** A filter control: every change returns to the first page. */
  const handleFilterChange = <K extends keyof AIQuestionFilters>(name: K) => (value: AIQuestionFilters[K]) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  /** Makes a Draft FAQ entry from the question and opens it in the edit form. */
  const handleMakeFaq = useCallback(async (row: AIQuestionRow) => {
    try {
      const result = await promoteQuestion({ id: row.id })
      notify.result(PAGE_TITLE, result)
      void navigate(AI_FAQ_PATHS.edit, { state: { id: result.data } })
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }, [promoteQuestion, navigate])

  /** Hides the question, or brings a dismissed one back. */
  const handleDismiss = useCallback(async (row: AIQuestionRow) => {
    try {
      notify.result(PAGE_TITLE, await dismissQuestion({ id: row.id, isDismissed: !row.isDismissed }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }, [dismissQuestion])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIQuestionRow>[]>(() => [
    { id: 'sampleQuestion', header: 'Question', accessorFn: (row) => row.sampleQuestion ?? '-', enableSorting: false },
    { id: 'portalCode', header: 'Portal', accessorFn: (row) => aiFaqPortalLabel(row.portalCode), enableSorting: false },
    { id: 'routePath', header: 'Page', accessorFn: (row) => aiFaqPageLabel(row.routePath), enableSorting: false },
    { id: 'language', header: 'Language', accessorFn: (row) => aiFaqLanguageLabel(row.language), enableSorting: false },
    { id: 'AskCount', header: 'Times Asked', accessorFn: (row) => formatInteger(row.askCount), meta: { align: 'right' } },
    { id: 'ModelAnswerCount', header: 'Answered By Model', accessorFn: (row) => formatInteger(row.modelAnswerCount), meta: { align: 'right' } },
    { id: 'FaqHitCount', header: 'Answered From FAQ', accessorFn: (row) => formatInteger(row.faqHitCount), meta: { align: 'right' } },
    { id: 'LastAskedAt', header: 'Last Asked', accessorFn: (row) => formatUtcDateTime(row.lastAskedAt) },
    {
      id: 'promotedFaqId',
      header: 'In FAQ',
      accessorFn: (row) => (row.promotedFaqId === null ? 'No' : 'Yes'),
      cell: ({ row }) => (row.original.promotedFaqId === null ? '-' : <Badge tone="success" dot>In FAQ</Badge>),
      enableSorting: false,
    },
    {
      id: 'isDismissed',
      header: 'Dismissed',
      accessorFn: (row) => (row.isDismissed ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isDismissed ? <Badge tone="neutral">Dismissed</Badge> : '-'),
      enableSorting: false,
    },
    actionsColumn<AIQuestionRow>((row) => [
      ...(row.promotedFaqId !== null
        ? [{
          key: 'openFaq',
          id: 'menuItemOpenAIFaq',
          label: access.canWrite ? 'Edit FAQ' : 'View FAQ',
          icon: <Icon as={access.canWrite ? Pencil : Eye} />,
          onSelect: () => { void navigate(AI_FAQ_PATHS.edit, { state: { id: row.promotedFaqId } }) },
        }]
        : []),
      ...(access.canWrite && row.promotedFaqId === null
        ? [{ key: 'makeFaq', id: 'menuItemMakeAIFaq', label: 'Make FAQ', icon: <Icon as={Plus} />, onSelect: () => { void handleMakeFaq(row) } }]
        : []),
      ...(row.hasSampleAnswer
        ? [{ key: 'sample', id: 'menuItemSampleAIQuestion', label: 'View Sample Answer', icon: <Icon as={MessageSquareText} />, onSelect: () => { setViewingId(row.id) } }]
        : []),
      ...(access.canWrite
        ? [row.isDismissed
          ? { key: 'restore', id: 'menuItemRestoreAIQuestion', label: 'Restore', icon: <Icon as={Undo2} />, onSelect: () => { void handleDismiss(row) } }
          : { key: 'dismiss', id: 'menuItemDismissAIQuestion', label: 'Dismiss', icon: <Icon as={Ban} />, onSelect: () => { void handleDismiss(row) } }]
        : []),
    ], (row) => row.sampleQuestion ?? ''),
  ], [navigate, access.canWrite, handleMakeFaq, handleDismiss])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnAIQuestionsBack" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(AI_FAQ_PATHS.list) }}>AI FAQ</Button>}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterAIQuestionPortal" label="Portal" placeholder="All Portals" searchable={false} value={filters.portalCode} options={[...AI_FAQ_PORTAL_OPTIONS]} onChange={handleFilterChange('portalCode')} />
        <Select id="filterAIQuestionLanguage" label="Language" placeholder="All Languages" searchable={false} value={filters.language} options={[...AI_FAQ_LANGUAGE_OPTIONS]} onChange={handleFilterChange('language')} />
        <CommonSwitch name="chkAIQuestionNotPromoted" label="Not Yet In FAQ" fieldAligned checked={filters.notPromoted} onCheckedChange={handleFilterChange('notPromoted')} />
        <CommonSwitch name="chkAIQuestionIncludeDismissed" label="Show Dismissed" fieldAligned checked={filters.includeDismissed} onCheckedChange={handleFilterChange('includeDismissed')} />
      </FilterBar>
      <DataTable
        id="tblAIQuestions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-top-questions"
        emptyTitle="No Questions Found"
        emptyDescription="Try a different search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllAIQuestions(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      {viewingId !== null ? <AIQuestionAnswerModal id={viewingId} pageTitle={PAGE_TITLE} onClose={() => { setViewingId(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
