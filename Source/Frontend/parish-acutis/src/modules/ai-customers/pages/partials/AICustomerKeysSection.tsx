import { useCallback, useMemo } from 'react'
import { Activity, Link, Pencil, Plus, Power, PowerOff, Trash2, XCircle } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FormSection } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useUpdateAIAccountPlatformKey, useUpdateAICustomerKeyStatus } from '../../hooks/useAICustomers'
import type { AICustomerKeyRow, AICustomerKeySettableStatus } from '../../types/AICustomer.types'
import { aiCustomerKeyLimitText, aiCustomerKeyModelsText, aiCustomerKeyRemainingText, aiCustomerKeyRowStatus, aiCustomerKeyTypeLabel, aiCustomerKeyUsedText, aiCustomerMaskedKey } from '../../utils/aiCustomerUtils'
import { AI_CUSTOMER_KEY_SOURCE, AI_CUSTOMER_KEY_STATUS, canSetKeyStatus } from '../../validators/AICustomer.validator'

export interface AICustomerKeysSectionProps {
  /** The saved keys and the pending ones (Add page), as the table rows. */
  rows: AICustomerKeyRow[]
  /** The saved customer (Edit page); undefined on the Add page. */
  accountId?: number
  loading: boolean
  /** The message of a failed load of the keys (the API's text), or null. */
  error: string | null
  onRetry: () => void
  canWrite: boolean
  pageTitle: string
  onAdd: () => void
  onTest: (row: AICustomerKeyRow) => void
  /** Opens Edit Key for a saved own key. */
  onEdit: (row: AICustomerKeyRow) => void
  onRemovePending: (seq: number) => void
}

/**
 * The "Keys" table of the customer form: the own keys and the platform keys linked to the customer, and on the Add page the keys added but not saved yet ("Not Saved Yet"). A key is never shown, only its
 * last four characters. Each row shows its models, token limit, tokens used and tokens remaining. Writers get "Add Key" in the header and a row menu: an own key can have its limit and models edited, be tested,
 * disabled and enabled, a platform key unlinked and linked (its limit belongs to the key and is shared by every customer linked to it, so it is shown here read-only and edited on the AI Keys screen), a pending key removed. The dialogs
 * (Add Key, Edit Key, Test Connection) are drawn by the page, outside the customer form.
 */
