import { useMemo, useState } from 'react'
import { Pencil, Plus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAIModels, useAIProviderCatalog } from '../../hooks/useAIProviders'
import type { AIModelRow } from '../../types/AIProvider.types'
import { AI_TOOL_CHAT_TONES, aiModelSizeLabel, aiTokenLimitText, aiToolChatLabel, providerOptions } from '../../utils/aiProviderUtils'
import { AIModelModal } from './AIModelModal'

export interface AIModelsTabProps {
  canWrite: boolean
  pageTitle: string
}

/** What the model dialog is open for: an add (`row` undefined) or an edit of `row`. */
interface ModelDialog {
  row?: AIModelRow
}

/** The Models section: the models of every provider or of the chosen one (a bounded list shown by the client table) with the add and edit dialog. */
export function AIModelsTab({ canWrite, pageTitle }: AIModelsTabProps) {
  //#region Hooks
  const providers = useAIProviderCatalog()
  //#endregion

  //#region States
  const [providerId, setProviderId] = useState<string | null>(null)
  const [dialog, setDialog] = useState<ModelDialog | null>(null)
  //#endregion

  //#region Functions
  const providerFilter = toPositiveInt(providerId)
  const { data, isLoading, isFetching, error } = useAIModels(providerFilter)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIModelRow>[]>(() => [
    { id: 'displayName', header: 'Name', accessorKey: 'displayName' },
    { id: 'modelCode', header: 'Model Code', accessorKey: 'modelCode' },
    { id: 'providerName', header: 'Provider', accessorKey: 'providerName' },
    { id: 'sizeTier', header: 'Size', accessorFn: (row) => aiModelSizeLabel(row.sizeTier) },
    { id: 'contextWindow', header: 'Context Window', accessorFn: (row) => aiTokenLimitText(row.contextWindow), meta: { align: 'right' } },
    { id: 'maxOutputTokens', header: 'Max Output Tokens', accessorFn: (row) => aiTokenLimitText(row.maxOutputTokens), meta: { align: 'right' } },
    { id: 'supportsTools', header: 'Tools', accessorFn: (row) => (row.supportsTools ? 'Yes' : 'No') },
    { id: 'supportsStreaming', header: 'Streaming', accessorFn: (row) => (row.supportsStreaming ? 'Yes' : 'No') },
    { id: 'supportsCaching', header: 'Caching', accessorFn: (row) => (row.supportsCaching ? 'Yes' : 'No') },
    { id: 'supportsThinking', header: 'Thinking', accessorFn: (row) => (row.supportsThinking ? 'Yes' : 'No') },
    {
      id: 'toolChatStatus',
      header: 'Tool Chat',
      accessorFn: (row) => aiToolChatLabel(row.toolChatStatus),
      cell: ({ row }) => <Badge tone={AI_TOOL_CHAT_TONES[row.original.toolChatStatus]}>{aiToolChatLabel(row.original.toolChatStatus)}</Badge>,
    },
    {
      id: 'isActive',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Yes' : 'No'}</Badge>,
    },
    { id: 'updatedAt', header: 'Updated', accessorFn: (row) => formatUtcDateTime(row.updatedAt) },
    ...(canWrite
      ? [actionsColumn<AIModelRow>((row) => [{ key: 'edit', id: 'menuItemEditAIModel', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ row }) } }])]
      : []),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="filterModelProvider"
          label="Provider"
          placeholder="All Providers"
          searchable={false}
          value={providerId}
          loading={providers.isLoading}
          options={providerOptions(providers.data ?? [])}
          error={providers.error ? errorMessage(providers.error) : undefined}
          onChange={setProviderId}
        />
      </FilterBar>
      <Show when={canWrite}>
        <Row justify="end">
          <Button id="btnAddAIModel" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({}) }}>Add AI Model</Button>
        </Row>
      </Show>
      <DataTable
        id="tblAIModels"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        initiallyHidden={['supportsStreaming', 'supportsCaching', 'supportsThinking', 'updatedAt']}
        emptyTitle="No AI Models Found"
        emptyDescription={canWrite ? 'Try a different search or provider, or add the first model.' : 'Try a different search or provider.'}
      />
      <AIModelModal open={dialog !== null} row={dialog?.row} providerId={providerFilter} pageTitle={pageTitle} onClose={() => { setDialog(null) }} />
    </Stack>
  )
  //#endregion
}
