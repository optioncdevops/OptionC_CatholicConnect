import { useMemo, useState } from 'react'
import { Eye, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useAIRuleHistory } from '../../hooks/useAIRules'
import type { AIRuleHistoryQuery, AIRuleHistoryRow } from '../../types/AIRule.types'
import { AIRuleHistoryChangeModal } from './AIRuleHistoryChangeModal'

/** How many characters of the before and after texts a grid cell shows; "View Change" shows the whole text. */
const PREVIEW_LENGTH = 60

export interface AIRuleHistoryModalProps {
  /** The rule whose history is shown. */
  ruleId: number
  /** The code of the rule, shown under the title. */
  ruleCode: string
  pageTitle: string
  onClose: () => void
}

/** "Rule History": the events of one rule (added, changed, switched on or off, a refused change), newest first, paged on the server. */
export function AIRuleHistoryModal({ ruleId, ruleCode, pageTitle, onClose }: AIRuleHistoryModalProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewing, setViewing] = useState<AIRuleHistoryRow | null>(null)
  //#endregion

  //#region Functions
  const query: AIRuleHistoryQuery = { id: ruleId, pageNumber: state.pageIndex + 1, pageSize: state.pageSize }
  const { data, isLoading, isFetching, error } = useAIRuleHistory(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIRuleHistoryRow>[]>(() => [
    { id: 'eventType', header: 'Event', accessorKey: 'eventType', enableSorting: false },
    { id: 'changedAt', header: 'Changed', accessorFn: (row) => formatUtcDateTime(row.changedAt), enableSorting: false },
    { id: 'changedBy', header: 'Changed By', accessorFn: (row) => row.changedBy ?? '-', enableSorting: false },
    { id: 'beforeJson', header: 'Before', accessorFn: (row) => shortenText(row.beforeJson, PREVIEW_LENGTH) || '-', enableSorting: false },
    { id: 'afterJson', header: 'After', accessorFn: (row) => shortenText(row.afterJson, PREVIEW_LENGTH) || '-', enableSorting: false },
    actionsColumn<AIRuleHistoryRow>((row) => [
      { key: 'view', id: 'menuItemViewAIRuleChange', label: 'View Change', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAIRuleHistory"
      open
      onClose={onClose}
      title="Rule History"
      description={ruleCode}
      size="2xl"
      footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIRuleHistory" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblAIRuleHistory"
          level="secondary"
          searchable={false}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          emptyTitle="No History Found"
          emptyDescription="This rule has no recorded events."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Stack>
      {viewing ? <AIRuleHistoryChangeModal row={viewing} onClose={() => { setViewing(null) }} /> : null}
    </Modal>
  )
  //#endregion
}
