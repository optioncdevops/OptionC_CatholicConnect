import { useCallback, useMemo, useState } from 'react'
import { Activity, Building, Pencil, Plus, Power, PowerOff } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllAIKeys, useAIKeyAccounts, useAIKeyList, useAIKeyProviders, useTestAIKey, useUpdateAIKeyStatus } from '../hooks/useAIKeys'
import type { AIKeyListQuery, AIKeyPendingStatus, AIKeyRow, AIKeyTestedKey } from '../types/AIKey.types'
import {
  AI_KEY_PATHS, AI_KEY_SOURCE_OPTIONS, AI_KEY_STATUS_OPTIONS, AI_KEY_STATUS_TONES, accountOptions, aiKeyLimitText, aiKeyModelsText, aiKeyRemainingText, aiKeySourceLabel, aiKeyStatusLabel, aiKeyUsedText, providerOptions,
} from '../utils/aiKeyUtils'
import { AI_KEY_ACTIVE_STATUS, AI_KEY_DISABLED_STATUS, AI_KEY_PLATFORM_SOURCE, canSetKeyStatus } from '../validators/AIKey.validator'
import { AIKeyEditModal } from './partials/AIKeyEditModal'
import { AIKeyTestModal } from './partials/AIKeyTestModal'
import { AIPlatformKeyModal } from './partials/AIPlatformKeyModal'

const PAGE_TITLE = 'AI Keys'

/** How many customers the customer select asks for at a time; the person narrows the list by typing (the API searches on the server). */
const ACCOUNT_CHOICE_PAGE_SIZE = 20

/** The sort key the customer list whitelists for the customer name. */
const ACCOUNT_SORT_KEY = 'TenantName'

/**
 * The AI keys, platform and client (menu "AI Keys", feature 22, staff only): paged, sorted, searched and filtered on the server, with the activate and disable actions. The column ids are
 * the sort keys the API whitelists (`CreatedAt`, `Label`, `AccountName`, `ProviderName`, `Status`, `LastValidatedOn`). A platform key is added here ("Add Platform Key", write right); a client key is added on the edit form of its customer (AI Customers),
 * which the "Open Customer" action opens; a key value is never shown. Each row shows its models, token limit, tokens used and tokens remaining; a platform key is edited with "Edit Key" (its label, its API key, its limit and its models; never its provider)
 * (write right): the limit belongs to the key and is shared by every customer linked to it. "Test Connection" (write right) sends a minimal request to the provider and shows the API's message and the outcome.
 */
