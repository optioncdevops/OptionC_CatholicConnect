import { Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Show, Text } from '@app/components/layout'
import { DayButton, DayGrid, DevotionCard, PrayerPassage } from '@app/components/prayer'
import { Badge, Button, IconButton, Icon, ProgressBar } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import type { Novena } from '../../types/Novena.types'
import { NOVENA_ALL_DAYS_TEXT, NOVENA_STANDARD_DAYS, NOVENA_STATUS, allDaysChecked, isFutureNovenaDay, novenaDateRange, novenaDays, novenaStatusLabel, novenaStatusTone, reminderLine } from '../../utils/novenaUtils'

interface NovenaCardProps {
  novena: Novena
  canWrite: boolean
  togglingDay: number | undefined
  onToggleDay: (novena: Novena, day: number) => void
  onJoin: (novena: Novena) => void
  onLeave: (novena: Novena) => void
}

/**
 * One novena card, as in the parish prototype: title and status badge, the dates, the nine-day grid, the prayer in serif type,
 * the note and the feast note (both, each when entered), and a footer with Join Novena, or the joined status with the reminder and the intention.
 */
export function NovenaCard({ novena, canWrite, togglingDay, onToggleDay, onJoin, onLeave }: NovenaCardProps) {
  //#region Render
  const key = intToText(novena.id)
  const reminder = reminderLine(novena)
  const done = novena.status === NOVENA_STATUS.completed && allDaysChecked(novena)
  const longNovena = novena.totalDays > NOVENA_STANDARD_DAYS

  return (
    <DevotionCard
      id={`cardNovena${key}`}
      title={novena.title}
      badge={<Badge tone={novenaStatusTone(novena.status)}>{novenaStatusLabel(novena)}</Badge>}
      footer={(
        <>
          <Show when={done}>
            <Text id={`txtNovenaDone${key}`} size="xs" tone="muted">{NOVENA_ALL_DAYS_TEXT}</Text>
          </Show>
          <Show when={novena.isJoined && !done}>
            <Badge tone="success">Joined</Badge>
            <Show when={reminder !== ''}>
              <Text size="xs" tone="muted">{reminder}</Text>
            </Show>
          </Show>
          <Show when={canWrite && !novena.isJoined && novena.status !== NOVENA_STATUS.completed}>
            <Button id={`btnJoinNovena${key}`} size="sm" variant="primary" onClick={() => { onJoin(novena) }}>Join Novena</Button>
          </Show>
          <Show when={canWrite && novena.isJoined}>
            <Row gap={2} wrap>
              <IconButton id={`ibtnDeleteNovena${key}`} label={`Delete ${novena.title}`} tip="Delete" size="xxs" tone="danger" icon={<Icon as={Trash2} size="xxs" />} onClick={() => { onLeave(novena) }} />
            </Row>
          </Show>
          <Show when={novena.isJoined && novena.intention !== ''}>
            <Text size="xs" tone="muted">{`Intention: ${novena.intention}`}</Text>
          </Show>
        </>
      )}
    >
      <Text size="xs" tone="muted">{novenaDateRange(novena)}</Text>
      <Show when={longNovena && novena.dayNumber !== null}>
        <ProgressBar value={novena.dayNumber ?? 0} max={novena.totalDays} label={`Day ${intToText(novena.dayNumber)} of ${intToText(novena.totalDays)}`} />
      </Show>
      <Show when={!longNovena || novena.isJoined}>
      <DayGrid>
        {novenaDays(novena).map((day) => {
          const checked = novena.checkedDays.includes(day)
          return (
            <DayButton
              key={day}
              id={`btnNovena${key}Day${intToText(day)}`}
              label={intToText(day)}
              done={checked}
              state={novena.dayNumber === day ? 'today' : isFutureNovenaDay(novena, day) ? 'open' : 'past'}
              disabled={!novena.isJoined || !canWrite || isFutureNovenaDay(novena, day) || togglingDay === day}
              onClick={() => { onToggleDay(novena, day) }}
            />
          )
        })}
      </DayGrid>
      </Show>
      <Show when={novena.prayer !== ''}>
        <PrayerPassage id={`txtNovenaPrayer${key}`} size="sm">{novena.prayer}</PrayerPassage>
      </Show>
      <Show when={novena.note !== ''}>
        <Text id={`txtNovenaNote${key}`} size="xs" tone="muted">{novena.note}</Text>
      </Show>
      <Show when={novena.feastNote !== ''}>
        <Text id={`txtNovenaFeastNote${key}`} size="xs" tone="muted">{novena.feastNote}</Text>
      </Show>
    </DevotionCard>
  )
  //#endregion
}
