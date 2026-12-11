import { useMemo, useState } from 'react'
import { Pencil, Plus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useAIModels, useAITokenWeights } from '../../hooks/useAIProviders'
import type { AITokenWeightRow } from '../../types/AIProvider.types'
import { aiWeightScopeText, aiWeightText, modelOptions } from '../../utils/aiProviderUtils'
import { AITokenWeightModal } from './AITokenWeightModal'

export interface AITokenWeightsTabProps {
  canWrite: boolean
  pageTitle: string
}

/** What the weight dialog is open for: an add (`row` undefined) or an edit of `row`. */
interface WeightDialog {
  row?: AITokenWeightRow
}

/** The Token Weights section: how much each kind of token counts toward a token limit, as the default row and the models that have their own (a bounded list shown by the client table). */
export function AITokenWeightsTab({ canWrite, pageTitle }: AITokenWeightsTabProps) {
  //#region Hooks
  const weights = useAITokenWeights()
  const models = useAIModels(undefined)
  //#endregion

  //#region States
  const [dialog, setDialog] = useState<WeightDialog | null>(null)
  //#endregion

  //#region Functions
  // The models without a weight row of their own are the ones an add can pick.
  const modelChoices = useMemo(() => {
    const taken = new Set((weights.data ?? []).map((row) => idToText(row.modelId)))
    return modelOptions((models.data ?? []).filter((model) => !taken.has(idToText(model.id))))
  }, [weights.data, models.data])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AITokenWeightRow>[]>(() => [
    { id: 'scope', header: 'Model', accessorFn: (row) => aiWeightScopeText(row) },
    { id: 'modelCode', header: 'Model Code', accessorFn: (row) => row.modelCode ?? '-' },
    { id: 'inputWeight', header: 'Input Weight', accessorFn: (row) => aiWeightText(row.inputWeight), meta: { align: 'right' } },
    { id: 'outputWeight', header: 'Output Weight', accessorFn: (row) => aiWeightText(row.outputWeight), meta: { align: 'right' } },
    { id: 'cacheWriteWeight', header: 'Cache Write Weight', accessorFn: (row) => aiWeightText(row.cacheWriteWeight), meta: { align: 'right' } },
    { id: 'cacheReadWeight', header: 'Cache Read Weight', accessorFn: (row) => aiWeightText(row.cacheReadWeight), meta: { align: 'right' } },
    { id: 'updatedAt', header: 'Updated', accessorFn: (row) => formatUtcDateTime(row.updatedAt) },
    actionsColumn<AITokenWeightRow>((row) => canWrite
      ? [{ key: 'edit', id: 'menuItemEditAITokenWeight', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ row }) } }]
      : []),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={weights.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(weights.error)}</Alert>
      </Show>
      <Show when={canWrite}>
        <Row justify="end">
          <Button id="btnAddAITokenWeight" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({}) }}>Add AI Token Weight</Button>
        </Row>
      </Show>
      <DataTable
        id="tblAITokenWeights"
        columns={columns}
        data={weights.data ?? []}
        getRowId={(row) => String(row.id)}
        loading={weights.isLoading || weights.isFetching}
        emptyTitle="No Token Weights Found"
        emptyDescription={canWrite ? 'Add the first token weight.' : 'No token weight is set yet.'}
      />
      <AITokenWeightModal open={dialog !== null} row={dialog?.row} modelChoices={modelChoices} pageTitle={pageTitle} onClose={() => { setDialog(null) }} />
    </Stack>
  )
  //#endregion
}