export function AICustomerKeysSection({ rows, accountId, loading, error, onRetry, canWrite, pageTitle, onAdd, onTest, onEdit, onRemovePending }: AICustomerKeysSectionProps) {
  //#region Hooks
  const { mutateAsync: setKeyStatus, isPending: isSettingStatus } = useUpdateAICustomerKeyStatus()
  const { mutateAsync: setKeyLink, isPending: isSettingLink } = useUpdateAIAccountPlatformKey()
  //#endregion

  //#region Handlers
  /** Enables or disables an own key; the API's message goes to a toast and the table refetches. */
  const changeStatus = useCallback(async (row: AICustomerKeyRow, status: AICustomerKeySettableStatus) => {
    if (row.keyId === null) return
    try {
      notify.result(pageTitle, await setKeyStatus({ id: row.keyId, status }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }, [pageTitle, setKeyStatus])

  /** Links a platform key on or off for the customer. */
  const changeLink = useCallback(async (row: AICustomerKeyRow, isActive: boolean) => {
    if (row.keyId === null || accountId === undefined) return
    try {
      notify.result(pageTitle, await setKeyLink({ accountId, credentialId: row.keyId, isActive }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }, [accountId, pageTitle, setKeyLink])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AICustomerKeyRow>[]>(() => [
    { id: 'providerName', header: 'Provider', accessorKey: 'providerName' },
    { id: 'type', header: 'Type', accessorFn: (row) => aiCustomerKeyTypeLabel(row.source) },
    { id: 'label', header: 'Label', accessorFn: (row) => row.label ?? '-' },
    { id: 'key', header: 'Key', accessorFn: (row) => aiCustomerMaskedKey(row.last4) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => aiCustomerKeyRowStatus(row).label,
      cell: ({ row }) => <Badge tone={aiCustomerKeyRowStatus(row.original).tone} dot>{aiCustomerKeyRowStatus(row.original).label}</Badge>,
    },
    { id: 'models', header: 'Models', accessorFn: (row) => aiCustomerKeyModelsText(row.modelNames) },
    { id: 'tokenLimit', header: 'Token Limit', accessorFn: (row) => aiCustomerKeyLimitText(row.tokenLimit, row.limitPeriod), meta: { align: 'right' } },
    { id: 'tokensUsed', header: 'Used', accessorFn: (row) => aiCustomerKeyUsedText(row.tokensUsed), meta: { align: 'right' } },
    { id: 'tokensRemaining', header: 'Remaining', accessorFn: (row) => aiCustomerKeyRemainingText(row.tokensRemaining), meta: { align: 'right' } },
    {
      id: 'inUse',
      header: 'In Use',
      accessorFn: (row) => (row.usedForProvider ? 'In Use' : '-'),
      cell: ({ row }) => (row.original.usedForProvider ? <Badge tone="success">In Use</Badge> : '-'),
    },
    { id: 'checked', header: 'Checked', accessorFn: (row) => formatUtcDateTime(row.lastValidatedOn) },
    ...(canWrite
      ? [
          actionsColumn<AICustomerKeyRow>((row) => {
            if (row.pendingSeq !== null) {
              const { pendingSeq } = row
              return [{ key: 'remove', id: 'menuItemRemoveAICustomerKey', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onRemovePending(pendingSeq) } }]
            }
            if (row.source === AI_CUSTOMER_KEY_SOURCE.platform) {
              return row.isLinkActive
                ? [{ key: 'unlink', id: 'menuItemUnlinkAICustomerKey', label: 'Unlink', icon: <Icon as={XCircle} />, onSelect: () => { void changeLink(row, false) } }]
                : [{ key: 'link', id: 'menuItemLinkAICustomerKey', label: 'Link', icon: <Icon as={Link} />, onSelect: () => { void changeLink(row, true) } }]
            }
            const status = row.status ?? 0
            return [
              { key: 'edit', id: 'menuItemEditAICustomerKey', label: 'Edit Key', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(row) } },
              { key: 'test', id: 'menuItemTestAICustomerKey', label: 'Test Connection', icon: <Icon as={Activity} />, onSelect: () => { onTest(row) } },
              ...(canSetKeyStatus(status, AI_CUSTOMER_KEY_STATUS.disabled)
                ? [{ key: 'disable', id: 'menuItemDisableAICustomerKey', label: 'Disable', icon: <Icon as={PowerOff} />, onSelect: () => { void changeStatus(row, AI_CUSTOMER_KEY_STATUS.disabled) } }]
                : []),
              ...(canSetKeyStatus(status, AI_CUSTOMER_KEY_STATUS.active)
                ? [{ key: 'enable', id: 'menuItemEnableAICustomerKey', label: 'Enable', icon: <Icon as={Power} />, onSelect: () => { void changeStatus(row, AI_CUSTOMER_KEY_STATUS.active) } }]
                : []),
            ]
          }),
        ]
      : []),
  ], [canWrite, changeLink, changeStatus, onTest, onEdit, onRemovePending])
  //#endregion

  //#region Render
  return (
    <FormSection
      id="sectionKeys"
      level="secondary"
      title="Keys"
      actions={
        <Show when={canWrite}>
          <Button id="btnAddAICustomerKey" startIcon={<Icon as={Plus} />} onClick={onAdd}>Add Key</Button>
        </Show>
      }
    >
      <DataTable
        id="tblAICustomerKeys"
        embedded
        columns={columns}
        data={rows}
        getRowId={(row) => row.rowId}
        loading={loading || isSettingStatus || isSettingLink}
        searchable={false}
        columnMenu={false}
        error={error}
        onRetry={onRetry}
        emptyTitle="No Keys Added Yet"
        emptyDescription={canWrite ? 'Use Add Key to add an own key or to link a platform key.' : 'This customer has no keys.'}
      />
    </FormSection>
  )
  //#endregion
}
