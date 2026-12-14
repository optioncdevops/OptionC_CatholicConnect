import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations/CatholicContentWidget'
import { Button } from '@app/components/ui'
import { WidgetFrame } from '@app/components/workspace'
import { PrayerHero, SaintPanel } from '@app/components/prayer'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import type { TodayData } from '../../types/Today.types'
import { TODAY_TEXT } from '../../utils/todayUtils'

interface TodayHeroProps {
  today: TodayData | undefined
  onOpenReadings: () => void
  onOpenRosary: () => void
}

/** The Today hero: the feast of the day with its scripture quote and two shortcuts, beside the saint of the day (the Catholic Content widget with its picture, or the saint the Parish API sends when this build has no widget key). */
export function TodayHero({ today, onOpenReadings, onOpenRosary }: TodayHeroProps) {
  //#region Render
  const day = today?.liturgicalDay
  return (
    <PrayerHero
      id="heroToday"
      eyebrow="Spiritual resources for today"
      title={day?.title || formatLongDate(today?.todayDate || todayIsoDate())}
      quote={day?.quote}
      quoteSource={day?.quoteSource}
      details={day?.details}
      actions={(
        <>
          <Button id="btnHeroReadings" size="sm" variant="primary" onClick={onOpenReadings}>Today&apos;s Readings</Button>
          <Button id="btnHeroRosary" size="sm" variant="outline" onClick={onOpenRosary}>Pray The Rosary</Button>
        </>
      )}
      aside={catholicContentWidgetEnabled ? (
        <WidgetFrame><CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="compact" headingLevel={3} showDate={false} /></WidgetFrame>
      ) : today?.saint ? (
        <SaintPanel
          heading={TODAY_TEXT.saintTitle}
          name={today.saint.name}
          rank={today.saint.rank || today.saint.title}
          summary={today.saint.summary}
          patronLabel={TODAY_TEXT.saintPatronOf}
          patronage={today.saint.patronage}
        />
      ) : undefined}
    />
  )
  //#endregion
}
