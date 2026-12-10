import { useMemo, useState } from 'react'
import { Eye, History, Pencil, Power, PowerOff } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { loadAllAIRules, useAIRuleList, useUpdateAIRuleStatus } from '../../hooks/useAIRules'
import type { AIRuleListQuery, AIRuleRow } from '../../types/AIRule.types'
import {
  AI_RULE_CATEGORY_OPTIONS, AI_RULE_EFFECT_OPTIONS, AI_RULE_EFFECT_TONES, AI_RULE_PATHS, AI_RULE_PORTAL_OPTIONS, AI_RULE_SUBJECT_OPTIONS, AI_RULE_YES_NO_OPTIONS, aiRuleAppliesToText, aiRuleCategoryLabel,
  aiRuleEffectLabel, aiRulePortalLabel, toRuleFilterQuery, type AIRuleFilters,
} from '../../utils/aiRuleUtils'
import { AIRuleDetailModal } from './AIRuleDetailModal'
import { AIRuleHistoryModal } from './AIRuleHistoryModal'

/** How many characters of the instruction a grid cell shows; the details dialog shows the whole text. */
const INSTRUCTION_PREVIEW_LENGTH = 80

/** The filters before the person picks any: none. */
const NO_FILTERS: AIRuleFilters = { category: null, effect: null, subject: null, portalScope: null, isActive: null, isLocked: null }

export interface AIRulesTabProps {
  canWrite: boolean
  pageTitle: string
}

/**
 * The Rules section: the guardrail rules, paged, sorted, searched and filtered on the server. The column ids are the sort keys the API whitelists (`Code`, `Category`, `Effect`); the search matches the
 * start of the code. A locked rule (the baseline) can only be viewed: it has no Edit and no Activate or Deactivate action. There is no delete.
 */