export default function AIKeyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(AI_KEY_PATHS.list)
  const providers = useAIKeyProviders()
  const updateStatus = useUpdateAIKeyStatus()
  const { mutateAsync: runKeyTest, isPending: isTesting } = useTestAIKey()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [accountId, setAccountId] = useState<string | null>(null)
  const [providerId, setProviderId] = useState<string | null>(null)
  const [source, setSource] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [accountSearch, setAccountSearch] = useState('')
  const [pending, setPending] = useState<AIKeyPendingStatus | null>(null)
  const [tested, setTested] = useState<AIKeyTestedKey | null>(null)
  const [addingPlatformKey, setAddingPlatformKey] = useState(false)
  const [editingKey, setEditingKey] = useState<AIKeyRow | null>(null)
  //#endregion

  //#region Functions
  const debouncedAccountSearch = useDebounce(accountSearch, appConfig.searchDebounceMs)
  const accounts = useAIKeyAccounts({ pageNumber: 1, pageSize: ACCOUNT_CHOICE_PAGE_SIZE, search: debouncedAccountSearch || undefined, sortBy: ACCOUNT_SORT_KEY })
  // The server data follows the table state and the filters (the query key holds the whole query).
  const query: AIKeyListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    accountId: toPositiveInt(accountId),
    providerId: toPositiveInt(providerId),
    source: toPositiveInt(source),
    status: toPositiveInt(status),
  }
  const { data, isLoading, isFetching, error } = useAIKeyList(query)
  const isDisabling = pending?.status === AI_KEY_DISABLED_STATUS
  //#endregion

  //#region Handlers
  /** A filter select: a cleared select shows every row; every change returns to the first page. */
  const handleFilterChange = (set: (value: string | null) => void) => (value: string | null) => {
    set(value)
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

  /** Tests one key: the API's message goes to a toast (a refused key is a warning, a busy provider an error) and the outcome to the dialog; the list refetches either way. */
  const testConnection = useCallback(async (row: AIKeyRow) => {
    if (isTesting) return
    try {
      const result = await runKeyTest({ id: row.id })
      notify.result(PAGE_TITLE, result)
      setTested({ label: row.label, result: result.data })
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }, [isTesting, runKeyTest])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKeyRow>[]>(() => [
    { id: 'Label', header: 'Key', accessorKey: 'label' },
    { id: 'AccountName', header: 'Customer', accessorFn: (row) => row.accountName ?? '-' },
    { id: 'ProviderName', header: 'Provider', accessorKey: 'providerName' },
    { id: 'source', header: 'Source', accessorFn: (row) => aiKeySourceLabel(row.source), enableSorting: false },
    { id: 'last4', header: 'Last Four', accessorFn: (row) => row.last4 ?? '-', enableSorting: false },
    { id: 'models', header: 'Models', accessorFn: (row) => aiKeyModelsText(row.models), enableSorting: false },
    { id: 'tokenLimit', header: 'Token Limit', accessorFn: (row) => aiKeyLimitText(row.tokenLimit, row.limitPeriod), enableSorting: false, meta: { align: 'right' } },
    { id: 'tokensUsed', header: 'Used', accessorFn: (row) => aiKeyUsedText(row.tokensUsed), enableSorting: false, meta: { align: 'right' } },
    { id: 'tokensRemaining', header: 'Remaining', accessorFn: (row) => aiKeyRemainingText(row.tokensRemaining), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (row) => aiKeyStatusLabel(row.status),
      cell: ({ row }) => <Badge tone={AI_KEY_STATUS_TONES[row.original.status]} dot>{aiKeyStatusLabel(row.original.status)}</Badge>,
    },
    { id: 'LastValidatedOn', header: 'Last Validated', accessorFn: (row) => formatUtcDateTime(row.lastValidatedOn) },
    { id: 'expiresOn', header: 'Expires', accessorFn: (row) => formatUtcDateTime(row.expiresOn), enableSorting: false },
    { id: 'CreatedAt', header: 'Created', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    actionsColumn<AIKeyRow>((row) => [
      ...(access.canWrite && row.source === AI_KEY_PLATFORM_SOURCE
        ? [{ key: 'edit', id: 'menuItemEditAIKey', label: 'Edit Key', icon: <Icon as={Pencil} />, onSelect: () => { setEditingKey(row) } }]
        : []),
      ...(access.canWrite && canSetKeyStatus(row.status, AI_KEY_ACTIVE_STATUS)
        ? [{ key: 'activate', id: 'menuItemActivateAIKey', label: 'Activate', icon: <Icon as={Power} />, onSelect: () => { setPending({ row, status: AI_KEY_ACTIVE_STATUS }) } }]
        : []),
      ...(access.canWrite && canSetKeyStatus(row.status, AI_KEY_DISABLED_STATUS)
        ? [{ key: 'disable', id: 'menuItemDisableAIKey', label: 'Disable', icon: <Icon as={PowerOff} />, onSelect: () => { setPending({ row, status: AI_KEY_DISABLED_STATUS }) } }]
        : []),
      ...(access.canWrite
        ? [{ key: 'test', id: 'menuItemTestAIKey', label: 'Test Connection', icon: <Icon as={Activity} />, onSelect: () => { void testConnection(row) } }]
        : []),
      ...(row.accountId !== null
        ? [{ key: 'customer', id: 'menuItemOpenAICustomer', label: 'Open Customer', icon: <Icon as={Building} />, onSelect: () => { void navigate(AI_KEY_PATHS.customerEdit, { state: { id: row.accountId } }) } }]
        : []),
    ]),
  ], [navigate, access.canWrite, testConnection])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Platform keys, added here, and the own keys of customers. A client key is added on the customer's edit page."
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddAIPlatformKey" startIcon={<Icon as={Plus} />} onClick={() => { setAddingPlatformKey(true) }}>Add Platform Key</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="filterKeyAccount"
          label="Customer"
          placeholder="All Customers"
          value={accountId}
          loading={accounts.isFetching}
          options={accountOptions(accounts.data ?? [])}
          error={accounts.error ? errorMessage(accounts.error) : undefined}
          onSearch={setAccountSearch}
          onChange={handleFilterChange(setAccountId)}
        />
        <Select
          id="filterKeyProvider"
          label="Provider"
          placeholder="All Providers"
          searchable={false}
          value={providerId}
          loading={providers.isLoading}
          options={providerOptions(providers.data ?? [])}
          error={providers.error ? errorMessage(providers.error) : undefined}
          onChange={handleFilterChange(setProviderId)}
        />
        <Select id="filterKeySource" label="Source" placeholder="All Sources" searchable={false} value={source} options={[...AI_KEY_SOURCE_OPTIONS]} onChange={handleFilterChange(setSource)} />
        <Select id="filterKeyStatus" label="Status" placeholder="All Statuses" searchable={false} value={status} options={[...AI_KEY_STATUS_OPTIONS]} onChange={handleFilterChange(setStatus)} />
      </FilterBar>
      <DataTable
        id="tblAIKeys"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching || isTesting}
        exportFileName="ai-keys"
        emptyTitle="No AI Keys Found"
        emptyDescription="Try a different search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllAIKeys(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgAIKeyStatus"
        open={pending !== null}
        title={isDisabling ? 'Disable Key' : 'Activate Key'}
        message={isDisabling ? 'Are you sure to disable this key? Requests that use it will stop working.' : 'Are you sure to activate this key?'}
        recordName={pending?.row.label}
        confirmLabel={isDisabling ? 'Disable' : 'Activate'}
        tone={isDisabling ? 'warning' : 'success'}
        loading={updateStatus.isPending}
        onConfirm={() => { void confirmStatus() }}
        onCancel={() => { setPending(null) }}
      />
      <AIKeyEditModal row={editingKey} pageTitle={PAGE_TITLE} onClose={() => { setEditingKey(null) }} />
      <AIPlatformKeyModal open={addingPlatformKey} pageTitle={PAGE_TITLE} onClose={() => { setAddingPlatformKey(false) }} />
      {tested ? <AIKeyTestModal keyLabel={tested.label} result={tested.result} onClose={() => { setTested(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
