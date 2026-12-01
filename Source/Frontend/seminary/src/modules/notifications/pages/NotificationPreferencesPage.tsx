import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonCheckbox } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { usePreferences, useSavePreferences } from '../hooks/useNotifications'
import type { NotificationPreferences, NotificationType } from '../types/Notifications.types'
import { NOTIFICATION_PATHS, NOTIFICATION_TYPES, TYPE_DESCRIPTION, togglePreference } from '../utils/notificationsUtils'

const PAGE_TITLE = 'Notification Preferences'

/** Per type of notification: show it in the app and send it by e-mail (the e-mail is a mock in the prototype). Save keeps the choices; Cancel drops the changes. */
export default function NotificationPreferencesPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, error } = usePreferences()
  const save = useSavePreferences()
  //#endregion

  //#region States
  const [draft, setDraft] = useState<NotificationPreferences | null>(null)
  //#endregion

  //#region Functions
  const current = draft ?? data
  //#endregion

  //#region Handlers
  const handleSave = () => {
    if (!draft) return
    save.mutate(draft, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setDraft(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  const change = (type: NotificationType, channel: 'inApp' | 'email', on: boolean) => {
    if (current) setDraft(togglePreference(current, type, channel, on))
  }
  //#endregion

  //#region Columns
  // Built on every render: each switch reads the draft of this render (eight rows).
  const columns: ColumnDef<NotificationType>[] = [
    { id: 'type', header: 'Type', enableSorting: false, cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original}</Text><Text size="xs" tone="muted">{TYPE_DESCRIPTION[row.original]}</Text></Stack> },
    {
      id: 'inApp', header: 'In-App', enableSorting: false, meta: { align: 'center' },
      cell: ({ row }) => <CommonCheckbox name={`chkInApp${row.original.replace(' ', '')}`} label={`In-App For ${row.original}`} hideLabel hideErrorMessage checked={current?.[row.original].inApp ?? true} disabled={save.isPending} onCheckedChange={(on) => { change(row.original, 'inApp', on) }} />,
    },
    {
      id: 'email', header: 'Email', enableSorting: false, meta: { align: 'center' },
      cell: ({ row }) => <CommonCheckbox name={`chkEmail${row.original.replace(' ', '')}`} label={`Email For ${row.original}`} hideLabel hideErrorMessage checked={current?.[row.original].email ?? true} disabled={save.isPending} onCheckedChange={(on) => { change(row.original, 'email', on) }} />,
    },
  ]
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={[{ label: 'Notifications', to: NOTIFICATION_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Alert tone="info" title="Email Is A Mock">The prototype sends no e-mail; the choice is kept for the real portal.</Alert>
      <DataTable id="tblNotificationPreferences" columns={columns} data={[...NOTIFICATION_TYPES]} getRowId={(type) => type} loading={isLoading} searchable={false} columnMenu={false} hidePrint emptyTitle="No Types" />
      <Row justify="center" gap={2}>
        <Button id="btnSavePreferences" startIcon={<Icon as={Save} />} loading={save.isPending} disabled={draft === null} onClick={handleSave}>Save</Button>
        <Button id="btnCancelPreferences" variant="outline" startIcon={<Icon as={X} />} disabled={save.isPending} onClick={() => { if (draft) setDraft(null); else void navigate(NOTIFICATION_PATHS.list) }}>Cancel</Button>
      </Row>
    </Stack>
  )
  //#endregion
}
