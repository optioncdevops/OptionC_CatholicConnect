import { useCallback, useMemo, useState } from 'react'
import { notify } from '@app/components/feedback'
import { Select, type FieldOption } from '@app/components/formControls'
import { RefreshCw } from '@app/components/icons/fontAwesome'
import { FilterAction, FilterBar, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCfrSyncList, useCfrSyncRun, useCfrSyncStatus } from '../../hooks/useCfrSync'
import type { CfrSyncListItem, CfrSyncPending, CfrSyncRunOptions, CfrSyncRunOutcome } from '../../types/CfrSync.types'
import { CFR_SYNC_ALL_STATUSES, cfrSyncRowName, cfrSyncStatusOptions, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { CFR_SYNC_LIMITS, CFR_SYNC_MESSAGES } from '../../validators/CfrSync.validator'
import { CfrSyncConfirmDialog } from './CfrSyncConfirmDialog'
import { CfrSyncListCard } from './CfrSyncListCard'
import { CfrSyncRunPanel } from './CfrSyncRunPanel'

/** How many enabled organizations the select shows for the text typed in it (the rest is reached by typing more). */
const PICKER_SIZE = 50

/** The milliseconds the select waits after the last key before it asks the API. */
const PICKER_DEBOUNCE_MS = 300

/** The organization and the status the table is filtered on, set by the Filter button. */
interface AppliedFilter {
  organization: FieldOption
  status: string
}

interface CfrSyncUsersViewProps {
  /** The kind of the page and everything that differs between Diocese and Parish (title, controller, labels). */
  config: CfrSyncKindConfig
}

/**
 * The "Sync Diocese With CFR" (or Parish) task of the CFR Sync card, built like the reference "Sync School With CFR": a select of the ENABLED dioceses (or parishes, searched on the server), a Status select, a Filter
 * button that shows the users of the chosen organization (a parish: with its missions) with their e-mail and the status of their latest push, and one Migrate button that sends the organization and all its users again.
 * A user is synced alone with the button of its row. Only enabled organizations are offered, and the API refuses a user of an organization that is not enabled (the row is skipped with "Enable The Diocese First."), so a
 * user is never sent without its organization. Anything can be synced any number of times. A Read Only role sees the users, with no Migrate or Sync. Every push is asked first (the dialog says that the user passwords
 * go to CFR) and every outcome is toasted with the API's own message (rule F-11).
 */
export function CfrSyncUsersView({ config }: CfrSyncUsersViewProps) {
  //#region Hooks
  const access = useFeatureAccess(config.route)
  const status = useCfrSyncStatus(config)
  const run = useCfrSyncRun(config)
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [organization, setOrganization] = useState<FieldOption>()
  const [statusChoice, setStatusChoice] = useState<string>(CFR_SYNC_ALL_STATUSES)
  const [applied, setApplied] = useState<AppliedFilter>()
  const [pending, setPending] = useState<CfrSyncPending>()
  const debouncedSearch = useDebounce(search, PICKER_DEBOUNCE_MS)
  //#endregion

  //#region Functions
  const configured = status.data?.isConfigured === true
  const { start, retryRow } = run
  const pageTitle = config.title
  const searchProblem = debouncedSearch.length > CFR_SYNC_LIMITS.searchMaxLength
  const enabled = useCfrSyncList(config, { pageNumber: 1, pageSize: PICKER_SIZE, search: debouncedSearch || undefined, sortBy: 'DisplayName', sortDescending: false, status: 'Synced', entityType: config.organizationType, organizationsOnly: true }, !searchProblem)
  const options = useMemo<FieldOption[]>(() => {
    const found = (enabled.data?.items ?? []).map((row) => ({ value: String(row.entityId), label: `${row.identifier} - ${cfrSyncRowName(row)}` }))
    return organization && !found.some((option) => option.value === organization.value) ? [organization, ...found] : found
  }, [enabled.data, organization])
  const noneEnabled = enabled.data?.items.length === 0 && !enabled.isFetching && debouncedSearch === ''
  const organizationId = applied === undefined ? undefined : Number(applied.organization.value)

  /** The toast of the end of a run or a retry: the API's message of the last answer, or the reason the run could not go on. */
  const reportOutcome = useCallback((outcome: CfrSyncRunOutcome) => {
    if (outcome.state === 'failed') notify.failure(pageTitle, outcome.error)
    else if (outcome.state === 'stalled') notify.warning(pageTitle, CFR_SYNC_MESSAGES.runNotAdvancing)
    else if (outcome.last) notify.result(pageTitle, outcome.last)
  }, [pageTitle])

  const startRun = useCallback((runOptions: CfrSyncRunOptions) => { void start(runOptions).then(reportOutcome) }, [start, reportOutcome])
  //#endregion

  //#region Handlers
  const handleChoose = (value: string | null) => {
    setOrganization(value === null ? undefined : options.find((option) => option.value === value))
  }

  /** Filter: shows the users of the chosen organization with the chosen status. */
  const handleFilter = () => {
    if (organization) setApplied({ organization, status: statusChoice })
  }

  /** Migrate: the organization that was filtered (a parish with its missions) and all its users, after the question. */
  const handleMigrate = () => {
    if (!applied) return
    setPending({ kind: 'run', options: { scope: 'One', entityId: Number(applied.organization.value), includeUsers: true, dryRun: false }, label: applied.organization.label, entityType: config.organizationType })
  }

  /** The button of a user row: this user alone, after the question. It works for any status. */
  const handleSyncRow = useCallback((row: CfrSyncListItem) => {
    setPending({ kind: 'row', entity: { entityType: row.entityType, entityId: row.entityId }, label: cfrSyncRowName(row) })
  }, [])

  const handleConfirm = () => {
    if (!pending) return
    setPending(undefined)
    if (pending.kind === 'run') startRun(pending.options)
    else void retryRow(pending.entity).then(reportOutcome)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={status.data && !status.data.isConfigured}>
        <Alert tone="warning" title={pageTitle}>The CFR identity of this page is not set up, so nothing can be sent yet.</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCfrOrganization" label={config.organizationLabel} placeholder={`Select ${config.organizationLabel}`} options={options} value={organization?.value} onChange={handleChoose} onSearch={setSearch} />
        <Select id="filterCfrUsersStatus" label="Status" placeholder="All Statuses" searchable={false} clearable={false} options={cfrSyncStatusOptions('users')} value={statusChoice} onChange={(value) => { setStatusChoice(value ?? CFR_SYNC_ALL_STATUSES) }} />
        <FilterAction flush>
          <Button id="btnCfrSyncFilter" disabled={organization === undefined} onClick={handleFilter}>Filter</Button>
          <Show when={access.canWrite}>
            <Button id="btnCfrSyncMigrate" variant="success" startIcon={<Icon as={RefreshCw} />} disabled={applied === undefined || run.isRunning || !configured} onClick={handleMigrate}>{run.isRunning ? 'Running Migration...' : `Migrate ${config.organizationLabel}`}</Button>
          </Show>
        </FilterAction>
      </FilterBar>
      <Show when={noneEnabled}>
        <Text id="txtCfrNoneEnabled" size="sm" tone="muted">{`No ${config.organizationLabel} Is Enabled Yet. Enable It With The "Enable CFR To ${config.organizationLabel}" Option First.`}</Text>
      </Show>
      <CfrSyncRunPanel progress={run.progress} isRunning={run.isRunning} stopRequested={run.stopRequested} onStop={run.stop} />
      <Show when={applied !== undefined}>
        <CfrSyncListCard key={`${organizationId}-${applied?.status}`} config={config} group="users" organizationId={organizationId} status={applied?.status} canWrite={access.canWrite} busy={run.isRunning} configured={configured} onSyncRow={handleSyncRow} />
      </Show>
      <CfrSyncConfirmDialog config={config} pending={pending} loading={run.isRunning} onConfirm={handleConfirm} onCancel={() => { setPending(undefined) }} />
    </Stack>
  )
  //#endregion
}
