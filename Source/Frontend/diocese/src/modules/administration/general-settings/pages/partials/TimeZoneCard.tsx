import { useState } from 'react'
import { Save } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Dropdown, FormActions, FormGrid } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard, Spinner } from '@app/components/ui'
import { USA_TIME_ZONE_OPTIONS, browserTimeZoneId, timeZoneLabel } from '@app/utilities/timeZone'
import { useDioceseTimeZone, useSaveDioceseTimeZone } from '../../hooks/useGeneralSettings'

export interface TimeZoneCardProps {
  canWrite: boolean
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The time zone of the diocese: one of the seven USA zones. Dates and times of administrative records (for example the Bishop's Message history) are shown and filtered in
 * this zone for every viewer, wherever they sign in from, and daylight saving follows the zone. Nothing is assumed for a diocese that has none: the card says so.
 */
export function TimeZoneCard({ canWrite, pageTitle }: TimeZoneCardProps) {
  //#region Hooks
  const zone = useDioceseTimeZone()
  const save = useSaveDioceseTimeZone()
  //#endregion

  //#region States
  const [chosen, setChosen] = useState<string>()
  //#endregion

  //#region Handlers
  const saved = zone.data?.timeZoneId ?? undefined
  const value = chosen ?? saved
  const handleSave = () => {
    if (value === undefined) return
    save.mutate({ timeZoneId: value }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setChosen(undefined) },
      onError: (error) => { notify.error(pageTitle, errorMessage(error)) },
    })
  }
  //#endregion

  //#region Render
  // The field keeps the width of the two-per-row fields of the page and Save Time Zone is a normal button centred in the card's footer band, as the page's own Save bar.
  return (
    <SecondaryCard
      id="cardTimeZone"
      title="Time Zone"
      description="The time zone of the diocese. Dates and times in administrative history are shown in it for every user."
      footer={canWrite && !zone.isLoading && !zone.error ? (
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveTimeZone" variant="primary" size="md" loading={save.isPending} disabled={value === undefined || value === saved} onClick={handleSave}>Save Time Zone</Button>
        </FormActions>
      ) : undefined}
    >
      <Stack gap={4}>
        <Show when={zone.isLoading}><Spinner /></Show>
        <Show when={zone.error}><Alert tone="danger" title={pageTitle}>{errorMessage(zone.error)}</Alert></Show>
        <Show when={!zone.isLoading && !zone.error && saved === undefined}>
          <Alert tone="warning" title="Time Zone Not Set">
            {`No time zone is set for this diocese yet, so dates follow each user's browser (yours is ${browserTimeZoneId()}). Choose the time zone of the diocese and save it.`}
          </Alert>
        </Show>
        <Show when={!zone.isLoading && !zone.error}>
          <FormGrid cols={4}>
            <Dropdown
              name="ddlDioceseTimeZone"
              label="Diocese Time Zone"
              placeholder="Select time zone"
              options={[...USA_TIME_ZONE_OPTIONS]}
              value={value}
              onValueChange={(next) => { setChosen(next) }}
              searchable={false}
              clearable={false}
              required
              disabled={!canWrite}
              helperText={saved === undefined ? undefined : `Saved: ${timeZoneLabel(saved)}`}
            />
          </FormGrid>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}