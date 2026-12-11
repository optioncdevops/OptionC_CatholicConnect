import { Fact, Show, Stack, Text } from '@app/components/layout'
import { SecondaryCard } from '@app/components/ui'
import type { ProfileItemView } from '../../types/Profile.types'

export interface ProfileItemListProps {
  /** The stem of the ids (`Experience`: `cardExperience1`, `txtExperience1Period`). */
  name: string
  items: readonly ProfileItemView[]
  /** The text of an empty section (body text). */
  emptyText: string
}

/** The rows of a read-only list section (experience, education, certifications): one card each with its second line, period and plain text with its line breaks. */
export function ProfileItemList({ name, items, emptyText }: ProfileItemListProps) {
  //#region Render
  if (items.length === 0) return <Text id={`txtNo${name}`} tone="muted">{emptyText}</Text>
  return (
    <Stack gap={3}>
      {items.map((item, i) => {
        const stem = `${name}${String(i + 1)}`
        return (
          <SecondaryCard key={item.key} id={`card${stem}`} title={item.title} description={item.subtitle || undefined}>
            <Stack gap={2}>
              <Show when={item.period}>
                <Text id={`txt${stem}Period`} tone="muted">{item.period}</Text>
              </Show>
              <Show when={item.text}>
                <Fact id={`txt${stem}Description`} label="Description" value={item.text} multiline />
              </Show>
            </Stack>
          </SecondaryCard>
        )
      })}
    </Stack>
  )
  //#endregion
}
