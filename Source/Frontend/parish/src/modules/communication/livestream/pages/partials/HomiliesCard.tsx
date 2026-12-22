import { PortalCard } from '@app/components/portal'
import { Play, Mic } from '@app/components/icons/fontAwesome'
import { Show, Text } from '@app/components/layout'
import { ListRow, ListRows } from '@app/components/prayer'
import { Button, Icon } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { intToText } from '@app/utilities/valueConvert'
import type { LivestreamHomily } from '../../types/Livestream.types'
import { LIVESTREAM_TEXT, homilyLine } from '../../utils/livestreamUtils'

interface HomiliesCardProps {
  homilies: LivestreamHomily[]
}

/** The Recorded Homilies card: title, subtitle and length of each homily as a plain list, with Play opening its video in a new tab (no progress is kept for homilies). */
export function HomiliesCard({ homilies }: HomiliesCardProps) {
  //#region Render
  return (
    <PortalCard id="cardRecordedHomilies" icon={<Icon as={Mic} size="md" />} title="Recorded Homilies">
      <Show when={homilies.length === 0}>
        <Text id="txtNoHomilies" tone="muted">{LIVESTREAM_TEXT.noHomilies}</Text>
      </Show>
      <ListRows>
        {homilies.map((item) => (
          <ListRow
            key={item.id}
            id={`cardHomily${intToText(item.id)}`}
            title={item.title}
            meta={homilyLine(item)}
            aside={item.videoUrl !== '' ? <Button id={`btnPlayHomily${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={Play} />} onClick={() => { openInNewTab(item.videoUrl) }}>Play</Button> : undefined}
          />
        ))}
      </ListRows>
    </PortalCard>
  )
  //#endregion
}