export function AIRulesTab({ canWrite, pageTitle }: AIRulesTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const updateStatus = useUpdateAIRuleStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<AIRuleFilters>(NO_FILTERS)
  const [pending, setPending] = useState<AIRuleRow | null>(null)
  const [viewingId, setViewingId] = useState<number | null>(null)
  const [history, setHistory] = useState<AIRuleRow | null>(null)
  //#endregion

  //#region Functions
  // The server data follows the table state and the filters (the query key holds the whole query).
  const query: AIRuleListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    ...toRuleFilterQuery(filters),
  }
  const { data, isLoading, isFetching, error } = useAIRuleList(query)
  const isDeactivating = pending?.isActive === true
  //#endregion

  //#region Handlers
  /** A filter select: a cleared select shows every row; every change returns to the first page. */
  const handleFilterChange = (name: keyof AIRuleFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmStatus = async () => {
    if (!pending) return
    try {
      notify.result(pageTitle, await updateStatus.mutateAsync({ id: pending.id, isActive: !pending.isActive }))
    } catch (e) {
      notify.failure(pageTitle, e)
    } finally {
      setPending(null)
    }
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIRuleRow>[]>(() => [
    { id: 'Code', header: 'Code', accessorKey: 'code' },
    { id: 'Category', header: 'Category', accessorFn: (row) => aiRuleCategoryLabel(row.category) },
    {
      id: 'Effect',
      header: 'Effect',
      accessorFn: (row) => aiRuleEffectLabel(row.effect),
      cell: ({ row }) => <Badge tone={AI_RULE_EFFECT_TONES[row.original.effect] ?? 'neutral'}>{aiRuleEffectLabel(row.original.effect)}</Badge>,
    },
    { id: 'subject', header: 'Subject', accessorKey: 'subject', enableSorting: false },
    { id: 'portalScope', header: 'Portal', accessorFn: (row) => aiRulePortalLabel(row.portalScope), enableSorting: false },
    { id: 'appliesTo', header: 'Applies To', accessorFn: (row) => aiRuleAppliesToText(row), enableSorting: false },
    { id: 'instructionEn', header: 'Instruction', accessorFn: (row) => shortenText(row.instructionEn, INSTRUCTION_PREVIEW_LENGTH), enableSorting: false },
    {
      id: 'isLocked',
      header: 'Locked',
      accessorFn: (row) => (row.isLocked ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isLocked ? <Badge tone="gold">Locked</Badge> : '-'),
      enableSorting: false,
    },
    {
      id: 'isActive',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Yes' : 'No'}</Badge>,
      enableSorting: false,
    },
    { id: 'version', header: 'Version', accessorKey: 'version', enableSorting: false, meta: { align: 'right' } },
    { id: 'updatedAt', header: 'Updated', accessorFn: (row) => formatUtcDateTime(row.updatedAt), enableSorting: false },
    actionsColumn<AIRuleRow>((row) => [
      { key: 'view', id: 'menuItemViewAIRule', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewingId(row.id) } },
      { key: 'history', id: 'menuItemHistoryAIRule', label: 'History', icon: <Icon as={History} />, onSelect: () => { setHistory(row) } },
      ...(canWrite && !row.isLocked
        ? [{ key: 'edit', id: 'menuItemEditAIRule', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(AI_RULE_PATHS.edit, { state: { id: row.id } }) } }]
        : []),
      ...(canWrite && !row.isLocked
        ? [row.isActive
          ? { key: 'deactivate', id: 'menuItemDeactivateAIRule', label: 'Deactivate', icon: <Icon as={PowerOff} />, onSelect: () => { setPending(row) } }
          : { key: 'activate', id: 'menuItemActivateAIRule', label: 'Activate', icon: <Icon as={Power} />, onSelect: () => { setPending(row) } }]
        : []),
    ], (row) => row.code),
  ], [navigate, canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterRuleCategory" label="Category" placeholder="All Categories" searchable={false} value={filters.category} options={[...AI_RULE_CATEGORY_OPTIONS]} onChange={handleFilterChange('category')} />
        <Select id="filterRuleEffect" label="Effect" placeholder="All Effects" searchable={false} value={filters.effect} options={[...AI_RULE_EFFECT_OPTIONS]} onChange={handleFilterChange('effect')} />
        <Select id="filterRuleSubject" label="Subject" placeholder="All Subjects" searchable={false} value={filters.subject} options={[...AI_RULE_SUBJECT_OPTIONS]} onChange={handleFilterChange('subject')} />
        <Select id="filterRulePortal" label="Portal" placeholder="All Portals" searchable={false} value={filters.portalScope} options={[...AI_RULE_PORTAL_OPTIONS]} onChange={handleFilterChange('portalScope')} />
        <Select id="filterRuleActive" label="Active" placeholder="Any" searchable={false} value={filters.isActive} options={[...AI_RULE_YES_NO_OPTIONS]} onChange={handleFilterChange('isActive')} />
        <Select id="filterRuleLocked" label="Locked" placeholder="Any" searchable={false} value={filters.isLocked} options={[...AI_RULE_YES_NO_OPTIONS]} onChange={handleFilterChange('isLocked')} />
      </FilterBar>
      <DataTable
        id="tblAIRules"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-rules"
        emptyTitle="No AI Rules Found"
        emptyDescription="Try a different search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllAIRules(query), onError: (e) => { notify.failure(pageTitle, e) } }}
      />
      <ConfirmDialog
        id="dlgAIRuleStatus"
        open={pending !== null}
        title={isDeactivating ? 'Deactivate Rule' : 'Activate Rule'}
        message={isDeactivating ? 'Are you sure to deactivate this rule? The assistant will stop following it.' : 'Are you sure to activate this rule? The assistant will start following it.'}
        recordName={pending?.code}
        confirmLabel={isDeactivating ? 'Deactivate' : 'Activate'}
        tone={isDeactivating ? 'warning' : 'success'}
        loading={updateStatus.isPending}
        onConfirm={() => { void confirmStatus() }}
        onCancel={() => { setPending(null) }}
      />
      {viewingId !== null ? <AIRuleDetailModal id={viewingId} pageTitle={pageTitle} onClose={() => { setViewingId(null) }} /> : null}
      {history ? <AIRuleHistoryModal ruleId={history.id} ruleCode={history.code} pageTitle={pageTitle} onClose={() => { setHistory(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
