import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations/CatholicContentWidget'
import { Church } from '@app/components/icons/fontAwesome'
import { ScrollArea } from '@app/components/layout'
import { SaintPanel } from '@app/components/prayer'
import { Icon } from '@app/components/ui'
import { Card, WidgetFrame } from '@app/components/workspace'
import type { TodayData } from '../../types/Today.types'
import { TODAY_TEXT } from '../../utils/todayUtils'

interface TodaySaintProps {
  today: TodayData | undefined
}

/** The saint of the day, in a card the size of the prayer of the day beside it: the Catholic Content widget with its picture, or the saint the Parish API sends when this build has no widget key. */
export function TodaySaint({ today }: TodaySaintProps) {
  //#region Render
  if (!catholicContentWidgetEnabled && !today?.saint) return null
  return (
    <Card id="cardSaintOfDay" title={TODAY_TEXT.saintTitle} icon={<Icon as={Church} />} header="band">
      <ScrollArea id="areaSaintOfTheDay" label="Saint Of The Day" height="md">
        {catholicContentWidgetEnabled ? (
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
        ) : null}
      </ScrollArea>
    </Card>
  )
  //#endregion
}
