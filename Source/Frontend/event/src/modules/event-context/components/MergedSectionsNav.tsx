import { Row } from '@app/components/layout'
import { Button } from '@app/components/ui'
import type { MergedSectionItem } from '../hooks/useMergedSections'

export interface MergedSectionsNavProps {
  /** Id of the row (`navSpeakersAndSponsors`); the buttons are `{id}{Label}`. */
  id: string
  /** The sections of the merged page; the row is drawn only for two or more. */
  items: readonly MergedSectionItem[]
}

/** Scrolls the section with this id into view; nothing when the section is not on the page. */
const scrollToSection = (anchor: string) => { document.getElementById(anchor)?.scrollIntoView({ behavior: 'smooth', block: 'start' }) }

/**
 * The row of section buttons of a merged event page (Speakers And Sponsors, Money, Registrations ...): one button for each section the page holds, (no "On This Page" label), so a person can see what the tab
 * contains and jump to a section. Nothing is drawn when the page holds a single section.
 */
export function MergedSectionsNav({ id, items }: MergedSectionsNavProps) {
  //#region Render
  if (items.length < 2) return null
  return (
    <Row id={id} gap={2} wrap>
      {items.map((item) => (
        <Button key={item.path} id={`${id}${item.anchor}`} size="sm" variant="outline" onClick={() => { scrollToSection(item.anchor) }}>{item.label}</Button>
      ))}
    </Row>
  )
  //#endregion
}
