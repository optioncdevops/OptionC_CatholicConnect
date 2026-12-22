import { Church } from '@app/components/icons/fontAwesome'
import { PortalCard } from '@app/components/portal'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { HourButton, HourGrid } from '@app/components/prayer'
import { Alert, Skeleton, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useAdoration, useCancelAdoration, useSignUpAdoration } from '../../../livestream/hooks/useLivestream'
import { adorationDayLine, adorersLine, hourLabel, needsAdorers } from '../../../livestream/utils/livestreamUtils'

interface TodayAdorationProps {
  pageTitle: string
  canWrite: boolean
}

/** The Eucharistic Adoration card of the Today tab: one small button per hour of the next adoration day; choosing an hour signs the member up, choosing it again gives it up. */
export function TodayAdoration({ pageTitle, canWrite }: TodayAdorationProps) {
  //#region Hooks
  const adoration = useAdoration()
  const signUp = useSignUpAdoration()
  const cancel = useCancelAdoration()
  //#endregion

  //#region Handlers
  const choose = (id: number, mine: boolean) => {
    if (mine) {
      cancel.mutate(id, {
        onSuccess: (result) => { notify.result(pageTitle, result) },
        onError: (e) => { notify.failure(pageTitle, e) },
      })
    } else {
      signUp.mutate({ id }, {
        onSuccess: (result) => { notify.result(pageTitle, result) },
        onError: (e) => { notify.failure(pageTitle, e) },
      })
    }
  }
  //#endregion

  //#region Render
  const data = adoration.data
  const hours = data?.hours ?? []
  const planned = !!data?.dayDate && hours.length > 0
  const busy = signUp.isPending || cancel.isPending
  // Nothing is scheduled: the panel is hidden (a failed load still shows its error).
  if (!adoration.isLoading && !adoration.error && !planned) return null
  const first = hours[0]
  const last = hours[hours.length - 1]
  return (
    <PortalCard
      id="cardTodayAdoration" icon={<Icon as={Church} size="md" />}
      title="Eucharistic Adoration"
    >
      <Stack gap={3}>
        <Show when={planned && data !== undefined}>
          <Text size="sm" weight="semibold">{[data ? adorationDayLine(data) : '', first && last ? `${hourLabel(first.startHour)} - ${hourLabel(last.startHour + 1)}` : ''].filter((part) => part !== '').join(' · ')}</Text>
        </Show>
        <Text size="sm" tone="muted">Choose an hour to keep watch with the Lord. Hours with fewer than two adorers are outlined.</Text>
        <Show when={adoration.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(adoration.error)}</Alert>
        </Show>
        <Show when={adoration.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={planned}>
          <HourGrid>
            {hours.map((hour) => (
              <HourButton
                key={hour.id}
                id={`btnTodayHour${intToText(hour.id)}`}
                label={hourLabel(hour.startHour)}
                caption={`${hour.isMine ? 'Your hour · ' : ''}${adorersLine(hour.adorers)}`}
                state={hour.isMine ? 'mine' : needsAdorers(hour) ? 'needs' : 'open'}
                disabled={!canWrite || busy}
                onClick={() => { choose(hour.id, hour.isMine) }}
              />
            ))}
          </HourGrid>
        </Show>
      </Stack>
    </PortalCard>
  )
  //#endregion
}
