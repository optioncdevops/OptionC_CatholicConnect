import { CalendarCheck, Church, Cross, Video } from '@app/components/icons/fontAwesome'
import { Grid } from '@app/components/layout'
import { PrayerTile } from '@app/components/prayer'
import { Icon } from '@app/components/ui'
import type { AdorationData, LivestreamFeatured } from '../../../livestream/types/Livestream.types'
import { adorationTileLine, livestreamTileLine } from '../../../livestream/utils/livestreamUtils'
import { ROSARY_SET_CHIPS, todayRosarySet } from '../../../rosary/utils/rosaryUtils'
import type { TodayNovena } from '../../types/Today.types'
import { novenaDayLine } from '../../utils/todayUtils'

/** The member Prayer sections a Today shortcut tile can open. */
export type TodayTileTarget = 'wall' | 'rosary' | 'novenas' | 'readings' | 'livestream'

interface TodayTilesProps {
  novena: TodayNovena | null
  featured: LivestreamFeatured | null | undefined
  adoration: AdorationData | undefined
  onNavigate: (tab: TodayTileTarget) => void
  onContinueNovena?: (novenaId: number) => void
}

const WEEKDAYS: readonly string[] = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']

/** The four shortcut tiles under the hero: today's rosary, the member's novena with its progress bar, the livestream and the member's adoration hour. */
export function TodayTiles({ novena, featured, adoration, onNavigate, onContinueNovena }: TodayTilesProps) {
  //#region Render
  const set = ROSARY_SET_CHIPS.find((chip) => chip.setNo === todayRosarySet())
  const weekday = WEEKDAYS[new Date().getDay()] ?? ''
  return (
    <Grid cols={4} gap={3}>
      <PrayerTile id="tileTodayRosary" icon={<Icon as={Cross} />} label="Today's Rosary" title={`${weekday} · ${set?.label ?? ''} Mysteries`} onClick={() => { onNavigate('rosary') }} />
      <PrayerTile
        id="tileTodayNovena"
        icon={<Icon as={CalendarCheck} />}
        label={novena ? 'Your Novena' : 'Novenas'}
        title={novena ? `${novena.title} · ${novenaDayLine(novena)}` : 'Join a parish novena'}
        progress={novena && novena.totalDays > 0 ? (novena.dayNumber / novena.totalDays) * 100 : undefined}
        onClick={() => { if (novena && onContinueNovena) { onContinueNovena(novena.id) } else { onNavigate('novenas') } }}
      />
      <PrayerTile id="tileTodayLivestream" icon={<Icon as={Video} />} label="Livestream Today" title={livestreamTileLine(featured)} onClick={() => { onNavigate('livestream') }} />
      <PrayerTile id="tileTodayAdoration" icon={<Icon as={Church} />} label="Your Adoration Hour" title={adorationTileLine(adoration)} onClick={() => { onNavigate('livestream') }} />
    </Grid>
  )
  //#endregion
}
