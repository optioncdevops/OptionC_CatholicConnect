import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FormActions } from '@app/components/form'
import { CommonSwitch } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useEventSettings, useSaveEventSettings } from '../hooks/useDonorEvents'
import type { EventSettingLine, EventSettingRow } from '../types/DonorEvent.types'
import { DONOR_EVENT_PATHS, changedSettings, settingOf } from '../utils/donorEventUtils'
import { eventStatusLabel, eventStatusTone, toPageQuery } from '../utils/eventUtils'
import { settingsSaveError } from '../validators/EventShare.validator'

const PAGE_TITLE = 'Event Settings'

/**
 * Event Settings (`/event-settings`, Admin, menu 209; legacy `eventsetting`): every fund-raising event of the organisation with its two switches,
 * Show Raised Amount (Show / Hide: whether donors see Raised) and Event Survey (Event / Default: the survey after a donation, used by phase 5).
 * The list is paged, sorted (`name`, `start`) and searched on the server; the changed switches are kept across pages and Save sends them all at
 * once (all or nothing); Cancel drops the changes.
 */
export default function EventSettingsPage() {
  //#region Hooks
  const access = useFeatureAccess(DONOR_EVENT_PATHS.settings)
  const save = useSaveEventSettings()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [changes, setChanges] = useState<Record<number, EventSettingLine>>({})
  const { data, isLoading, isFetching, error } = useEventSettings(toPageQuery(state))
  const changedCount = changedSettings(changes).length
  //#endregion

  //#region Handlers
  const handleChange = useCallback((row: EventSettingRow, patch: Partial<EventSettingLine>) => {
    setChanges((current) => ({ ...current, [row.eventId]: { ...settingOf(row, current), ...patch } }))
  }, [])

  const handleSave = async () => {
    const lines = changedSettings(changes)
    const problem = settingsSaveError(lines.length)
    if (problem) {
      notify.error(PAGE_TITLE, problem)
      return
    }
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync({ settings: lines }))
      setChanges({})
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const handleCancel = () => { setChanges({}) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EventSettingRow>[]>(() => [
    { id: 'name', header: 'Event Name', accessorKey: 'eventName' },
    { id: 'start', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => eventStatusLabel(row.statusId),
      cell: ({ row }) => <Badge tone={eventStatusTone(row.original.statusId)}>{eventStatusLabel(row.original.statusId)}</Badge>,
    },
    {
      id: 'showRaised',
      header: 'Show Raised Amount',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => {
        const line = settingOf(row.original, changes)
        return <CommonSwitch name={`chkShowRaised${row.id}`} label={line.isShowRaised ? 'Show' : 'Hide'} checked={line.isShowRaised} disabled={!access.canWrite} onCheckedChange={(checked) => { handleChange(row.original, { isShowRaised: checked }) }} />
      },
    },
    {
      id: 'survey',
      header: 'Event Survey / Default Survey',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => {
        const line = settingOf(row.original, changes)
        return <CommonSwitch name={`chkEventSurvey${row.id}`} label={line.isEventSurvey ? 'Event' : 'Default'} checked={line.isEventSurvey} disabled={!access.canWrite} onCheckedChange={(checked) => { handleChange(row.original, { isEventSurvey: checked }) }} />
      },
    },
  ], [changes, access.canWrite, handleChange])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblEventSettings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.eventId)}
        loading={isLoading || isFetching}
        emptyTitle="No Data Available In Table"
        emptyDescription="The fund-raising events of your organization appear here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        footer={access.canWrite && (data?.totalCount ?? 0) > 0 ? (
        <FormActions variant="footer">
          <Button id="btnSaveEventSettings" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} disabled={changedCount === 0} onClick={() => { void handleSave() }}>Save</Button>
          <Button id="btnCancelEventSettings" variant="outline" startIcon={<Icon as={X} />} disabled={changedCount === 0} onClick={handleCancel}>Cancel</Button>
        </FormActions>
        ) : undefined}
      />
    </Stack>
  )
  //#endregion
}
