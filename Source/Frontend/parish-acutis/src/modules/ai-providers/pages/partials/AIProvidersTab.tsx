import { useMemo, useState } from 'react'
import { Pencil } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useAIProviderCatalog } from '../../hooks/useAIProviders'
import type { AIProviderRow } from '../../types/AIProvider.types'
import { aiProviderKindLabel } from '../../utils/aiProviderUtils'
import { AIProviderModal } from './AIProviderModal'

export interface AIProvidersTabProps {
  canWrite: boolean
  pageTitle: string
}

/** The Providers section: the providers of the catalog (a short, bounded list shown by the client table) with the edit dialog for the name, the base URL and the active flag. */
export function AIProvidersTab({ canWrite, pageTitle }: AIProvidersTabProps) {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useAIProviderCatalog()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<AIProviderRow | null>(null)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIProviderRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'kind', header: 'Kind', accessorFn: (row) => aiProviderKindLabel(row.kind) },
    { id: 'baseUrl', header: 'Base URL', accessorFn: (row) => row.baseUrl ?? '-' },
    {
      id: 'hasAdapter',
      header: 'Adapter',
      accessorFn: (row) => (row.hasAdapter ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.hasAdapter ? 'success' : 'neutral'}>{row.original.hasAdapter ? 'Yes' : 'No'}</Badge>,
    },
    {
      id: 'isActive',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Yes' : 'No'}</Badge>,
    },
    { id: 'modelCount', header: 'Models', accessorKey: 'modelCount', meta: { align: 'right' } },
    { id: 'activeModelCount', header: 'Active Models', accessorKey: 'activeModelCount', meta: { align: 'right' } },
    { id: 'updatedAt', header: 'Updated', accessorFn: (row) => formatUtcDateTime(row.updatedAt) },
    actionsColumn<AIProviderRow>((row) => canWrite
      ? [{ key: 'edit', id: 'menuItemEditAIProvider', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } }]
      : []),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAIProviders"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No AI Providers Found"
        emptyDescription="Try a different search."
      />
      <AIProviderModal row={editing} pageTitle={pageTitle} onClose={() => { setEditing(null) }} />
    </Stack>
  )
  //#endregion
}
