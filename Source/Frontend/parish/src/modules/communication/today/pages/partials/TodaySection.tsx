import { errorMessage } from '@app/api/unwrapEnvelope'
import { BookOpen } from '@app/components/icons/fontAwesome'
import { Grid, Show, Stack, Text, ScrollArea } from '@app/components/layout'
import { PrayerPassage } from '@app/components/prayer'
import { Alert, Icon, RichTextView, Skeleton } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { useAdoration, useLivestream } from '../../../livestream/hooks/useLivestream'
import { useToday } from '../../hooks/useToday'
import { JournalCard } from './JournalCard'
import { TodayAdoration } from './TodayAdoration'
import { TodaySaint } from './TodaySaint'
import { TodayHero } from './TodayHero'
import { TodayTiles, type TodayTileTarget } from './TodayTiles'

/** The 5 member Prayer sections a Today shortcut can open. */
export type TodayTarget = TodayTileTarget

interface TodaySectionProps {
  pageTitle: string
  canWrite: boolean
  onNavigate: (tab: TodayTarget) => void
  onContinueNovena?: (novenaId: number) => void
}

/**
 * The Today tab of Prayer & Faith Life, in the order of the parish prototype:
 * the hero (feast, quote, votive candle), four shortcut tiles, the Eucharistic Adoration hours,
 * then the prayer of the day beside the member's private prayer journal.
 */
export function TodaySection({ pageTitle, canWrite, onNavigate, onContinueNovena }: TodaySectionProps) {
  //#region Hooks
  const today = useToday()
  const livestream = useLivestream()
  const adoration = useAdoration()
  //#endregion

  //#region Render
  const data = today.data
  const angelus = data?.angelus
  const hasPrayer = Boolean(angelus && (angelus.title !== '' || angelus.body !== ''))
  return (
    <Stack gap={4}>
      <Show when={today.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(today.error)}</Alert>
      </Show>
      <Show when={today.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <TodayHero today={data} onOpenReadings={() => { onNavigate('readings') }} onOpenRosary={() => { onNavigate('rosary') }} />
      <TodayTiles novena={data?.novena ?? null} featured={livestream.data?.featured} adoration={adoration.data} onNavigate={onNavigate} onContinueNovena={onContinueNovena} />
      <TodayAdoration pageTitle={pageTitle} canWrite={canWrite} />
      <Grid cols={2} gap={4} align="stretch">
        <Card id="cardPrayerOfDay" title="Prayer Of The Day" icon={<Icon as={BookOpen} />} header="band">
          <ScrollArea id="areaPrayerOfDay" label="Prayer Of The Day" height="md">
          <PrayerPassage>
            <Show when={hasPrayer}>
              <Show when={Boolean(angelus?.title)}>
                <Text weight="semibold">{angelus?.title}</Text>
              </Show>
              <RichTextView id="txtPrayerOfDayBody" value={angelus?.body ?? ''} />
            </Show>
            <Show when={!hasPrayer && !today.isLoading}>
              <Text id="txtNoPrayerOfDay" tone="muted">No prayer is set for today.</Text>
            </Show>
          </PrayerPassage>
          </ScrollArea>
        </Card>
        <TodaySaint today={data} />
      </Grid>
      <JournalCard pageTitle={pageTitle} canWrite={canWrite} />
    </Stack>
  )
  //#endregion
}
