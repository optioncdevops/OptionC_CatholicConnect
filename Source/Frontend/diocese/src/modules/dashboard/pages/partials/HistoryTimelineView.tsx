import { useState, type ReactNode } from 'react'
import { Fact, Grid, ProfileTile, Row, Stack, Text, VerticalTimeline, type VerticalTimelineItem } from '@app/components/layout'
import { Avatar, Badge, Button, SecondaryCard, TertiaryCard, type BadgeTone } from '@app/components/ui'
import { avatarName } from '../../utils/healthDashboardUtils'

export interface HistoryTimelineEntry extends Omit<VerticalTimelineItem, 'badge'> {
  /** The status shown beside the date. */
  status?: { label: string; tone: BadgeTone }
  /** The person shown with the picture on the right. */
  personName: string | null
  /** The picture of the person; the initials are shown while there is none. */
  photoUrl?: string
  /** The heading of the details card (the designation or the parish). */
  heading: string
  /** Label and value pairs under the heading. */
  facts: { label: string; value: ReactNode }[]
  /** Longer texts (vision, mission, achievements) shown as their own blocks. */
  notes?: { label: string; value: string | null }[]
}

export interface HistoryTimelineViewProps {
  id: string
  title: string
  ariaLabel: string
  entries: HistoryTimelineEntry[]
  totalCount: number
  pageIndex: number
  pageSize: number
  onPageChange: (pageIndex: number) => void
  loading?: boolean
  /** The primary action of the card header (for example a role filter). */
  actions?: ReactNode
  emptyText: string
  /** The count shown above the timeline ("7 Appointments"). */
  countLabel: string
}

/**
 * A history as a timeline on the left (one short page of entries, newest first, with Previous and Next) and the picture and details of the chosen entry on the right. The first entry of the page is chosen
 * until the person picks another. Used by the Leadership Timeline and the Pastor History views, so each fits one screen.
 */
export function HistoryTimelineView({ id, title, ariaLabel, entries, totalCount, pageIndex, pageSize, onPageChange, loading, actions, emptyText, countLabel }: HistoryTimelineViewProps) {
  //#region States
  const [chosen, setChosen] = useState<string>()
  //#endregion

  //#region Render
  const selected = entries.find((entry) => entry.key === chosen) ?? entries[0]
  const lastPage = Math.max(Math.ceil(totalCount / pageSize) - 1, 0)
  const paged = totalCount > pageSize
  return (
    <SecondaryCard title={title} actions={actions}>
      {entries.length === 0 ? <Text tone="muted">{emptyText}</Text> : (
        <Grid cols={2} gap={4}>
          <Stack gap={2}>
            <Text size="sm" weight="semibold" tone="muted">{countLabel}</Text>
            <VerticalTimeline id={id} ariaLabel={ariaLabel} items={entries.map((entry) => ({ ...entry, badge: entry.status ? <Badge tone={entry.status.tone}>{entry.status.label}</Badge> : undefined }))} selectedKey={selected?.key} onSelect={setChosen} />
            {paged ? (
              <Row gap={2} justify="end">
                <Button id={`${id}Previous`} variant="outline" size="sm" disabled={pageIndex <= 0 || loading} onClick={() => { setChosen(undefined); onPageChange(pageIndex - 1) }}>Previous</Button>
                <Button id={`${id}Next`} variant="outline" size="sm" disabled={pageIndex >= lastPage || loading} onClick={() => { setChosen(undefined); onPageChange(pageIndex + 1) }}>Next</Button>
              </Row>
            ) : null}
          </Stack>
          {selected ? (
            <Stack gap={2}>
              <ProfileTile
                id={`${id}Profile`}
                name={selected.personName ?? 'Person Not Shown'}
                subtitle={selected.heading}
                avatar={<Avatar name={avatarName(selected.personName ?? 'Person Not Shown')} src={selected.photoUrl} size="xl" />}
                badge={selected.status ? <Badge tone={selected.status.tone}>{selected.status.label}</Badge> : undefined}
                facts={selected.facts}
                factColumns={2}
              />
              {selected.notes?.some((note) => note.value) ? (
                <TertiaryCard title="Vision And Mission">
                  <Grid cols={2} gap={3}>{selected.notes.filter((note) => note.value).slice(0, 2).map((note) => <Fact key={note.label} label={note.label} value={note.value} />)}</Grid>
                </TertiaryCard>
              ) : null}
            </Stack>
          ) : null}
        </Grid>
      )}
    </SecondaryCard>
  )
  //#endregion
}
